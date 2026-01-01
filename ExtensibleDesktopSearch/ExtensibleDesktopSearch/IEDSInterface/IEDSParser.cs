using System;
using System.Collections.Generic;
using System.Text;
using System.Collections.Specialized;
using System.Collections;

namespace IEDSInterface
{
    public interface IEDSParser//:IWin32Window
    {
        StringDictionary GetProperties(string source);
        ICollection Keys { get; }
        string ParserFileTypes { get; set; }
        // Used by each UI to filter results based on this property.
        // The file dispatcher uses this to set appropriate content types.
        // For example, it updates GlobalData.DocFileTypes if the parser handles document files.
        string ParserCategory { get; } 
    }
}
