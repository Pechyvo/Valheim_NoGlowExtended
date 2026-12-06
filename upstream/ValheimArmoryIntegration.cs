using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pechyvo.NoGlowExpanded
{
    [BepInPlugin(PluginInfo.ValheimArmoryGUID, PluginInfo.PluginName + " - Valheim Armory", PluginInfo.PluginSemanticVersion)]
    [BepInDependency(PluginInfo.PluginGUID)]
    [BepInDependency(ArmoryGuid, BepInDependency.DependencyFlags.SoftDependency)]
    internal sealed partial class ValheimArmoryIntegration : BaseUnityPlugin
    {
        private const string ArmoryGuid = "MidnightsFX.ValheimArmory";
        internal const string Uncategorized = "Uncategorized";
        private (int Eligible, int Total, int UncategorizedEligible, int UncategorizedTotal)? _lastLogged;

        private void Awake()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null
                || !Chainloader.PluginInfos.TryGetValue(ArmoryGuid, out var armory)
                || armory.Instance == null) return;

            ConfigMigration.ImportLegacyConfig(Config, PluginInfo.ValheimArmoryGUID, Logger);
            ItemManager.OnItemsRegistered += RegisterGear;
        }

        private void OnDestroy() => ItemManager.OnItemsRegistered -= RegisterGear;

        private void RegisterGear()
        {
            var added = 0;
            var eligible = 0;
            var total = 0;
            var uncategorizedTotal = 0;
            var uncategorizedEligible = 0;
            var itemDatabase = ObjectDB.instance;
            foreach (var weapon in GetCandidates().OrderBy(entry => GearSorting.BiomeOrder(entry.Category)))
            {
                var uncategorized = weapon.Category == Uncategorized;
                var prefab = itemDatabase?.GetItemPrefab(weapon.Prefab);
                if (uncategorized)
                {
                    // Discovery only counts prefabs actually registered in this world.
                    if (prefab == null) continue;
                    uncategorizedTotal++;
                }
                total++;
                if (prefab == null) prefab = PrefabManager.Instance.GetPrefab(weapon.Prefab);
                if (prefab == null)
                {
                    LogSkipped(weapon.Prefab, "prefab was not registered");
                    continue;
                }
                if (!prefab.TryGetComponent<ItemDrop>(out var item))
                {
                    LogSkipped(weapon.Prefab, "prefab has no ItemDrop component");
                    continue;
                }
                var result = NoGlowExpanded.RegisterArmoryGear(Config, weapon.Prefab, prefab,
                    item.m_itemData.m_shared.m_name, weapon.Name, weapon.Category, weapon.WeaponType);
                if (result == NoGlowExpanded.ArmoryRegistration.NoSupportedEffects)
                {
                    LogSkipped(weapon.Prefab, "no supported lights, particles, or looping audio on the attached model");
                    continue;
                }
                eligible++;
                if (uncategorized) uncategorizedEligible++;
                if (result == NoGlowExpanded.ArmoryRegistration.Added) added++;
            }
            var counts = (eligible, total, uncategorizedEligible, uncategorizedTotal);
            if (NoGlowExpanded.BasicLoggingEnabled && (added > 0 || counts != _lastLogged))
            {
                Logger.LogInfo($"ValheimArmory: {eligible}/{total} candidates have effect settings; {total - eligible} skipped. " +
                    $"Uncategorized: {uncategorizedEligible}/{uncategorizedTotal} candidates have settings.");
                _lastLogged = counts;
            }
            if (eligible > 0) NoGlowExpanded.RefreshRegisteredGear();
        }

        private static IEnumerable<(string Prefab, string Name, string Category, string WeaponType)> GetCandidates()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in Catalog)
            {
                seen.Add(entry.Prefab);
                yield return entry;
            }
            if (ObjectDB.instance == null) yield break;

            var registeredNames = ModRegistry.GetItems(ArmoryGuid)
                .Where(item => item.ItemPrefab != null)
                .Select(item => item.ItemPrefab.name)
                .OrderBy(name => name, StringComparer.Ordinal);
            foreach (var name in registeredNames)
            {
                if (seen.Add(name))
                    yield return (name, name, Uncategorized, "");
            }
        }

        private void LogSkipped(string prefab, string reason)
        {
            if (NoGlowExpanded.VerboseLoggingEnabled)
                Logger.LogInfo($"Skipped '{prefab}': {reason}.");
        }
    }
}
