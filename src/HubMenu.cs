using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace DevHub
{
    /// <summary>
    /// The F9 window: every test command of every installed mod, one page per mod or one per category.
    /// Mods are found at runtime (see HubEntry), so future mods show up without changing this one.
    /// Drawn by HubView.
    /// </summary>
    internal sealed class HubMenu : MonoBehaviour
    {
        /// <summary>Name of the class a mod adds, in its plugin's namespace, to be listed here.</summary>
        public const string EntryTypeName = "DevHubEntry";

        private const string OpenKey = "Sokenzane.DevMenuOpen"; // read by the mods (their DevCommand.cs)
        private const string Pinned = "pinned";
        private const float RefreshEvery = .15f;

        private static HubMenu _instance;
        private readonly List<HubEntry> _entries = new List<HubEntry>();
        private HubEntry _tools;
        private bool[] _wasOpen = Array.Empty<bool>();
        private int _scannedPluginCount = -1;

        private bool _open;
        internal static bool IsOpen => _instance && _instance._open;
        private HubEntry _pending;      // an older mod's own menu, opened once Enter is released
        private bool _anyMenuOpen;      // an older mod's own menu is on screen
        private string _status = "";
        private float _statusUntil, _refreshAt;

        // Where we are. A page is a mod's GUID, a category or the pinned commands.
        private bool _byMod = true;
        private string _modPage = PluginInfo.Guid + ".tools", _categoryPage = Categories.All[0];
        private readonly Dictionary<string, Command> _lastOn = new Dictionary<string, Command>();
        private Command _selected;
        private bool _editing, _changed;
        private readonly HubView.Content _content = new HubView.Content();
        private readonly HubView _view = new HubView();

        private Key _key = Key.F9, _toolsKey = Key.Insert;
        private string _keyRaw, _toolsKeyRaw;
        private Key _held;
        private float _repeatAt;

        private void Awake()
        {
            _instance = this;
            AppDomain.CurrentDomain.SetData(OpenKey, false);
        }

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
            _selected = null;
            _editing = false;
            _lastOn.Clear();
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
                        Plugin.Log.LogWarning($"{info.Metadata.Name} has a {EntryTypeName} class without usable 'Commands' or 'Open'; skipped.");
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
            _tools = HubEntry.TryCreate(PluginInfo.Guid + ".tools", PluginInfo.Version, typeof(TestToolsEntry));
            _entries.Insert(0, _tools);
            _wasOpen = new bool[_entries.Count];
            Plugin.Log.LogInfo($"Dev menus found: {string.Join(", ", _entries.Select(e => $"{e.Title} ({(e.HasCommands ? e.Commands(OpenOwnMenu).Count + " commands" : "own menu")})"))}.");
        }

        /// <summary>Asks the mods whether one of them handles extra team money right now.</summary>
        internal static bool OfferMoney(int thousands)
        {
            if (!_instance) return false;
            foreach (var e in _instance._entries) if (e.TakesMoney(thousands)) return true;
            return false;
        }

        // =====================================================================
        //  Pages
        // =====================================================================

        private string Page
        {
            get => _byMod ? _modPage : _categoryPage;
            set { if (_byMod) _modPage = value; else _categoryPage = value; }
        }

        private IEnumerable<Command> AllCommands => _entries.Where(e => !e.Broken).SelectMany(e => e.Commands(OpenOwnMenu));

        private List<string> Pages()
        {
            var pages = new List<string> { Pinned };
            if (_byMod) pages.AddRange(_entries.Where(e => !e.Broken).Select(e => e.Guid));
            else
            {
                var used = new HashSet<string>(AllCommands.Select(c => Categories.Known(c.Category)));
                pages.AddRange(Categories.All.Where(used.Contains));
            }
            return pages;
        }

        private string PageTitle(string page) => page == Pinned ? Lang.T("Pinned", "Favoris")
            : _byMod ? _entries.FirstOrDefault(e => e.Guid == page)?.Title ?? page : Categories.Title(page);

        /// <summary>The page's lines in groups: categories inside a mod, mods everywhere else.</summary>
        private List<HubView.Group> Groups(string page)
        {
            var groups = new List<HubView.Group>();
            void Add(string title, IEnumerable<Command> from)
            {
                var list = from.ToList();
                if (list.Count > 0) groups.Add(new HubView.Group { Title = title, Commands = list });
            }
            if (page != Pinned && _byMod)
            {
                var entry = _entries.FirstOrDefault(e => e.Guid == page);
                if (entry == null) return groups;
                foreach (var category in Categories.All)
                    Add(Categories.Title(category), entry.Commands(OpenOwnMenu).Where(c => Categories.Known(c.Category) == category));
            }
            else
                foreach (var entry in _entries.Where(e => !e.Broken))
                    Add(entry.Title, entry.Commands(OpenOwnMenu).Where(c => page == Pinned ? Pins.Has(c) : Categories.Known(c.Category) == page));
            return groups;
        }

        /// <summary>Reads the whole page again. Done on every key and a few times per second.</summary>
        private void Refresh()
        {
            _refreshAt = Time.unscaledTime + RefreshEvery;
            var pages = Pages();
            int at = pages.IndexOf(Page);
            if (at < 0) Page = pages[at = Math.Min(1, pages.Count - 1)];

            var c = _content;
            c.ByMod = _byMod;
            c.Title = PageTitle(Page);
            c.Previous = PageTitle(pages[(at + pages.Count - 1) % pages.Count]);
            c.Next = PageTitle(pages[(at + 1) % pages.Count]);
            c.Groups = Groups(Page);
            var lines = c.Groups.SelectMany(g => g.Commands).ToList();
            foreach (var line in lines) line.Refresh();
            if (_selected == null || !lines.Contains(_selected))
            {
                _editing = false;
                _selected = _lastOn.TryGetValue(Page, out var last) && lines.Contains(last) ? last : lines.FirstOrDefault();
            }
            if (_selected != null) _lastOn[Page] = _selected;
            if (_selected == null || !_selected.HasValue || _selected.Blocked != null) _editing = false;

            var owner = _byMod && Page != Pinned ? _entries.FirstOrDefault(e => e.Guid == Page) : null;
            c.Accent = owner?.Accent ?? _tools.Accent;
            c.Selected = _selected;
            c.Editing = _editing;
            c.Warning = _selected?.Blocked;
            c.Status = Time.unscaledTime < _statusUntil ? _status : null;
            c.Info = (_selected?.Entry ?? owner)?.Info() ?? new List<string>();
            if (lines.Count == 0)
                c.Info = new List<string> { Page == Pinned ? Lang.T("Nothing pinned yet. Right Shift on a command pins it here.", "Aucun favori. Maj droite sur une commande l'épingle ici.")
                    : Lang.T("This mod is still starting.", "Ce mod est encore en train de démarrer.") };
            c.Keys = Keys();
        }

        private string Keys()
        {
            if (_editing)
                return Lang.T("Left/Right: value   Enter: ", "Gauche/Droite : valeur   Entrée : ") + (_selected.Live ? Lang.T("OK", "valider") : Lang.T("run", "lancer"))
                    + Lang.T("   Up/Down: leave the value", "   Haut/Bas : sortir du réglage");
            string enter = _selected == null ? "" : _selected.HasValue ? Lang.T("   Enter: set", "   Entrée : régler")
                : _selected.HasSwitch ? Lang.T("   Enter: switch", "   Entrée : changer") : Lang.T("   Enter: run", "   Entrée : lancer");
            string pin = _selected == null ? "" : Pins.Has(_selected) ? Lang.T("   Right Shift: unpin", "   Maj droite : désépingler") : Lang.T("   Right Shift: pin", "   Maj droite : épingler");
            return (_byMod ? Lang.T("Left/Right: mod", "Gauche/Droite : mod") : Lang.T("Left/Right: category", "Gauche/Droite : catégorie"))
                + enter + pin + Lang.T($"   {ModConfig.HubKey.Value}: close", $"   {ModConfig.HubKey.Value} : fermer");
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
                SetOpen(false);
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
                ReadKeys(kb);
                if (_open && Time.unscaledTime >= _refreshAt) Refresh();
            }
            catch (Exception e)
            {
                SetStatus(Lang.T("Error: ", "Erreur : ") + e.Message);
                Plugin.Log.LogError($"Dev menu: {e}");
            }
        }

        private void ReadKeys(Keyboard kb)
        {
            if (_keyRaw != ModConfig.HubKey.Value) _key = KeyChoices.Parse(_keyRaw = ModConfig.HubKey.Value, Key.F9);
            if (_toolsKeyRaw != ModConfig.ToolsKey.Value) _toolsKey = KeyChoices.Parse(_toolsKeyRaw = ModConfig.ToolsKey.Value, Key.Insert);

            if (kb[_key].wasPressedThisFrame)
            {
                _pending = null;
                if (_open) { SetOpen(false); return; }
                // From an older mod's own menu: back here, on its page.
                foreach (var e in _entries)
                {
                    if (e.HasCommands || !e.Open) continue;
                    e.Open = false;
                    GoTo(e);
                }
                SetOpen(true);
                return;
            }
            if (kb[_toolsKey].wasPressedThisFrame && _toolsKey != _key) { ShortcutTo(_tools); return; }

            if (_pending != null)
            {
                // That menu reads Enter by itself: opened on the same press, it would also run its first line.
                if (EnterDown(kb)) return;
                var e = _pending;
                _pending = null;
                ShowOwnMenu(e);
                return;
            }
            if (!_open) return;

            if (Pressed(kb, Key.UpArrow)) Move(-1);
            else if (Pressed(kb, Key.DownArrow)) Move(1);
            else if (Pressed(kb, Key.LeftArrow)) Side(-1);
            else if (Pressed(kb, Key.RightArrow)) Side(1);
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Enter();
            else if (kb.backspaceKey.wasPressedThisFrame) SwitchSort();
            else if (kb.rightShiftKey.wasPressedThisFrame && _selected != null) { LeaveValue(); Pins.Toggle(_selected); }
            else return;
            if (_open) Refresh();
        }

        /// <summary>Pressed now, or held long enough to repeat.</summary>
        private bool Pressed(Keyboard kb, Key k)
        {
            KeyControl control = kb[k];
            float now = Time.unscaledTime;
            if (control.wasPressedThisFrame) { _held = k; _repeatAt = now + .35f; return true; }
            if (_held != k || !control.isPressed || now < _repeatAt) return false;
            _repeatAt = now + .07f;
            return true;
        }

        private void Move(int step)
        {
            LeaveValue();
            var lines = _content.Groups.SelectMany(g => g.Commands).ToList();
            if (lines.Count == 0) return;
            _selected = lines[(Math.Max(0, lines.IndexOf(_selected)) + step + lines.Count) % lines.Count];
            _statusUntil = 0f;
        }

        private void Side(int step)
        {
            if (_editing)
            {
                try { _selected.Change(step); _changed = true; }
                catch (Exception e) { Failed(e); }
                return;
            }
            var pages = Pages();
            Page = pages[(Math.Max(0, pages.IndexOf(Page)) + step + pages.Count) % pages.Count];
            _selected = null;
            _statusUntil = 0f;
        }

        private void Enter()
        {
            if (_selected == null) return;
            _selected.Refresh();
            if (_selected.Blocked != null) return; // the reason is already on screen
            if (_selected.HasValue && !_editing) { _editing = true; _changed = false; return; }
            if (_selected.Live) { LeaveValue(); return; }

            var c = _selected;
            string value = c.Value;
            try
            {
                string result = c.Run();
                c.Refresh();
                if (!string.IsNullOrEmpty(result)) SetStatus(result);
                if (c.Entry.HasCommands) Remember(c, value);
            }
            catch (Exception e) { Failed(e); }
        }

        /// <summary>Back from a value to the list. A value that applied as it changed goes to the history now.</summary>
        private void LeaveValue()
        {
            if (_editing && _changed && _selected.Live)
            {
                _selected.Refresh();
                Remember(_selected, _selected.Value);
            }
            _editing = _changed = false;
        }

        private static void Remember(Command c, string value) =>
            History.Remember(c.Entry.Title, c.Label + (c.HasSwitch ? "  " + HubView.State(c.On) : value != null ? "  " + value : ""));

        private void Failed(Exception e)
        {
            SetStatus(Lang.T("Failed, see the log.", "Échec, voir le log."));
            Plugin.Log.LogError($"{_selected?.Id}: {e}");
        }

        /// <summary>Mods or categories, staying on the same command.</summary>
        private void SwitchSort()
        {
            LeaveValue();
            bool pinned = Page == Pinned;
            _byMod = !_byMod;
            if (pinned) Page = Pinned;
            else if (_selected != null) Page = _byMod ? _selected.Entry.Guid : Categories.Known(_selected.Category);
        }

        private void GoTo(HubEntry e)
        {
            _byMod = true;
            _modPage = e.Guid;
            _selected = null;
        }

        /// <summary>A mod's own key: its page here, or closes the window if it is already there.</summary>
        private void ShortcutTo(HubEntry e)
        {
            if (_open && _byMod && _modPage == e.Guid) { SetOpen(false); return; }
            LeaveValue();
            GoTo(e);
            SetOpen(true);
        }

        private void SetOpen(bool open)
        {
            if (!open) LeaveValue();
            if (_open != open) AppDomain.CurrentDomain.SetData(OpenKey, open);
            _open = open;
            _held = Key.None;
            if (!open) return;
            foreach (var e in _entries) if (!e.HasCommands && e.Open) e.Open = false;
            Refresh();
        }

        // =====================================================================
        //  Own menus: the shortcuts of every mod, and the whole menu of the mods too old for this window
        // =====================================================================

        private static bool EnterDown(Keyboard kb) =>
            kb.enterKey.isPressed || kb.numpadEnterKey.isPressed ||
            kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

        /// <summary>Turns the menus we opened while they were off back off, once closed (or all of them).</summary>
        private void RestoreDisabled(bool all)
        {
            foreach (var e in _entries)
                if (e.EnabledByHub && (all || !e.Open)) e.TurnBackOff();
        }

        private void OnApplicationQuit() => RestoreDisabled(true);

        private void WatchMenus()
        {
            _entries.RemoveAll(e => e.Broken && !e.HasCommands);
            if (_wasOpen.Length != _entries.Count) _wasOpen = new bool[_entries.Count];

            // A mod's own key opens its own menu: show its page here instead.
            foreach (var e in _entries)
            {
                if (!e.HasCommands || !e.Open) continue;
                e.Open = false;
                ShortcutTo(e);
                break;
            }

            int justOpened = -1;
            bool any = false;
            for (int i = 0; i < _entries.Count; i++)
            {
                bool open = !_entries[i].HasCommands && _entries[i].Open;
                if (open && !_wasOpen[i]) justOpened = i;
                _wasOpen[i] = open;
                any |= open;
            }

            if (justOpened >= 0)
            {
                SetOpen(false);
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

        private void OpenOwnMenu(HubEntry e) => _pending = e;

        private void ShowOwnMenu(HubEntry e)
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
            foreach (var other in _entries) if (other != e && !other.HasCommands && other.Open) other.Open = false;
            SetOpen(false);
            e.Open = true;
        }

        private static bool NoTextInput()
        {
            try { return SemiFunc.NoTextInputsActive(); }
            catch { return true; }
        }

        private void SetStatus(string msg)
        {
            _status = msg;
            _statusUntil = Time.unscaledTime + 6f;
        }

        private void OnGUI()
        {
            if (!ModConfig.Enabled.Value || Event.current.type != EventType.Repaint) return;
            if (_open) _view.Draw(_content);
            else if (_anyMenuOpen && ModConfig.ShowHint.Value) _view.DrawHint();
        }
    }
}
