using System;
using System.Collections.Generic;

namespace DevHub
{
    /// <summary>
    /// Last commands of every Sokenzane dev menu, shared between the mods through the AppDomain
    /// (plain BCL types, so no mod needs a reference to another). Each entry: time, mod, command, count.
    /// </summary>
    internal static class History
    {
        const string HistoryKey = "Sokenzane.DevMenuHistory";
        const int Kept = 20;

        internal static List<string[]> All
        {
            get
            {
                if (AppDomain.CurrentDomain.GetData(HistoryKey) is List<string[]> list) return list;
                list = new List<string[]>();
                AppDomain.CurrentDomain.SetData(HistoryKey, list);
                return list;
            }
        }

        /// <summary>Adds a command to the shared history. The same command twice in a row only counts up.</summary>
        internal static void Remember(string mod, string command)
        {
            var list = All;
            string time = DateTime.Now.ToString("HH:mm:ss");
            var last = list.Count > 0 ? list[list.Count - 1] : null;
            if (last != null && last[1] == mod && last[2] == command)
            {
                last[0] = time;
                last[3] = (int.Parse(last[3]) + 1).ToString();
                return;
            }
            list.Add(new[] { time, mod, command, "1" });
            if (list.Count > Kept) list.RemoveAt(0);
        }
    }
}
