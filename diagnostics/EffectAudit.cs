using System;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Pechyvo.NoGlowExpanded
{
    internal static class EffectAudit
    {
        private enum AuditScope { HeldGear, FullCatalog }

        private static ConfigEntry<KeyboardShortcut>? _shortcut;
        private static ConfigEntry<AuditScope>? _scope;
        private static ManualLogSource _logger = null!;

        internal static void Bind(ConfigFile config, ManualLogSource logger)
        {
            _logger = logger;
            _shortcut = config.Bind(ConfigMigration.DebugSection, "Write effect audit", new KeyboardShortcut(KeyCode.F10),
                new ConfigDescription("Write a read-only item effect report while in a world with Verbose logging enabled.",
                    null, new NoGlowExpanded.ConfigurationManagerAttributes { IsAdvanced = true }));
            _scope = config.Bind(ConfigMigration.DebugSection, "Effect audit scope", AuditScope.HeldGear,
                new ConfigDescription("Inspect the live items in your hands, or include every registered item prefab.",
                    null, new NoGlowExpanded.ConfigurationManagerAttributes { IsAdvanced = true }));
        }

        internal static void Tick()
        {
            if (_shortcut?.Value.IsDown() == true && Player.m_localPlayer != null && ObjectDB.instance != null)
            {
                try { WriteReport(); }
                catch (Exception exception) { _logger.LogError(exception); }
            }
        }

        private static void WriteReport()
        {
            var report = new StringBuilder();
            var equipment = Player.m_localPlayer.GetComponentInChildren<VisEquipment>(true);
            report.AppendLine("[Live held items]");
            if (equipment != null)
            {
                DescribeHand(equipment, "m_leftItemInstance", "Left hand", report);
                DescribeHand(equipment, "m_rightItemInstance", "Right hand", report);
            }
            else
            {
                report.AppendLine("Player equipment is unavailable.");
            }

            if (_scope?.Value == AuditScope.FullCatalog) DescribeCatalog(report);

            var filename = $"NoGlowEffectAudit-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt";
            var path = Path.Combine(Paths.BepInExRootPath, filename);
            File.WriteAllText(path, report.ToString(), Encoding.UTF8);
            _logger.LogInfo($"Effect audit written to {path}");
        }

        private static void DescribeHand(VisEquipment equipment, string fieldName, string label, StringBuilder report)
        {
            var field = AccessTools.Field(typeof(VisEquipment), fieldName);
            if (field == null)
            {
                report.AppendLine($"{label}: equipment field unavailable.");
                return;
            }
            var item = field.GetValue(equipment) as GameObject;
            if (item == null)
            {
                report.AppendLine($"{label}: empty.");
                return;
            }
            report.AppendLine($"{label}: {item.name}");
            Describe(item, report);
        }

        private static void DescribeCatalog(StringBuilder report)
        {
            var effects = new StringBuilder();
            report.AppendLine("\n[Registered item prefabs] Component presence does not prove passive visibility.");
            foreach (var prefab in ObjectDB.instance.m_items)
            {
                if (prefab == null || !prefab.TryGetComponent<ItemDrop>(out var item)) continue;
                effects.Clear();
                Describe(prefab, effects);
                if (effects.Length == 0) continue;
                var token = item.m_itemData.m_shared.m_name;
                var label = Localization.instance?.Localize(token) ?? token;
                report.AppendLine($"\n[{prefab.name}] {label} ({token})");
                report.Append(effects);
            }
        }

        private static void Describe(GameObject root, StringBuilder report)
        {
            foreach (var light in root.GetComponentsInChildren<Light>(true))
                Line(root, light, report, $"Light enabled={light.enabled} intensity={light.intensity} range={light.range}");
            foreach (var controller in root.GetComponentsInChildren<LightLod>(true))
                Line(root, controller, report, $"LightLod enabled={controller.enabled}");
            foreach (var controller in root.GetComponentsInChildren<LightFlicker>(true))
                Line(root, controller, report, $"LightFlicker enabled={controller.enabled}");
            foreach (var particle in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var renderer = particle.GetComponent<ParticleSystemRenderer>();
                Line(root, particle, report, $"Particles rendererEnabled={renderer != null && renderer.enabled} " +
                    $"playOnAwake={particle.main.playOnAwake} looping={particle.main.loop} " +
                    $"playing={particle.isPlaying} count={particle.particleCount} particleLights={particle.lights.enabled}");
            }
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !material.HasProperty("_EmissionColor")) continue;
                    var emission = material.GetColor("_EmissionColor");
                    var keyword = material.IsKeywordEnabled("_EMISSION");
                    if (!keyword && emission.maxColorComponent <= 0f) continue;
                    Line(root, renderer, report, $"Emission candidate material={material.name} shader={material.shader.name} " +
                        $"keyword={keyword} color={emission}");
                }
            }
            foreach (var audio in root.GetComponentsInChildren<AudioSource>(true))
            {
                Line(root, audio, report, $"Audio clip={audio.clip?.name ?? "(none assigned)"} " +
                    $"enabled={audio.enabled} muted={audio.mute} loop={audio.loop} playOnAwake={audio.playOnAwake} playing={audio.isPlaying}");
            }
        }

        private static void Line(GameObject root, Component component, StringBuilder report, string detail)
        {
            var child = component.transform;
            var path = child.name;
            while (child != root.transform && child.parent != null)
            {
                child = child.parent;
                path = child.name + "/" + path;
            }
            report.AppendLine($"  {path} [activeSelf={component.gameObject.activeSelf}, activeInHierarchy={component.gameObject.activeInHierarchy}] {detail}");
        }
    }
}
