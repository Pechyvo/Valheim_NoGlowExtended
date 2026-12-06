using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pechyvo.NoGlowExpanded
{
    [BepInPlugin(PluginInfo.VanillaGearGUID, PluginInfo.PluginName + " - Vanilla Gear", PluginInfo.PluginSemanticVersion)]
    [BepInDependency(PluginInfo.PluginGUID)]
    internal sealed class VanillaGearPlugin : BaseUnityPlugin
    {
        private void Awake()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;

            var globalConfig = Chainloader.PluginInfos[PluginInfo.PluginGUID].Instance.Config;
            ConfigMigration.ImportLegacyConfig(Config, PluginInfo.VanillaGearGUID, Logger);
            NoGlowExpanded.BindVanillaGear(Config, globalConfig, Logger);
        }
    }
}
