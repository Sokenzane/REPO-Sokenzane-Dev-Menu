using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

namespace DevHub
{
    /// <summary>
    /// One mod's dev menu, reached through its public static "DevHubEntry" class. Every member is
    /// read through reflection, so the mods never reference the hub and the hub never references them.
    /// </summary>
    internal sealed class HubEntry
    {
        public string Guid;
        public string Title => (_title != null ? Get(_title, (string)null) : null) ?? Guid;
        public string Version;

        private PropertyInfo _key;
        private PropertyInfo _enabled;
        private PropertyInfo _open;
        private PropertyInfo _title;
        private PropertyInfo _commands;
        private PropertyInfo _info;
        private PropertyInfo _accent;
        private MethodInfo _giveMoney;
        private ConfigFile _config;

        public bool Broken { get; private set; }

        public static HubEntry TryCreate(string guid, string version, Type type, ConfigFile config = null)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
            var open = type.GetProperty("Open", flags);
            if (open != null && (open.PropertyType != typeof(bool) || !open.CanRead || !open.CanWrite)) open = null;
            var commands = Typed<IEnumerable<Dictionary<string, object>>>(type.GetProperty("Commands", flags));
            if (open == null && commands == null) return null;

            var e = new HubEntry
            {
                Guid = guid,
                Version = version,
                _open = open,
                _config = config,
                _commands = commands,
                _info = Typed<IEnumerable<string>>(type.GetProperty("Info", flags)),
                _accent = Typed<Color>(type.GetProperty("Accent", flags)),
                _giveMoney = type.GetMethod("GiveMoney", flags, null, new[] { typeof(int) }, null),
                _key = type.GetProperty("Key", flags),
                _enabled = type.GetProperty("Enabled", flags),
            };
            if (e._key != null && e._key.PropertyType != typeof(string)) e._key = null;
            if (e._enabled != null && e._enabled.PropertyType != typeof(bool)) e._enabled = null;

            var title = type.GetProperty("Title", flags);
            if (title != null && title.PropertyType == typeof(string)) e._title = title;
            return e;
        }

        private static PropertyInfo Typed<T>(PropertyInfo p) => p != null && p.CanRead && typeof(T).IsAssignableFrom(p.PropertyType) ? p : null;

        /// <summary>The mod describes its commands: they are lines of the menu. Otherwise the menu can only open the mod's own.</summary>
        public bool HasCommands => _commands != null;
        public Color Accent => Get(_accent, new Color(.55f, .85f, 1f));

        private List<Command> _built;

        /// <summary>The mod's lines. Empty while the mod is still starting.</summary>
        public List<Command> Commands(Action<HubEntry> open)
        {
            if (_built != null) return _built;
            if (!HasCommands) return _built = new List<Command> { new Command(this, () => open(this)) };
            var list = new List<Command>();
            try
            {
                var described = (IEnumerable<Dictionary<string, object>>)_commands.GetValue(null);
                if (described == null) return list;
                foreach (var one in described)
                {
                    try { list.Add(new Command(this, one)); }
                    catch (Exception e) { Plugin.Log.LogWarning($"{Title}: a command is left out ({e.Message})."); }
                }
            }
            catch (Exception e) { MarkBroken(e); }
            return _built = list;
        }

        /// <summary>Live facts about the mod, shown under the list.</summary>
        public List<string> Info()
        {
            var lines = new List<string>();
            if (_info == null || Broken) return lines;
            try
            {
                if (_info.GetValue(null) is IEnumerable<string> info)
                    foreach (var line in info) if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            catch (Exception e) { Plugin.Log.LogDebug($"{Title}: {e.Message}"); } // between two scenes
            return lines;
        }

        /// <summary>True when the mod added the team money itself.</summary>
        public bool TakesMoney(int thousands)
        {
            if (_giveMoney == null || Broken) return false;
            try { return _giveMoney.Invoke(null, new object[] { thousands }) is bool taken && taken; }
            catch (Exception e) { MarkBroken(e); return false; }
        }

        public string Key => Get(_key, (string)null);

        /// <summary>Entries without an Enabled property are always enabled.</summary>
        public bool Enabled => _enabled == null || Get(_enabled, false);

        /// <summary>The hub opened this menu although its own setting is off.</summary>
        public bool EnabledByHub { get; private set; }

        public void TurnOnWhileOpen()
        {
            EnabledByHub = true;
            SetEnabledUnsaved(true);
        }

        public void TurnBackOff()
        {
            EnabledByHub = false;
            SetEnabledUnsaved(false);
        }

        /// <summary>Changes the mod's setting in memory only, so its config file keeps the player's choice.</summary>
        private void SetEnabledUnsaved(bool value)
        {
            bool save = _config != null && _config.SaveOnConfigSet;
            if (save) _config.SaveOnConfigSet = false;
            try { Set(_enabled, value); }
            finally { if (save) _config.SaveOnConfigSet = true; }
        }

        public bool CanEnable => _enabled != null && _enabled.CanWrite;

        public bool Open
        {
            get => Get(_open, false);
            set => Set(_open, value);
        }

        private T Get<T>(PropertyInfo p, T fallback)
        {
            if (p == null || Broken) return fallback;
            try { return (T)p.GetValue(null); }
            catch (Exception e) { MarkBroken(e); return fallback; }
        }

        private void Set(PropertyInfo p, object value)
        {
            if (p == null || Broken) return;
            try { p.SetValue(null, value); }
            catch (Exception e) { MarkBroken(e); }
        }

        private void MarkBroken(Exception e)
        {
            Broken = true;
            Plugin.Log.LogWarning($"{Title}: its DevHubEntry stopped working and is hidden ({(e.InnerException ?? e).Message}).");
        }
    }
}
