using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace Pechyvo.NoGlowExpanded
{
    internal static class ConfigMigration
    {
        internal const string CustomPrefabs = "Custom Prefabs";
        internal const string WorldLight = "Suppress world light";
        internal const string Particles = "Hide particles";
        internal const string MaterialGlow = "Suppress material glow";
        internal const string DebugSection = "Debug";

        internal static void ImportLegacyConfig(ConfigFile destination, string pluginGuid, ManualLogSource logger)
        {
            var oldGuid = PluginInfo.LegacyPluginGUID + pluginGuid.Substring(PluginInfo.PluginGUID.Length);
            var path = Path.Combine(Path.GetDirectoryName(destination.ConfigFilePath)!, oldGuid + ".cfg");
            if (!File.Exists(path)) return;

            var marker = new ConfigDefinition("Migration", "Imported legacy plugin ID");
            if (GetUnboundValues(destination) is not { } target)
            {
                logger.LogWarning($"Could not import {oldGuid}.cfg.");
                return;
            }
            if (target.ContainsKey(marker)) return;

            var legacy = new ConfigFile(path, false);
            if (GetUnboundValues(legacy) is not { } values) return;
            foreach (var entry in values)
                target.TryAdd(entry.Key, entry.Value);
            target[marker] = "true";
            destination.Save();
        }

        internal static void MigrateGlobalSettings(ConfigFile config, ManualLogSource logger)
        {
            // Move saved values before Bind consumes them. Explicitly empty new values take precedence.
            if (GetUnboundValues(config) is not { } saved)
            {
                logger.LogWarning("Could not migrate the old global settings.");
                return;
            }

            const string oldPrefabsSection = "Extra gear effects";
            Move(oldPrefabsSection, "DisableLights", CustomPrefabs, WorldLight);
            Move(oldPrefabsSection, "HideParticles", CustomPrefabs, Particles);
            Move(oldPrefabsSection, "SuppressMaterialGlow", CustomPrefabs, MaterialGlow);
            foreach (var key in new[] { "Logging level", "Write effect audit", "Effect audit scope" })
                Move("Debug and Tests", key, DebugSection, key);
            RemoveCheatSword(config);

            void Move(string oldSection, string oldKey, string newSection, string newKey)
            {
                if (!saved.Remove(new ConfigDefinition(oldSection, oldKey), out var value)) return;
                saved.TryAdd(new ConfigDefinition(newSection, newKey), value);
            }
        }

        internal static void RemoveCheatSword(ConfigFile config)
        {
            if (GetUnboundValues(config)?.Remove(new ConfigDefinition("Debug and Tests", "SwordCheat")) == true)
                config.Save();
        }

        internal static void MoveGearSettings(ConfigFile source, ConfigFile destination,
            IEnumerable<ConfigDefinition> definitions, ManualLogSource logger)
        {
            if (GetUnboundValues(source) is not { } oldValues || GetUnboundValues(destination) is not { } newValues)
            {
                logger.LogWarning("Could not migrate the existing gear settings.");
                return;
            }

            var migrated = new List<ConfigDefinition>();
            foreach (var key in definitions)
            {
                if (!oldValues.TryGetValue(key, out var value)) continue;
                if (!destination.ContainsKey(key)) newValues.TryAdd(key, value);
                migrated.Add(key);
            }
            if (migrated.Count == 0) return;

            // Persist the destination first so an interrupted migration can safely be retried.
            destination.Save();
            foreach (var key in migrated) oldValues.Remove(key);
            source.Save();
        }

        private static Dictionary<ConfigDefinition, string>? GetUnboundValues(ConfigFile config)
            => typeof(ConfigFile).GetProperty("OrphanedEntries", BindingFlags.Instance | BindingFlags.NonPublic)?
                .GetValue(config) as Dictionary<ConfigDefinition, string>;
    }
}
