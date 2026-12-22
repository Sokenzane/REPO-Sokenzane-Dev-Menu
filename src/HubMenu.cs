using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DevHub
{
    /// <summary>
    /// The hub: one key lists every installed mod that exposes a dev menu and switches between them.
    /// Mods are found at runtime (see HubEntry), so future mods show up without changing the hub.
    /// </summary>
    internal sealed class HubMenu : MonoBehaviour
    {
        /// <summary>Name of the class a mod adds, in its plugin's namespace, to be listed here.</summary>
        public const string EntryTypeName = "DevHubEntry";

        private readonly List<HubEntry> _entries = new List<HubEntry>();
        private bool[] _wasOpen = Array.Empty<bool>();
        private int _scannedPluginCount = -1;

        private bool _open;
        private int _selected;
        private HubEntry _pending; // picked with Enter, opened once the key is released
        private bool _anyMenuOpen;
        private string _status = "";
        private float _statusTimer;

        private Key _key = Key.F9;
        private string _keyRaw;

        private GUIStyle _text;
        private GUIStyle _hint;
        private Texture2D _bg;
        private int _builtFor = -1;

        // =====================================================================
        //  Discovery
        // =====================================================================

        private void Scan()
        {
            var plugins = Chainloader.PluginInfos;
            if (plugins.Count == _scannedPluginCount) return;
            _scannedPluginCount = plugins.Count;

            RestoreDisabled(true);
            _pending = null;
            _entries.Clear();
            foreach (var info in plugins.Values)
            {
                if (info?.Instance == null || info.Metadata.GUID == PluginInfo.Guid) continue;
                try
                {
                    var pluginType = info.Instance.GetType();
                    var type = pluginType.Assembly.GetType(pluginType.Namespace + "." + EntryTypeName, false);
                    if (type == null || !(type.IsAbstract && type.IsSealed)) continue; // must be a static class
                    var entry = HubEntry.TryCreate(info.Metadata.GUID, info.Metadata.Version?.ToString(), type, info.Instance.Config);
                    if (entry == null)
                    {
                        Plugin.Log.LogWarning($"{info.Metadata.Name} has a {EntryTypeName} class without a usable 'Open' property; skipped.");
                        continue;
                    }
                    _entries.Add(entry);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning($"Could not read {info.Metadata.Name}: {e.Message}");
                }
            }
            _entries.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
            var tools = HubEntry.TryCreate(PluginInfo.Guid + ".tools", PluginInfo.Version, typeof(TestToolsEntry));
            if (tools != null) _entries.Insert(0, tools);
            _wasOpen = new bool[_entries.Count];
            _selected = Mathf.Clamp(_selected, 0, Math.Max(0, _entries.Count - 1));
            Plugin.Log.LogInfo(_entries.Count == 0
                ? "No dev menu found yet."
                : $"Dev menus found: {string.Join(", ", _entries.Select(e => e.Title))}.");
        }

        // =====================================================================
        //  Input
        // =====================================================================

        private void Update()
        {
            RestoreDisabled(false);
            if (!ModConfig.Enabled.Value)
            {
                _pending = null;
                _open = false;
                _anyMenuOpen = false;
                return;
            }

            try
            {
                Scan();
                WatchMenus();
                if (!_open) _pending = null;

                var kb = Keyboard.current;
                if (kb == null || !NoTextInput()) return;

                if (_keyRaw != ModConfig.HubKey.Value)
                {
                    _keyRaw = ModConfig.HubKey.Value;
                    _key = KeyChoices.Parse(_keyRaw, Key.F9);
                }

                if (kb[_key].wasPressedThisFrame)
                {
                    _pending = null;
                    if (_open) _open = false;
                    else
                    {
                        // From a dev menu: back to the hub, with that menu selected.
                        for (int i = 0; i < _entries.Count; i++)
                        {
                            if (!_entries[i].Open) continue;
                            _selected = i;
                            _entries[i].Open = false;
                        }
                        _open = true;
                    }
                }

                if (_pending != null)
                {
                    // The menu reads Enter by itself: opened on the same press, it would also run its first line.
                    if (!EnterDown(kb))
                    {
                        var e = _pending;
                        _pending = null;
                        OpenEntry(e);
                    }
                }
                else if (_open && _entries.Count > 0)
                {
                    if (kb.upArrowKey.wasPressedThisFrame) _selected = (_selected + _entries.Count - 1) % _entries.Count;
                    if (kb.downArrowKey.wasPressedThisFrame) _selected = (_selected + 1) % _entries.Count;
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) _pending = _entries[_selected];
                }
            }
            catch (Exception e)
            {
                SetStatus(Lang.T("Error: ", "Erreur : ") + e.Message);
                Plugin.Log.LogError($"Hub: {e}");
            }

            if (_statusTimer > 0f) _statusTimer -= Time.unscaledDeltaTime;
        }

        private static bool EnterDown(Keyboard kb) =>
            kb.enterKey.isPressed || kb.numpadEnterKey.isPressed ||
            kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

        /// <summary>Turns the menus the hub opened while they were off back off, once closed (or all of them).</summary>
        private void RestoreDisabled(bool all)
        {
            foreach (var e in _entries)
                if (e.EnabledByHub && (all || !e.Open)) e.TurnBackOff();
        }

        private void OnApplicationQuit() => RestoreDisabled(true);

        /// <summary>Keeps one menu on screen at a time, whichever way it was opened.</summary>
        private void WatchMenus()
        {
            _entries.RemoveAll(e => e.Broken);
            if (_wasOpen.Length != _entries.Count) _wasOpen = new bool[_entries.Count];

            int justOpened = -1;
            bool any = false;
            for (int i = 0; i < _entries.Count; i++)
            {
                bool open = _entries[i].Open;
                if (open && !_wasOpen[i]) justOpened = i;
                _wasOpen[i] = open;
                any |= open;
            }

            if (justOpened >= 0)
            {
                _open = false;
                _selected = justOpened;
                if (ModConfig.OneMenuAtATime.Value)
                {
                    for (int i = 0; i < _entries.Count; i++)
                    {
                        if (i == justOpened || !_wasOpen[i]) continue;
                        _entries[i].Open = false;
                        _wasOpen[i] = false;
                    }
                }
            }
            _anyMenuOpen = any;
        }

        private void OpenEntry(HubEntry e)
        {
            if (!e.Enabled)
            {
                if (!e.CanEnable)
                {
                    SetStatus(Lang.T($"{e.Title}: its dev menu is turned off in its config.", $"{e.Title} : son menu dev est désactivé dans sa config."));
                    return;
                }
                e.TurnOnWhileOpen();
            }
            foreach (var other in _entries) if (other != e && other.Open) other.Open = false;
            e.Open = true;
            _open = false;
        }

        private static bool NoTextInput()
        {
            try { return SemiFunc.NoTextInputsActive(); }
            catch { return true; }
        }

        private void SetStatus(string msg)
        {
            _status = msg;
            _statusTimer = 6f;
        }

        // =====================================================================
        //  Drawing
        // =====================================================================

        private void OnGUI()
        {
            if (!ModConfig.Enabled.Value || Event.current.type != EventType.Repaint) return;
            if (!_open && !(_anyMenuOpen && ModConfig.ShowHint.Value)) return;
            BuildStyles();
            float s = Screen.height / 1080f;

            if (!_open)
            {
                // Small tab above the dev menus (they all start at 18% of the screen height).
                var tab = new Rect(20f * s, Screen.height * 0.18f - 26f * s, 260f * s, 24f * s);
                GUI.DrawTexture(tab, _bg);
                GUI.Label(new Rect(tab.x + 10f * s, tab.y + 3f * s, tab.width - 20f * s, tab.height), Lang.T($"{ModConfig.HubKey.Value}: Sokenzane dev menus", $"{ModConfig.HubKey.Value} : menus dev Sokenzane"), _hint);
                return;
            }

            var rows = new List<DevPanel.Row>();
            string clash = null;
            foreach (var e in _entries)
            {
                bool sameKey = !string.IsNullOrEmpty(e.Key) && string.Equals(e.Key, ModConfig.HubKey.Value, StringComparison.OrdinalIgnoreCase);
                if (sameKey) clash = Lang.T($"{e.Title} uses the same key as the hub ({e.Key}).", $"{e.Title} utilise la même touche que le hub ({e.Key}).");
                // The key only works while the menu is on in its own settings.
                rows.Add(DevPanel.Row.Text(e.Title, e.Enabled ? e.Key : null));
            }
            string none = _entries.Count == 0 ? Lang.T("No mod with a dev menu is installed.", "Aucun mod avec menu dev n'est installé.") : null;
            string key = ModConfig.HubKey.Value;
            DevPanel.Draw(Lang.T("Sokenzane mods dev menu", "Menu dev des mods Sokenzane"), Accent, null, rows, _selected,
                _statusTimer > 0f && !string.IsNullOrEmpty(_status) ? _status : none ?? clash, null, null,
                Lang.T($"Up/Down: choose   Enter: open   {key}: close / back to the hub", $"Haut/Bas : choisir   Entrée : ouvrir   {key} : fermer / retour au hub"), 8);
        }

        private static readonly Color Accent = new Color(.55f, .85f, 1f);

        private void BuildStyles()
        {
            if (_text != null && _builtFor == Screen.height) return;
            _builtFor = Screen.height;
            float s = Screen.height / 1080f;
            _text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), richText = true, wordWrap = false, clipping = TextClipping.Clip };
            _text.normal.textColor = Color.white;
            _hint = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(13 * s) };
            _hint.normal.textColor = Accent;
            if (_bg == null)
            {
                _bg = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                _bg.SetPixel(0, 0, new Color(.055f, .06f, .075f, .94f));
                _bg.Apply();
            }
        }
    }
}
