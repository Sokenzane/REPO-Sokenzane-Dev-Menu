using System;
using System.Collections.Generic;

namespace DevHub
{
    /// <summary>One line of the menu, built from what a mod describes in DevHubEntry.Commands (see docs/DEVELOPMENT.md).</summary>
    internal sealed class Command
    {
        public readonly HubEntry Entry;
        /// <summary>Unique among all mods: pinned commands are saved with it.</summary>
        public readonly string Id;
        public readonly string Category;

        private readonly Func<string> _label, _run, _value, _blocked;
        private readonly Action<int> _change;
        private readonly Func<bool> _on;

        public Command(HubEntry entry, IDictionary<string, object> from)
        {
            T Get<T>(string key) where T : class => from.TryGetValue(key, out var o) ? o as T : null;
            Entry = entry;
            Id = entry.Guid + "/" + Get<string>("id");
            Category = Get<string>("category") ?? Categories.Other;
            _label = Get<Func<string>>("label");
            _run = Get<Func<string>>("run");
            _value = Get<Func<string>>("value");
            _change = Get<Action<int>>("change");
            _on = Get<Func<bool>>("on");
            _blocked = Get<Func<string>>("blocked");
            if (_label == null || _run == null && _change == null) throw new ArgumentException($"command '{Id}' has no label or nothing to do");
        }

        /// <summary>The only line of a mod too old to describe its commands: opens its own menu.</summary>
        public Command(HubEntry entry, Action open)
        {
            Entry = entry;
            Id = entry.Guid + "/open";
            Category = Categories.Other;
            _label = () => Lang.T("Open its menu", "Ouvrir son menu");
            _run = () => { open(); return null; };
        }

        /// <summary>Left / Right change something.</summary>
        public bool HasValue => _value != null && _change != null;
        public bool HasSwitch => _on != null;
        /// <summary>The value applies as it changes, there is nothing to run.</summary>
        public bool Live => _run == null;

        // What is on screen, read a few times per second.
        public string Label { get; private set; } = "";
        public string Value { get; private set; }
        public bool On { get; private set; }
        public string Blocked { get; private set; }

        public void Refresh()
        {
            try
            {
                Label = _label() ?? "";
                Value = HasValue ? _value() ?? "" : null;
                On = _on != null && _on();
                Blocked = _blocked?.Invoke();
            }
            catch (Exception e)
            {
                // Between two scenes most game objects are gone: say so and try again at the next refresh.
                Blocked = Lang.T("Not available right now.", "Indisponible pour l'instant.");
                Plugin.Log.LogDebug($"{Id}: {e.Message}");
            }
        }

        public string Run() => _run();
        public void Change(int step) => _change(step);
    }

    internal static class Categories
    {
        public const string Other = "other";

        /// <summary>In the order of the menu.</summary>
        public static readonly string[] All = { "players", "moves", "monsters", "items", "money", "actions", "settings", "draws", "display", Other };

        /// <summary>A category from a newer mod goes last instead of disappearing.</summary>
        public static string Known(string id) => Array.IndexOf(All, id) >= 0 ? id : Other;

        public static string Title(string id)
        {
            switch (id)
            {
                case "players": return Lang.T("Players", "Joueurs");
                case "moves": return Lang.T("Moves", "Déplacements");
                case "monsters": return Lang.T("Monsters", "Monstres");
                case "items": return Lang.T("Items", "Objets");
                case "money": return Lang.T("Money", "Argent");
                case "actions": return Lang.T("Actions", "Actions");
                case "settings": return Lang.T("Settings", "Réglages");
                case "draws": return Lang.T("Draws", "Tirages");
                case "display": return Lang.T("Display", "Affichage");
                default: return Lang.T("Other", "Autres");
            }
        }
    }
}
