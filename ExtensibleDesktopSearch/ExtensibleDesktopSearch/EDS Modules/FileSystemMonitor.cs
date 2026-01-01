using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Lucene.Net.Index;
using System.Collections.Specialized;
using IEDSInterface;
namespace ExtensibleDesktopSearch
{
    /// <summary>
    /// Encapsulates the details of monitoring file system activities and handling file system events.
    /// </summary>
    class FileSystemMonitor
    {
        Dictionary<string, FileSystemWatcher> monitor = new Dictionary<string, FileSystemWatcher>(32);

        #region Construction of FileSystemMonitor (implemented as Singleton Pattern)
        private FileSystemMonitor() { }
        static FileSystemMonitor crawler;
        public static FileSystemMonitor GetInstance()
        {
            if (crawler == null) { crawler = new FileSystemMonitor(); GlobalData.RunMonitor = true; }
            return crawler;
        }
        #endregion

        #region Starts all configured monitors
        Timer fileSystemMonitorScheduler;
        public void StartAllMonitors()
        {
            foreach (string key in monitor.Keys)
                monitor[key].EnableRaisingEvents = true;

            // Create the file system monitor scheduler to periodically index gathered files.
            fileSystemMonitorScheduler = new Timer(IndexGatheredFiles, null, 0, 10 * 1000);
        }
        #endregion

        #region Stops all configured monitors
        public void StopAllMonitors()
        {
            foreach (string key in monitor.Keys)
                monitor[key].EnableRaisingEvents = true;

            EDSIndexer.OptimizeAllIndexes();  // Optimize all indexes that were updated by the file system monitor.

            // Stop the scheduler thread.
            fileSystemMonitorScheduler.Dispose();
        }
        #endregion

        #region Adds a new monitor for the specified source
        public void AddMonitor(string source) // 'source' indicates the root path to monitor.
        {
            if (new DriveInfo(source).IsReady)
            {
                try
                {
                    FileSystemWatcher fswatch = new FileSystemWatcher();
                    fswatch.Path = source;
                    fswatch.IncludeSubdirectories = true;
                    fswatch.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime
                                           | NotifyFilters.FileName;
                    fswatch.Changed += new FileSystemEventHandler(fsChanged);
                    fswatch.Created += new FileSystemEventHandler(fsChanged);
                    fswatch.Deleted += new FileSystemEventHandler(fsChanged);
                    fswatch.Renamed += new RenamedEventHandler(fsRenamed);

                    monitor.Add(fswatch.Path, fswatch);
                }
                catch
                {
#if Log
                    Console.WriteLine("A watcher already exists"); 
#endif
                }
            }
        }
        #endregion

        #region Removes an installed monitor
        public void RemoveMonitor(string source) // 'source' indicates the root path of the monitor to remove.
        {
            monitor.Remove(source);
        }
        #endregion

        #region Handles file system change notifications based on the ChangeType property
        string rootPath = GlobalData.IndexRootPath.ToLower();
        void fsChanged(object sender, FileSystemEventArgs e)
        {
            try
            {
                switch (e.ChangeType)
                {
                    case WatcherChangeTypes.Created:
                        if (!e.FullPath.ToLower().Contains(@"\recycler") && !e.FullPath.ToLower().Contains(@"\system volume information\") && GlobalData.DefaultExtensions.Contains(Path.GetExtension(e.FullPath).ToLower()) && !e.FullPath.ToLower().StartsWith(rootPath))
                        {
                            if (Win32Helper.PathExist(e.FullPath)) // Only include newly created files, not directories (directories are initially empty).
                            {
                                lock (GlobalData.CreatedFiles)
                                    GlobalData.CreatedFiles.Add(e.FullPath);
                                //IndexCreatedFile(e.FullPath);
                                GlobalData.lIndexingStatus.Text = "Created File: " + e.FullPath;
                            }
                        }
                        break;

                    case WatcherChangeTypes.Deleted:
                        if (!e.FullPath.ToLower().Contains(@"\recycler") && !e.FullPath.ToLower().Contains(@"\system volume information\") && GlobalData.DefaultExtensions.Contains(Path.GetExtension(e.FullPath).ToLower()) && !e.FullPath.ToLower().StartsWith(rootPath))
                        {
                            if (Win32Helper.PathExist(e.FullPath))
                            {
                                if (GlobalData.CreatedFiles.Contains(e.FullPath))
                                    lock (GlobalData.CreatedFiles)
                                        GlobalData.CreatedFiles.Remove(e.FullPath);
                                else
                                {
                                    lock (GlobalData.DeletedFiles)
                                        GlobalData.DeletedFiles.Add(e.FullPath);
                                    GlobalData.lIndexingStatus.Text = "Deleted File: " + e.FullPath;
                                }
                            }
                        }
                        break;

                    //case WatcherChangeTypes.Changed:
                    //    if (!e.FullPath.ToLower().Contains(@"\recycler") && !e.FullPath.ToLower().Contains(@"\system volume information\") && GlobalData.DefaultExtensions.Contains(Path.GetExtension(e.FullPath).ToLower()) && !e.FullPath.ToLower().StartsWith(rootPath))
                    //    {
                    //        if (Win32Helper.PathExist(e.FullPath))
                    //            if (!GlobalData.CreatedFiles.Contains(e.FullPath))
                    //            {
                    //                lock (GlobalData.ChangedFiles)
                    //                    GlobalData.ChangedFiles.Add(e.FullPath);
                    //                GlobalData.lIndexingStatus.Text = "Changed File: " + e.FullPath;
                    //            }
                    //    }
                    //    break;
                }
            }
            catch (UnauthorizedAccessException UAE)
            {
#if Log
    Console.WriteLine(UAE.ToString()); 
#endif
            }
        }
        void fsRenamed(object sender, RenamedEventArgs e)
        {
            try
            {
                if (!e.FullPath.ToLower().Contains(@"\recycler") && !e.FullPath.ToLower().Contains(@"\system volume information\") && GlobalData.DefaultExtensions.Contains(Path.GetExtension(e.FullPath).ToLower()) && !e.FullPath.ToLower().StartsWith(rootPath))
                {
                    if (Win32Helper.PathExist(e.FullPath))
                        if (string.Compare(e.OldName, e.Name, true) != 0)  // Verify that old name and new name are different.
                        {
                            lock (GlobalData.RenamedFiles)
                                GlobalData.RenamedFiles.Add(e);
                            GlobalData.lIndexingStatus.Text = "Renamed File: " + Path.GetDirectoryName(e.FullPath) + @"\[" + Path.GetFileName(e.OldFullPath) + " => " + Path.GetFileName(e.FullPath) + "]";
                        }
                }
            }
            catch (UnauthorizedAccessException UAE)
            {
#if Log
    Console.WriteLine(UAE.ToString()); 
#endif
            }
        }
        #endregion

        #region File System Monitor's indexing logic for gathered file changes
        void IndexGatheredFiles(object state)
        {
            try
            {
                #region Deleting files from the indexes
                // Iterate over all directories in the %appdata%\EDS\indexes folder.
                if (GlobalData.DeletedFiles.Count > 0)
                {
                    foreach (string dir in Directory.GetDirectories(GlobalData.IndexRootPath))
                    {
                        // Delete files from the indexes.
                        IndexReader reader = IndexReader.Open(dir);
                        lock (GlobalData.DeletedFiles)
                        {
                            //foreach (string path in GlobalData.DeletedFiles)
                            while (GlobalData.DeletedFiles.Count != 0)
                            {
                                reader.DeleteDocuments(new Term("path", GlobalData.DeletedFiles[0]));
                                GlobalData.lIndexingStatus.Text = GlobalData.DeletedFiles[0] + " is deleted from indexes";
                                GlobalData.DeletedFiles.RemoveAt(0);
                            }
                        }
                        reader.Close();
                    }
                }
                #endregion

                #region Indexing newly created files
                //Indexing of new Files
                if (GlobalData.CreatedFiles.Count > 0)
                {
                    lock (GlobalData.CreatedFiles)
                    {
                        //   foreach (string path in GlobalData.CreatedFiles)
                        while (GlobalData.CreatedFiles.Count != 0)
                        {
                            string path = GlobalData.CreatedFiles[0];
                            //Get the respective content handler. If no content handler is present return the default handler
                            IEDSParser parser = GlobalData.Parsers.ContainsKey(Path.GetExtension(path).ToLower()) ?
                                                GlobalData.Parsers[Path.GetExtension(path).ToLower()] : GlobalData.Parsers["*.*"];
                            if (parser != null)  //For some nasty reason the file got deleted or doesnot exist 
                            {
                                StringDictionary properties = parser.GetProperties(path);
                                if (properties != null)
                                {
                                    //Initialize the indexer
                                    EDSIndexer indexer = new EDSIndexer(GlobalData.IndexRootPath + path[0]);
                                    indexer.Index(properties);
                                    indexer.Close();

                                }
                            }
                            GlobalData.lIndexingStatus.Text = GlobalData.CreatedFiles[0] + " is newly indexed";
                            GlobalData.CreatedFiles.RemoveAt(0);
                        }
                    }
                }
                #endregion

                #region Updating already indexed files

                lock (GlobalData.ChangedFiles)
                {
                    //foreach (string path in GlobalData.ChangedFiles)
                    while (GlobalData.ChangedFiles.Count != 0)
                    {
                        string path = GlobalData.ChangedFiles[0];
                        //first delete that document
                        foreach (string dir in Directory.GetDirectories(GlobalData.IndexRootPath))
                        {
                            //Deletion of files from indexes 
                            IndexReader reader = IndexReader.Open(dir);
                            reader.DeleteDocuments(new Term("path", path));
                            bool deleted = reader.HasDeletions();
                            reader.Close();
                            if (deleted) break;
                        }
                        //reindex the document
                        //Get the respective content handler. If no content handler is present return the default handler
                        IEDSParser parser = GlobalData.Parsers.ContainsKey(Path.GetExtension(path).ToLower()) ?
                                            GlobalData.Parsers[Path.GetExtension(path).ToLower()] : GlobalData.Parsers["*.*"];
                        if (parser != null)  //For some nasty reason the file got deleted or doesnot exist 
                        {
                            StringDictionary properties = parser.GetProperties(path);
                            if (properties != null)
                            {
                                //Initialize the indexer
                                EDSIndexer indexer = new EDSIndexer(GlobalData.IndexRootPath + path[0]);
                                indexer.Index(properties);
                                indexer.Close();
                            }
                        }
                        GlobalData.lIndexingStatus.Text = path + " is updated in the indexes";
                        GlobalData.ChangedFiles.RemoveAt(0);
                    }
                }

                #endregion

                #region Updating renamed files
                lock (GlobalData.RenamedFiles)
                {
                    //foreach (string path in GlobalData.ChangedFiles)
                    while (GlobalData.RenamedFiles.Count != 0)
                    {
                        string path = GlobalData.RenamedFiles[0].OldFullPath;
                        //first delete the old document
                        foreach (string dir in Directory.GetDirectories(GlobalData.IndexRootPath))
                        {
                            //Deletion of files from indexes 
                            IndexReader reader = IndexReader.Open(dir);
                            reader.DeleteDocuments(new Term("path", path));
                            bool deleted = reader.HasDeletions();
                            reader.Close();
                            if (deleted) break;
                        }
                        //reindex the new document
                        //Get the respective content handler. If no content handler is present return the default handler
                        path = GlobalData.RenamedFiles[0].FullPath;
                        IEDSParser parser = GlobalData.Parsers.ContainsKey(Path.GetExtension(path).ToLower()) ?
                                            GlobalData.Parsers[Path.GetExtension(path).ToLower()] : GlobalData.Parsers["*.*"];
                        if (parser != null)  //For some nasty reason the file got deleted or doesnot exist 
                        {
                            StringDictionary properties = parser.GetProperties(path);
                            if (properties != null)
                            {
                                //Initialize the indexer
                                EDSIndexer indexer = new EDSIndexer(GlobalData.IndexRootPath + path[0]);
                                indexer.Index(properties);
                                indexer.Close();
                            }
                        }
                        GlobalData.lIndexingStatus.Text = "Renamed file " + path + " is updated in the indexes";
                        GlobalData.RenamedFiles.RemoveAt(0);
                    }
                }
                #endregion

            }
            catch (Exception ex)
            {
#if Log
    Console.WriteLine(ex); 
#endif
            }
        }
        #endregion
    }
}
