using System;
using System.Collections.Specialized;
using System.Collections;
using System.Diagnostics;
using System.IO;
using IEDSInterface;
namespace ExtensibleDesktopSearch
{
    /// <summary>
    /// Parser for extracting text content from Microsoft Word documents using antiword.exe.
    /// </summary>
    sealed class DocParser : GenericFile, IEDSParser
    {
        #region Constructor for adding properties specific to microsoft doc files
        public DocParser()
            : base()
        {
            fileProperties.Add("content", null);
            //GlobalData.DefaultExtensions += this.ParserFileTypes + " ";
            //GlobalData.DocFileTypes += this.ParserFileTypes + " ";
        }
        #endregion

        #region Code to extract metadata properties from microsoft doc files
        /// <summary>
        /// Extracts and stores various DOC file properties into a StringDictionary.
        /// </summary>
        /// <param name="source">The file path of the document whose properties are to be extracted.</param>
        /// <returns>A StringDictionary where keys represent property names and values represent property values.</returns>
        public override StringDictionary GetProperties(string source)
        {
            if (File.Exists(source))
            {
                #region Extracting DOC file content from redirected antiword.exe process output stream

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = GlobalData.AntidocexePath;
                psi.Arguments = "\"" + source + "\"";       // Quotes account for file names containing spaces.
                psi.EnvironmentVariables.Add("HOME", Directory.GetParent(GlobalData.AntidocexePath).Parent.FullName);
                psi.RedirectStandardOutput = true;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;

                // Start the antiword.exe process.
                Process doc = Process.Start(psi);
                //doc.WaitForExit();
                string outputFile = GlobalData.OutputFile;
                using (StreamReader sr = doc.StandardOutput)
                using (StreamWriter sw = new StreamWriter(outputFile)) // Create and open the output file for writing.
                    while (!sr.EndOfStream)
                        sw.WriteLine(sr.ReadLine());
                
                if (doc.ExitCode == 0)
                    fileProperties["content"] = outputFile;
                else
                    RemoveFileSpecificKeys();
                #endregion

                #region Basic file properties extraction logic

                return base.GetProperties(source);

                #endregion
            }
            else if (Win32Helper.PathExist(source)) { RemoveFileSpecificKeys(); return base.GetProperties(source); }
            return null;
        }
        #endregion

        /// <summary>
        /// Removes document-specific properties from the file.
        /// This method is called when an exception occurs while parsing the file (e.g., due to corruption).
        /// By removing file-specific keys, we effectively treat the document as a general file with only basic properties.
        /// </summary>
        private void RemoveFileSpecificKeys()
        {
            fileProperties.Remove("content");
        }

        /// <summary>
        /// Gets the collection of property keys that every DOC file contains.
        /// </summary>
        /// <returns>A collection of property keys.</returns>
        public ICollection Keys
        {
            get
            {
                return fileProperties.Keys;
            }
        }

        /// <summary>
        /// Gets or sets the file extensions handled by this parser.
        /// </summary>
        string FileTypes = ".doc";
        public string ParserFileTypes
        {
            get
            {
                return FileTypes;
            }
            set
            {

            }
        }
        public string ParserCategory
        {
            get { return "docs"; }
        }
    }
}
