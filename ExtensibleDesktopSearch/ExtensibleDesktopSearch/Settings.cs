using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;

namespace ExtensibleDesktopSearch
{
    static class Settings
    {
        internal static bool IndexingOnAppStart = false;

        static Settings()
        {
        }
        internal static void LoadSettings()
        {
            RegistryKey rk = Registry.CurrentUser.CreateSubKey(@"software\EDS");

            // Retrieve the indexing completion status from the registry.
            if (rk.GetValue("IndexingCompleted") != null)
                GlobalData.IndexingCompleted = (int)rk.GetValue("IndexingCompleted") == 1;

            // Retrieve the file system monitor status from the registry.
            if (rk.GetValue("RunMonitor") != null)
                GlobalData.RunMonitor = (int)rk.GetValue("RunMonitor") == 1;

            // Retrieve the email indexer status from the registry.
            if (rk.GetValue("EmailIndexer") != null)
                GlobalData.RunEmailIndexer= (int)rk.GetValue("EmailIndexer") == 1;

            rk.Close();

        }

        internal static void SaveSettings()
        {
            RegistryKey rk = Registry.CurrentUser.CreateSubKey(@"software\EDS");

            // Persist the indexing completion status to the registry.
            rk.SetValue("IndexingCompleted", GlobalData.IndexingCompleted ? 1 : 0);

            // Persist the file system monitor status to the registry.
            rk.SetValue("RunMonitor", GlobalData.RunMonitor ? 1 : 0);

            // Persist the email indexer status to the registry.
            rk.SetValue("EmailIndexer", GlobalData.RunEmailIndexer ? 1 : 0);

            rk.Close();
        }
    }
}
