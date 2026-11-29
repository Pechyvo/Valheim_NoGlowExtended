using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Pechyvo.NoGlowExpanded
{
    internal static partial class NoGlowExpanded
    {
        private static ConfigEntry<bool>? _hideForgeGlow;
        private static ConfigEntry<string> _forgeGlowPrefabs = null!;
        private const string ForgeGlowName = "UpgraderGlow";
        private const string ForgeGlowKey = "Hide Forge of Potential glow";
        private static readonly HashSet<GameObject> HiddenForgeGlows = new();
        private static readonly Dictionary<GameObject, int> SelectedForgeGear = new();
        private static readonly HashSet<int> ForgeGlowPrefabHashes = new();

        private static void RefreshForgeGlow()
        {
            RestoreForgeGlow();
            foreach (var gear in SelectedForgeGear)
                if (gear.Key != null) HideAttachedForgeGlow(gear.Key, gear.Value);
            if (_hideForgeGlow?.Value != true && ForgeGlowPrefabHashes.Count == 0) return;
            foreach (var transform in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                ApplyWorldForgeGlow(transform);
        }

        private static void ReadForgeGlowPrefabs()
        {
            ForgeGlowPrefabHashes.Clear();
            foreach (var name in ReadNames(_forgeGlowPrefabs.Value))
                ForgeGlowPrefabHashes.Add(name.GetStableHashCode());

            PruneSelectedForgeGear();
        }

        private static void PruneSelectedForgeGear()
        {
            List<GameObject>? stale = null;
            foreach (var gear in SelectedForgeGear)
                if (gear.Key == null || !ForgeGlowPrefabHashes.Contains(gear.Value))
                    (stale ??= new List<GameObject>()).Add(gear.Key!);
            if (stale == null) return;
            foreach (var root in stale) SelectedForgeGear.Remove(root);
        }

        private static void ApplyWorldForgeGlow(Transform node)
        {
            if (_hideForgeGlow?.Value == true)
                HideForgeGlow(node);
            else if (ForgeGlowPrefabHashes.Count > 0)
                ApplyDroppedForgeGlow(node.gameObject);
        }

        private static void ApplyDroppedForgeGlow(GameObject root)
        {
            if (!root.TryGetComponent<ItemDrop>(out _)) return;
            HideAttachedForgeGlow(root, PrefabName(root.name).GetStableHashCode());
        }

        private static void HideForgeGlow(Transform node)
        {
            if (!IsForgeGlow(node) || !node.gameObject.activeSelf) return;
            HiddenForgeGlows.Add(node.gameObject);
            node.gameObject.SetActive(false);
        }

        private static bool IsForgeGlow(Transform node)
            => node.name.Equals(ForgeGlowName, StringComparison.OrdinalIgnoreCase)
                || node.name.Equals(ForgeGlowName + "(Clone)", StringComparison.OrdinalIgnoreCase);

        private static void RestoreForgeGlow()
        {
            foreach (var glow in HiddenForgeGlows)
            {
                if (glow != null) glow.SetActive(true);
            }
            HiddenForgeGlows.Clear();
        }

        private static void HideAttachedForgeGlow(GameObject root, int itemHash)
        {
            if (_hideForgeGlow?.Value != true && !ForgeGlowPrefabHashes.Contains(itemHash)) return;
            HiddenForgeGlows.RemoveWhere(glow => glow == null);
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
                HideForgeGlow(node);
        }

        private static void ApplyEquippedForgeGlow(int itemHash, GameObject root)
        {
            if (root == null) return;
            if (ForgeGlowPrefabHashes.Contains(itemHash))
            {
                PruneSelectedForgeGear();
                SelectedForgeGear[root] = itemHash;
            }
            HideAttachedForgeGlow(root, itemHash);
        }

        [HarmonyPatch(typeof(VisEquipment), "AttachItem")]
        private static class HideHeldForgeGlow
        {
            private static void Postfix(int itemHash, GameObject __result) => ApplyEquippedForgeGlow(itemHash, __result);
        }

        [HarmonyPatch(typeof(VisEquipment), "AttachArmor")]
        private static class HideWornForgeGlow
        {
            private static void Postfix(int itemHash, List<GameObject> __result)
            {
                if (__result == null) return;
                foreach (var root in __result) ApplyEquippedForgeGlow(itemHash, root);
            }
        }
    }
}
