using System;
using System.Reflection;
using BepInEx.Configuration;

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
        private ConfigFile _config;

        public bool Broken { get; private set; }

        public static HubEntry TryCreate(string guid, string version, Type type, ConfigFile config = null)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
            var open = type.GetProperty("Open", flags);
            if (open == null || open.PropertyType != typeof(bool) || !open.CanRead || !open.CanWrite) return null;

            var e = new HubEntry
            {
                Guid = guid,
                Version = version,
                _open = open,
                _config = config,
                _key = type.GetProperty("Key", flags),
                _enabled = type.GetProperty("Enabled", flags),
            };
            if (e._key != null && e._key.PropertyType != typeof(string)) e._key = null;
            if (e._enabled != null && e._enabled.PropertyType != typeof(bool)) e._enabled = null;

            var title = type.GetProperty("Title", flags);
            if (title != null && title.PropertyType == typeof(string)) e._title = title;
            return e;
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
