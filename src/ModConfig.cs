using BepInEx.Configuration;

namespace DevHub
{
    /// <summary>All settings are local (nothing is synced to other players).</summary>
    internal static class ModConfig
    {
        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<string> HubKey;
        public static ConfigEntry<bool> OneMenuAtATime;
        public static ConfigEntry<bool> ShowHint;
        public static ConfigEntry<string> ToolsKey;
        public static ConfigEntry<string> GhostKey;

        public static void Bind(ConfigFile cfg)
        {
            const string g = "1. General";
            Enabled = cfg.Bind(g, "Enabled", true, "Turn the menu on or off.");
            HubKey = cfg.Bind(g, "HubKey", "F9",
                KeyChoices.Describe("Key that opens and closes the menu."));
            OneMenuAtATime = cfg.Bind(g, "OneMenuAtATime", true,
                "For mods with their own menu only: when one opens, close the other ones so they never overlap.");
            ShowHint = cfg.Bind(g, "ShowHint", true, "For mods with their own menu only: show a small reminder of the F9 key above it.");
            GhostKey = cfg.Bind("2. Test tools", "GhostKey", "F2",
                KeyChoices.Describe("Key that turns ghost flight on or off without opening the menu."));
            ToolsKey = cfg.Bind("2. Test tools", "ToolsKey", "Insert",
                KeyChoices.Describe("Key that opens the menu on the General tools page (god mode, monsters, money, damage meter...)."));
        }
    }
}
