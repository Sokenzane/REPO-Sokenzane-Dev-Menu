using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace DevHub
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance { get; private set; }
        /// <summary>Lives as long as the game: runs the coroutines.</summary>
        internal static MonoBehaviour Host { get; private set; }
        internal static ManualLogSource Log { get; private set; }

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);

            // Runs on its own persistent, hidden GameObject (BepInEx's manager can be destroyed on scene load).
            var host = new GameObject("DevHub.Runtime");
            host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(host);
            host.AddComponent<HubMenu>();
            Host = host.AddComponent<TestTools>();
            var harmony = new HarmonyLib.Harmony(PluginInfo.Guid);
            TestTools.Patch(harmony);
            Ghost.Init(host, harmony);
            Dummies.Patch(harmony);
            TestMonster.Patch(harmony);
            ShopItems.Patch(harmony);
            Unseen.Init(harmony);

            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded.");
        }
    }

    internal static class PluginInfo
    {
        public const string Guid = "Sokenzane.DevHub";
        public const string Name = "Sokenzane Mods Dev Menu";
        public const string Version = "1.10.0";
    }
}
