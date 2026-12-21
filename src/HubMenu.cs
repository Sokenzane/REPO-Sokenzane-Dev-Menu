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
        private bool _anyMenuOpen;
        private string _status = "";
        private float _statusTimer;

        private Key _key = Key.F9;
        private string _keyRaw;

        private GUIStyle _text;
        private GUIStyle _title;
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

            _entries.Clear();
            foreach (var info in plugins.Values)
            {
                if (info?.Instance == null || info.Metadata.GUID == PluginInfo.Guid) continue;
                try
                {
                    var pluginType = info.Instance.GetType();
                    var type = pluginType.Assembly.GetType(pluginType.Namespace + "." + EntryTypeName, false);
                    if (type == null || !(type.IsAbstract && type.IsSealed)) continue; // must be a static class
                    var entry = HubEntry.TryCreate(info.Metadata.GUID, info.Metadata.Version?.ToString(), type);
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
            if (!ModConfig.Enabled.Value)
            {
                _open = false;
                _anyMenuOpen = false;
                return;
            }

            try
            {
                Scan();
                WatchMenus();

                var kb = Keyboard.current;
                if (kb == null || !NoTextInput()) return;

                if (_keyRaw != ModConfig.HubKey.Value)
                {
                    _keyRaw = ModConfig.HubKey.Value;
                    _key = KeyChoices.Parse(_keyRaw, Key.F9);
                }

                if (kb[_key].wasPressedThisFrame)
                {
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

                if (_open && _entries.Count > 0)
                {
                    if (kb.upArrowKey.wasPressedThisFrame) _selected = (_selected + _entries.Count - 1) % _entries.Count;
                    if (kb.downArrowKey.wasPressedThisFrame) _selected = (_selected + 1) % _entries.Count;
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) OpenSelected();
                }
            }
            catch (Exception e)
            {
                SetStatus(Lang.T("Error: ", "Erreur : ") + e.Message);
                Plugin.Log.LogError($"Hub: {e}");
            }

            if (_statusTimer > 0f) _statusTimer -= Time.unscaledDeltaTime;
        }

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

        private void OpenSelected()
        {
            var e = _entries[_selected];
            if (!e.Enabled)
            {
                if (!e.CanEnable)
                {
                    SetStatus(Lang.T($"{e.Title}: its dev menu is turned off in its config.", $"{e.Title} : son menu dev est désactivé dans sa config."));
                    return;
                }
                e.Enabled = true;
                Plugin.Log.LogInfo($"Turned on the {e.Title} dev menu (DevMenuEnabled).");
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

            var lines = new List<(string text, GUIStyle style)> { (Lang.T("SOKENZANE MODS DEV MENU", "MENU DEV DES MODS SOKENZANE"), _title) };
            if (_entries.Count == 0)
            {
                lines.Add((Lang.T("<color=#C9C9C9>No mod with a dev menu is installed.</color>", "<color=#C9C9C9>Aucun mod avec menu dev n'est installé.</color>"), _text));
            }
            else
            {
                lines.Add((Lang.T("<color=#C9C9C9>Pick a dev menu:</color>", "<color=#C9C9C9>Choisis un menu dev :</color>"), _text));
                lines.Add(("", _text));
                for (int i = 0; i < _entries.Count; i++)
                {
                    var e = _entries[i];
                    string key = string.IsNullOrEmpty(e.Key) ? "" : $"  <color=#9A9A9A>[{e.Key}]</color>";
                    string state = !e.Enabled
                        ? (e.CanEnable ? Lang.T("  <color=#9A9A9A>off (Enter turns it on)</color>", "  <color=#9A9A9A>désactivé (Entrée l'active)</color>") : Lang.T("  <color=#9A9A9A>off</color>", "  <color=#9A9A9A>désactivé</color>"))
                        : "";
                    string clash = !string.IsNullOrEmpty(e.Key) && string.Equals(e.Key, ModConfig.HubKey.Value, StringComparison.OrdinalIgnoreCase)
                        ? Lang.T("  <color=#FF9C8A>same key as the hub!</color>", "  <color=#FF9C8A>même touche que le hub !</color>") : "";
                    string label = $"{e.Title}{key}{state}{clash}";
                    lines.Add((i == _selected ? $"<color=#FFD24A>> {label}</color>" : $"   {label}", _text));
                }
            }
            if (_statusTimer > 0f && !string.IsNullOrEmpty(_status))
            {
                lines.Add(("", _text));
                lines.Add(($"<color=#FF9C8A>{_status}</color>", _text));
            }
            lines.Add(("", _text));
            lines.Add((Lang.T($"<color=#9A9A9A>Up/Down: choose   Enter: open   {ModConfig.HubKey.Value}: close / back to the hub</color>", $"<color=#9A9A9A>Haut/Bas : choisir   Entrée : ouvrir   {ModConfig.HubKey.Value} : fermer / retour au hub</color>"), _text));

            float lineH = _text.fontSize * 1.4f;
            float width = 560f * s;
            float height = 20f * s + lines.Count * lineH + 8f * s;
            var rect = new Rect(20f * s, Screen.height * 0.18f, width, height);
            GUI.DrawTexture(rect, _bg);

            float y = rect.y + 10f * s;
            foreach (var (text, style) in lines)
            {
                GUI.Label(new Rect(rect.x + 12f * s, y, width - 24f * s, lineH * 1.2f), text, style);
                y += lineH;
            }
        }

        private void BuildStyles()
        {
            if (_text != null && _builtFor == Screen.height) return;
            _builtFor = Screen.height;
            float s = Screen.height / 1080f;
            _text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), richText = true, wordWrap = false, clipping = TextClipping.Clip };
            _text.normal.textColor = Color.white;
            _title = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(18 * s), fontStyle = FontStyle.Bold };
            _title.normal.textColor = new Color(0.55f, 0.85f, 1f);
            _hint = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(13 * s) };
            _hint.normal.textColor = new Color(0.55f, 0.85f, 1f);
            if (_bg == null)
            {
                _bg = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                _bg.SetPixel(0, 0, new Color(0.04f, 0.04f, 0.08f, 0.82f));
                _bg.Apply();
            }
        }
    }
}
