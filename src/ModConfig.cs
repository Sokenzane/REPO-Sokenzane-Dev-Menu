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

        public static void Bind(ConfigFile cfg)
        {
            const string g = "1. General";
            Enabled = cfg.Bind(g, "Enabled", true, "Turn the hub on or off.");
            HubKey = cfg.Bind(g, "HubKey", "F9",
                KeyChoices.Describe("Key that opens the hub. Pressed while a dev menu is open, it goes back to the hub."));
            OneMenuAtATime = cfg.Bind(g, "OneMenuAtATime", true,
                "When a dev menu opens (from the hub or its own key), close the other ones so they never overlap.");
            ShowHint = cfg.Bind(g, "ShowHint", true, "While a dev menu is open, show a small reminder of the hub key above it.");
            ToolsKey = cfg.Bind("2. Test tools", "ToolsKey", "Insert",
                KeyChoices.Describe("Key that opens the test tools (god mode, regen, damage meter...). They are also listed in the hub."));
        }
    }
}
