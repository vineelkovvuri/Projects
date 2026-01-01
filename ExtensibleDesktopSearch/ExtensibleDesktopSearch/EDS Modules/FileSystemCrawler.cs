using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Security;
using Lucene.Net.Index;
using IEDSInterface;
namespace ExtensibleDesktopSearch
{
    /// <summary>
    /// Manages sequential scanning of the entire hard disk and coordinates with the indexer to index files.
    /// </summary>
    [SuppressUnmanagedCodeSecurity]
    class FileSystemCrawler
    {
        #region Code to Start the Crawler and Scheduler
        internal void StartCrawler()
        {
            // Start the scheduler in a separate thread.
            new Thread(delegate()
            {

#if Log
                Console.WriteLine("Initiating Resource Scheduler in file system crawler");
#endif
                Scheduler();
            }).Start();

            // Start the crawler in the current thread.
#if Log
            Console.WriteLine("Initiating file system Crawler");
#endif
            long start = DateTime.Now.Ticks;
            foreach (string drive in GlobalData.Drives)
            {
                DriveInfo di = new DriveInfo(drive);
                if (di.IsReady && di.DriveType == DriveType.Fixed && GlobalData.RunCrawler)
                {
                    // Clean up the index directory if it exists by deleting all files.
                    if (Directory.Exists(GlobalData.IndexRootPath + drive[0]))
                        Directory.Delete(GlobalData.IndexRootPath + drive[0], true);
                    Directory.CreateDirectory(GlobalData.IndexRootPath + drive[0]);

                    // Initialize the indexer.
                    GlobalData.Indexer = new EDSIndexer(GlobalData.IndexRootPath + drive[0]);
                    // Start the file system crawler.
                    Crawler(drive);
                    // Optimize the indexes.
                    GlobalData.Indexer.Optimize();
                    GlobalData.Indexer.Close();
                }
            }
#if Log
            Console.WriteLine("Completed File System Crawling");
#endif

            if (GlobalData.RunCrawler)  // Only proceed if the crawler completed successfully (not terminated by application closure).
            {
                GlobalData.IndexingCompleted = true;
                long end = DateTime.Now.Ticks;
                DateTime dt = new DateTime(end - start);
                GlobalData.lIndexingStatus.Text = "Indexing: Completed 100% in " + (dt.Hour != 0 ? dt.Hour + "h:" : "") + (dt.Minute != 0 ? dt.Minute + "m:" : "") + (dt.Second != 0 ? dt.Second + "s: " : "") + (dt.Millisecond != 0 ? dt.Millisecond + "ms" : "");

                // Update the status bar with the indexed document count.
                int docCount = 0;
                foreach (string dir in Directory.GetDirectories(GlobalData.IndexRootPath))
                {
                    IndexReader ir = IndexReader.Open(dir);
                    docCount += ir.NumDocs();
                    ir.Close();
                }

                if (GlobalData.MainStatusStrip != null && GlobalData.MainStatusStrip.Items.Count != 0)
                    GlobalData.MainStatusStrip.Items["tsslDocCount"].Text = docCount + " documents indexed ";

                // Start the file system monitor to track future file system changes.
                if (GlobalData.RunMonitor)
                {
#if Log
                    Console.WriteLine("Starting File System Monitor");
#endif
                    FileSystemMonitor fsw = FileSystemMonitor.GetInstance();
                    foreach (string drive in Environment.GetLogicalDrives())
                        fsw.AddMonitor(drive);
                    fsw.StartAllMonitors();
                }
            }
            // Stop the scheduler after crawler completion by setting RunScheduler to false.
            GlobalData.RunScheduler = false;

        }
        #endregion

        #region Code containing the actual File System Crawling Logic (Recursive Tree Traversal)
        /// <summary>
        /// Recursively crawls a given volume or directory path.
        /// This method periodically checks the shared state variable 'crawlerState' and
        /// only crawls when it is set to CrawlerState.Run.
        /// 
        /// Note: The shared variable is modified by the scheduler periodically based on
        ///       the availability of system resources.
        /// </summary>
        /// <param name="path">The root volume or directory path to be crawled recursively.</param>
        private void Crawler(string path)
        {
            if (GlobalData.RunCrawler)  // Ensure the application is still running and hasn't been closed.
            {
                try
                {
                    // Process files in the current directory.
                    foreach (string file in Directory.GetFiles(path))
                    {
                        GlobalData.lIndexingStatus.Text = "Indexing: " + file;
                        if (crawlerState == CrawlerState.Run)  // Check if the system is in idle state.
                        {
                            // Get the appropriate content handler. If none exists, use the default handler.
                            IEDSParser parser = GlobalData.Parsers.ContainsKey(Path.GetExtension(file).ToLower()) ?
                                                GlobalData.Parsers[Path.GetExtension(file).ToLower()] : GlobalData.Parsers["*.*"];
                            if (parser != null)  // Verify the file still exists and hasn't been deleted.
                            {
                                StringDictionary properties = parser.GetProperties(file);
                                if (properties != null)
                                {
#if Log
                                    Console.WriteLine("Indexing File:" + file);
#endif
                                    GlobalData.Indexer.Index(properties);
                                }
                            }
                        }
                        else if (crawlerState == CrawlerState.Stop) // If the system is not in an idle state.
                        {
                            while (crawlerState == CrawlerState.Stop && GlobalData.RunScheduler && GlobalData.RunCrawler) // Check status every 1 second.
                                Thread.Sleep(1000);
                        }
                        else if (!GlobalData.RunCrawler) break;    // If the application is closed, stop the crawler.
                    }

                    // Process subdirectories.
                    foreach (string dir in Directory.GetDirectories(path))
                    {
                        if (Path.GetFileName(dir).ToLower() != "recycler" ||
                            !string.IsNullOrEmpty(Path.GetDirectoryName(Path.GetDirectoryName(dir))))
                        {
                            GenericDirectoryParser parser = GenericDirectoryParser.GetInstance();
                            if (parser != null)
                            {
                                StringDictionary properties = parser.GetProperties(dir);
                                if (properties != null)
                                {
#if Log
                                    Console.WriteLine("Indexing Directory:" + dir);
#endif
                                    GlobalData.Indexer.Index(properties);
                                }
                            }
                            Crawler(dir);
                        }
                    }
                }
                catch (UnauthorizedAccessException uae) { }
            }
        }
        #endregion

        #region Code for Scheduler for calculating System Idle Time

        enum CrawlerState { Run, Stop };
        CrawlerState crawlerState = CrawlerState.Run; // Shared variable modified by the scheduler.
        /// <summary>
        /// Monitors system resources and user activity with the computer,
        /// and periodically updates the shared 'crawlerState' variable.
        /// </summary>
        public void Scheduler()
        {
            PerformanceCounter pc = new PerformanceCounter("Processor", "% Idle Time", "_Total", true);

            LASTINPUTINFO info = new LASTINPUTINFO();
            info.cbSize = Marshal.SizeOf(typeof(LASTINPUTINFO));
            while (GlobalData.RunScheduler)
            {
                if (GetLastInputInfo(ref info))
                {
                    if ((Environment.TickCount - info.dwTime) / 1000 > 5 && (int)pc.NextValue() > 40)
                    {
                        crawlerState = CrawlerState.Run;
                    }
                    else
                    {
                        crawlerState = CrawlerState.Stop;
                        if ((Environment.TickCount - info.dwTime) / 1000 <= 5)
                            GlobalData.lIndexingStatus.Text = string.Format("Indexing is paused and will be resumed in {0} sec of computer inactivity [ CPU Idle : {1:F2}% ]", 5 - (Environment.TickCount - info.dwTime) / 1000, pc.NextValue());
                    }
                }
                Thread.Sleep(1000);
            }
            pc.Close();
        }

        [DllImport("user32.dll")]
        public static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
        internal struct LASTINPUTINFO
        {
            public int cbSize;
            public uint dwTime;
        }
        #endregion
    }
}
