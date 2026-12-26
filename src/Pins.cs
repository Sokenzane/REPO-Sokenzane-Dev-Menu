using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;

namespace DevHub
{
    /// <summary>Pinned commands, kept from one game to the next. Those of a missing mod stay in the file.</summary>
    internal static class Pins
    {
        static readonly string FilePath = Path.Combine(Paths.ConfigPath, "Sokenzane.DevHub.pins.txt");
        static List<string> _ids;

        static List<string> Ids
        {
            get
            {
                if (_ids != null) return _ids;
                _ids = new List<string>();
                try { if (File.Exists(FilePath)) _ids = File.ReadAllLines(FilePath).Select(l => l.Trim()).Where(l => l.Length > 0).Distinct().ToList(); }
                catch (Exception e) { Plugin.Log.LogWarning("Could not read the pinned commands: " + e.Message); }
                return _ids;
            }
        }

        public static bool Has(Command c) => Ids.Contains(c.Id);

        public static void Toggle(Command c)
        {
            if (!Ids.Remove(c.Id)) Ids.Add(c.Id);
            try { File.WriteAllLines(FilePath, Ids); }
            catch (Exception e) { Plugin.Log.LogWarning("Could not save the pinned commands: " + e.Message); }
        }
    }
}
