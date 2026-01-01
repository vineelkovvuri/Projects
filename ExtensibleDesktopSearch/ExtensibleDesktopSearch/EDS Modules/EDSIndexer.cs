using System;
using System.Collections.Specialized;
using System.IO;
using Lucene.Net.Index;
using Lucene.Net.Documents;
using Lucene.Net.Analysis;
using System.Windows.Forms;
using Lucene.Net.Analysis.Standard;
namespace ExtensibleDesktopSearch
{
    class EDSIndexer
    {
        #region Overloaded constructors for EDSIndexer
        IndexWriter index;
        public EDSIndexer(string desIndexPath)
            : this(desIndexPath, new KeywordAnalyzer(), false)
        {
        }
        public EDSIndexer()
            : this(GlobalData.IndexRootPath, new KeywordAnalyzer(), false)
        {

        }
        /// <summary>
        /// Initializes the indexer with the specified parameters.
        /// </summary>
        /// <param name="desIndexPath">The destination path where the indexes will be stored.</param>
        /// <param name="analyser">The default analyzer used to index content.</param>
        /// <param name="overwriteIndexDir">If true, overwrites any existing content in the destination path directory.</param>
        /// <remarks>
        /// KeywordAnalyzer is used for all properties because it stores data exactly as provided.
        /// StopAnalyzer is used for content to remove common, unnecessary words.
        /// StandardAnalyzer is used for archive file content to handle path separators properly.
        /// </remarks>
        PerFieldAnalyzerWrapper pfaw;
        Analyzer keywordAnalyzer;
        StopAnalyzer stopAnalyzer = new StopAnalyzer();
        StandardAnalyzer standardAnalyzer = new StandardAnalyzer();
        public EDSIndexer(string desIndexPath, Analyzer analyser, bool overwriteIndexDir)
        {
            keywordAnalyzer = analyser;
            pfaw = new PerFieldAnalyzerWrapper(analyser);
            pfaw.AddAnalyzer("content", stopAnalyzer);          // Use Stop Analyzer for general content.
            try
            {
                index = new IndexWriter(desIndexPath, pfaw, overwriteIndexDir);
            }
            catch
            {
                index = new IndexWriter(desIndexPath, pfaw, true);
            }
        }
        #endregion

        #region Code for indexing a single document
        /// <summary>
        /// Indexes the contents of the provided dictionary as a Lucene document.
        /// </summary>
        /// <param name="keyValueDic">A StringDictionary containing key-value pairs representing document fields.</param>
        public void Index(StringDictionary keyValueDic)
        {
            Document doc = new Document();
            foreach (string key in keyValueDic.Keys)
            {
                if (keyValueDic[key] != null)
                {
                    if (key == "content")
                    {
                        try
                        {
                            if (keyValueDic["type"] == ".rar" || keyValueDic["type"] == ".zip" || keyValueDic["type"] == ".gz" || keyValueDic["type"] == ".bz2" || keyValueDic["type"] == ".tar")
                                pfaw.AddAnalyzer("content", standardAnalyzer);  // Use StandardAnalyzer for archive files.
                            else pfaw.AddAnalyzer("content", stopAnalyzer);
                            doc.Add(new Field(key, new StreamReader(keyValueDic[key])));
                        }
                        catch { }
                    }
                    //else if (key == "path") doc.Add(new Field(key, keyValueDic[key], Field.Store.YES, Field.Index.NO));
                    else if (key == "size") doc.Add(new Field(key, keyValueDic[key].PadLeft(12, '0'), Field.Store.YES, Field.Index.NO_NORMS));
                    else doc.Add(new Field(key, keyValueDic[key].ToLower(), Field.Store.YES, Field.Index.NO_NORMS));
                }
            }
            try
            {
                if (keyValueDic["attr"].ToLower().Contains("hidden")) doc.SetBoost(.5f);  // Reduce ranking/boost factor for hidden files.
                index.AddDocument(doc);
            }
            catch (Exception ex) {/* Console.WriteLine(keyValueDic["path"] + e.Message + " == " + e.StackTrace + "  " + e.Source); */}
        }
        #endregion

        #region Cleanup code once the indexer is used
        public void Optimize()
        {
            index.Optimize();
        }
        public void Close()
        {
            index.Close();
        }
        #endregion

        #region Optimize all indexes
        /// <summary>
        /// Optimizes all index directories located in the global index root path.
        /// </summary>
        internal static void OptimizeAllIndexes()
        {
            PerFieldAnalyzerWrapper pfaw = new PerFieldAnalyzerWrapper(new KeywordAnalyzer());
            pfaw.AddAnalyzer("content", new StopAnalyzer());
            foreach (string dir in Directory.GetDirectories(GlobalData.IndexRootPath))
            {
                IndexWriter writer = new IndexWriter(dir, pfaw, false);
                writer.Optimize();
                writer.Close();
            }

        }
        #endregion
    }
}
