using System;
using System.Collections.Specialized;
using System.Collections;
using System.Text;
using System.IO;
using IEDSInterface;
namespace ExtensibleDesktopSearch
{
    /// <summary>
    /// Generic file properties handler that wraps the GenericFile base class and implements IEDSParser.
    /// This parser handles all file types and extracts basic file properties.
    /// </summary>
   sealed class GeneralFileParser:GenericFile,IEDSParser
   {
       #region Constructor for adding properties specific to all files
       public GeneralFileParser()
            : base()
        {
        }
       #endregion

        #region Code to extract properties from all files
        public override StringDictionary GetProperties(string source)
        {
            if(File.Exists(source)) return base.GetProperties(source);
            else if (Win32Helper.PathExist(source)) return base.GetProperties(source);
            return null;
        }
        #endregion

        public ICollection Keys
        {
            get { return fileProperties.Keys; }
        }
        /// <summary>
        /// Gets or sets the file extensions handled by this parser.
        /// Note: The initial space is required for FileDispatcher constructor sorting.
        /// </summary>
        string FileTypes = "*.*"; // inital space is required in FileDispatcher Constructor sorting........!!!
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
            get { return "all"; }
        }
    }
}
