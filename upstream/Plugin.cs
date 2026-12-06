using BepInEx;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pechyvo.NoGlowExpanded
{
    [BepInPlugin(PluginInfo.PluginGUID, PluginInfo.PluginName + " - Global Settings", PluginInfo.PluginSemanticVersion)]
    [BepInDependency(Jotunn.Main.ModGuid, BepInDependency.DependencyFlags.HardDependency)]
    [NetworkCompatibility(CompatibilityLevel.NotEnforced, VersionStrictness.None)]
    internal class Plugin : BaseUnityPlugin
    {
        private static readonly Harmony _harmony = new(PluginInfo.PluginGUID);
        private static bool _isInitialized = false;

        public void Awake()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                // do not run on dedicated server
                return;
            }
            if (_isInitialized)
            {
                return;
            }
            _isInitialized = true;

            _harmony.PatchAll();
            ConfigMigration.ImportLegacyConfig(Config, PluginInfo.PluginGUID, Logger);
            NoGlowExpanded.Bind(Config, Logger);
            PrefabManager.OnVanillaPrefabsAvailable += OnVanillaPrefabsAvailable;
        }

        public void OnDestroy()
        {
            if (!_isInitialized)
            {
                return;
            }
            _isInitialized = false;

            PrefabManager.OnVanillaPrefabsAvailable -= OnVanillaPrefabsAvailable;
            NoGlowExpanded.Shutdown();
            _harmony.UnpatchSelf();
        }

        private void Update()
        {
            if (NoGlowExpanded.VerboseLoggingEnabled) EffectAudit.Tick();
        }

        private static void OnVanillaPrefabsAvailable()
        {
            NoGlowExpanded.Apply();
        }
    }
}
