using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Pechyvo.NoGlowExpanded
{
    internal static partial class NoGlowExpanded
    {
        private const string MuteIdleSoundLabel = "Mute idle sound";
        private static ConfigEntry<bool> _defaultMuteIdleSound = null!;
        private static ConfigEntry<string> _idleSoundPrefabs = null!;
        private static readonly HashSet<AudioSource> MutedIdleAudio = new();

        private static void BindAudioSettings(ConfigFile config)
        {
            _defaultMuteIdleSound = BindEffectSetting(config, "Defaults", MuteIdleSoundLabel, true,
                "Mute detected looping equipment sounds on gear set to Use defaults. Re-equip to apply.", EffectOrder.IdleSound);
            _idleSoundPrefabs = BindEffectSetting(config, ConfigMigration.CustomPrefabs, MuteIdleSoundLabel, "",
                "Comma-separated prefab IDs. Mutes attached looping audio. Explicit item overrides take precedence. Re-equip to apply.",
                EffectOrder.IdleSound);
            _defaultMuteIdleSound.SettingChanged += OnSettingChanged;
            _idleSoundPrefabs.SettingChanged += OnSettingChanged;
        }

        private static bool IsIdleAudio(AudioSource source, GameObject prefab)
            => source.loop && IsAttachedGearEffect(source, prefab);

        private static bool HasIdleSoundControl(string prefab)
            => ArmoryEffects.TryGetValue(prefab, out var effects) && effects.IdleSound;

        private static void MuteIdleAudio(string name, GameObject prefab, bool log)
        {
            var changed = 0;
            foreach (var source in prefab.GetComponentsInChildren<AudioSource>(true))
            {
                if (source.mute || !IsIdleAudio(source, prefab) || !MutedIdleAudio.Add(source)) continue;
                source.mute = true;
                changed++;
            }
            if (log) _logger.LogInfo($"'{name}': muted {changed} looping audio source(s).");
        }

        private static void RestoreIdleAudio()
        {
            foreach (var source in MutedIdleAudio)
            {
                if (source != null) source.mute = false;
            }
            MutedIdleAudio.Clear();
        }
    }
}
