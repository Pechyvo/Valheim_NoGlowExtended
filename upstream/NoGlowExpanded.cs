using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace Pechyvo.NoGlowExpanded
{
    internal static partial class NoGlowExpanded
    {
       private static ConfigEntry<string> _lights = null!;
        private static ConfigEntry<string> _particles = null!;
        private static ConfigEntry<string> _emission = null!;
        private static ConfigEntry<bool> _defaultLights = null!;
        private static ConfigEntry<bool> _defaultParticles = null!;
        private static ConfigEntry<bool> _defaultEmission = null!;
        private enum DiagnosticLevel { Off, Basic, Verbose }
        private static ConfigEntry<DiagnosticLevel>? _loggingLevel;
        internal static bool BasicLoggingEnabled => _loggingLevel?.Value is DiagnosticLevel.Basic or DiagnosticLevel.Verbose;
        internal static bool VerboseLoggingEnabled => _loggingLevel?.Value == DiagnosticLevel.Verbose;
        private static readonly Dictionary<Renderer, Material[]> OriginalMaterials = new();
        private static readonly Dictionary<Material, Material> MutedMaterials = new();
        private static bool HasParticleControl(string prefab) => ArmoryEffects.TryGetValue(prefab, out var armory) ? armory.Particles
            : prefab != "MaceNeedle" && prefab != JotunPuffs
            && prefab is not ("AncientSeed" or "DragonEgg" or "SurtlingCore" or "BattleaxeSkullSplittur")
            && !WorldEmissionRenderers.ContainsKey(prefab)
            && !prefab.StartsWith("Mead", StringComparison.Ordinal);
        private static bool HasLightControl(string prefab) => ArmoryEffects.TryGetValue(prefab, out var armory) ? armory.Light
            : !LightlessGear.Contains(prefab);
        private static bool _prefabsReady;
        private static bool _vanillaGearBound;
        private static readonly Dictionary<string, ConfigEntry<EffectChoice>> GearChoices = new();
        private static readonly Dictionary<string, (bool Light, bool Particles, bool IdleSound)> ArmoryEffects = new(StringComparer.Ordinal);
        private static readonly HashSet<string> DiscoveredArmoryGear = new(StringComparer.Ordinal);
        private const string DualDyrnwynPrefab = "VADual_SwordDyrnwyn";
        private const string DyrnwynBladeMaterial = "Dyrnwyn_mat";

        [Flags]
        private enum EffectChoice
        {
            UseDefaults = 0, SuppressLight = 1, SuppressParticles = 2, SuppressBoth = 3,
            SuppressMaterialGlow = 4, SuppressLightAndGlow = 5, SuppressParticlesAndGlow = 6,
            SuppressAll = 7, KeepOriginalEffects = 8, MuteIdleSound = 16
        }

        // ConfigurationManager reads this tag by name and also supports the native enum editor.
        internal sealed class ConfigurationManagerAttributes
        {
            public bool? IsAdvanced;
            public string? DispName;
            public string? Category;
            public int? Order;
            public Action<ConfigEntryBase>? CustomDrawer;
        }

        private enum EffectOrder { RefinementGlow = 1, IdleSound, MaterialGlow, Particles, WorldLight }

        private static ConfigEntry<T> BindEffectSetting<T>(ConfigFile config, string section, string key,
            T defaultValue, string description, EffectOrder order, string? displayName = null)
            => config.Bind(section, key, defaultValue, new ConfigDescription(description, null,
                new ConfigurationManagerAttributes { Order = (int)order, DispName = displayName }));
        private static ManualLogSource _logger = null!;
        private static readonly HashSet<Light> DisabledLights = new();
        private static readonly HashSet<Behaviour> DisabledLightControllers = new();
        private static readonly HashSet<ParticleSystem> DisabledParticleLights = new();
        private static readonly HashSet<ParticleSystemRenderer> DisabledParticles = new();

        internal static void Bind(ConfigFile config, ManualLogSource logger)
        {
            _logger = logger;
            ConfigMigration.MigrateGlobalSettings(config, logger);
            const string refinementGlowLabel = "Hide refinement glow";
            _defaultLights = BindEffectSetting(config, "Defaults", ConfigMigration.WorldLight, true,
                "Turn off light cast onto nearby surfaces for gear set to Use defaults.", EffectOrder.WorldLight);
            _defaultParticles = BindEffectSetting(config, "Defaults", ConfigMigration.Particles, true,
                "Hide attached particle visuals for gear set to Use defaults.", EffectOrder.Particles);
            _defaultEmission = BindEffectSetting(config, "Defaults", ConfigMigration.MaterialGlow, true,
                "Suppress verified emissive materials for gear set to Use defaults.", EffectOrder.MaterialGlow);
            _hideForgeGlow = BindEffectSetting(config, "Defaults", ForgeGlowKey, false,
                "Hide the glow added by Forge of Potential refinement. This setting applies independently of each item's effect settings.",
                EffectOrder.RefinementGlow, refinementGlowLabel);
            _hideForgeGlow.SettingChanged += (_, _) => RefreshForgeGlow();
            _lights = BindEffectSetting(config, ConfigMigration.CustomPrefabs, ConfigMigration.WorldLight, "",
                "Comma-separated prefab IDs. Turns off light cast onto nearby surfaces. Dedicated settings take precedence. Re-equip to apply.", EffectOrder.WorldLight);
            _particles = BindEffectSetting(config, ConfigMigration.CustomPrefabs, ConfigMigration.Particles, "",
                "Comma-separated prefab IDs. Hides attached sparks, smoke, and similar particles. Dedicated settings take precedence. Re-equip to apply.", EffectOrder.Particles);
            _emission = BindEffectSetting(config, ConfigMigration.CustomPrefabs, ConfigMigration.MaterialGlow, "",
                "Comma-separated prefab IDs. Dims supported glowing surfaces, such as runes or blades. Dedicated settings take precedence. Re-equip to apply.", EffectOrder.MaterialGlow);
            _defaultLights.SettingChanged += OnSettingChanged;
            _defaultParticles.SettingChanged += OnSettingChanged;
            _defaultEmission.SettingChanged += OnSettingChanged;
            _lights.SettingChanged += OnSettingChanged;
            _particles.SettingChanged += OnSettingChanged;
            _emission.SettingChanged += OnSettingChanged;
            _forgeGlowPrefabs = BindEffectSetting(config, ConfigMigration.CustomPrefabs, ForgeGlowKey, "",
                "Comma-separated prefab IDs. Hide Forge of Potential refinement glow even when the global toggle is off. Re-equip to apply to held gear.",
                EffectOrder.RefinementGlow, refinementGlowLabel);
            BindAudioSettings(config);
            ReadForgeGlowPrefabs();
            _forgeGlowPrefabs.SettingChanged += (_, _) =>
            {
                ReadForgeGlowPrefabs();
                RefreshForgeGlow();
            };
            _loggingLevel = config.Bind(ConfigMigration.DebugSection, "Logging level", DiagnosticLevel.Off,
                new ConfigDescription("Off hides diagnostics. Basic shows registration totals. Verbose adds per-item effect counts and skip reasons. Warnings and errors are always logged.",
                    null, new ConfigurationManagerAttributes { IsAdvanced = true, Order = 100 }));
            EffectAudit.Bind(config, logger);
        }

        internal enum ArmoryRegistration { Added, AlreadyRegistered, NoSupportedEffects }

        internal static ArmoryRegistration RegisterArmoryGear(ConfigFile config, string prefab, GameObject root, string token, string fallbackName, string category, string weaponType)
        {
            if (GearChoices.ContainsKey(prefab)) return ArmoryRegistration.AlreadyRegistered;
            var light = Array.Exists(root.GetComponentsInChildren<Light>(true), component => IsAttachedGearEffect(component, root))
                || Array.Exists(root.GetComponentsInChildren<ParticleSystem>(true),
                    component => component.lights.enabled && IsAttachedGearEffect(component, root));
            var particles = Array.Exists(root.GetComponentsInChildren<ParticleSystemRenderer>(true),
                component => IsAttachedGearEffect(component, root));
            var idleSound = Array.Exists(root.GetComponentsInChildren<AudioSource>(true), source => IsIdleAudio(source, root));
            if (!light && !particles && !idleSound) return ArmoryRegistration.NoSupportedEffects;

            ArmoryEffects.Add(prefab, (light, particles, idleSound));
            if (category == ValheimArmoryIntegration.Uncategorized) DiscoveredArmoryGear.Add(prefab);
            BindGear(config, prefab, prefab, token, fallbackName, category, sortFamily: weaponType);
            return ArmoryRegistration.Added;
        }

        internal static void RefreshRegisteredGear()
        {
            if (_prefabsReady) Apply(armoryRefresh: true);
        }

        private static void BindGear(ConfigFile config, string prefab, string key, string token, string fallbackName,
            string category, string? sortFamily = null)
        {
            var open = false;
            var localized = token.Length == 0 ? null : Localization.instance?.Localize(token);
            var displayName = string.IsNullOrWhiteSpace(localized) || localized == token || localized.StartsWith("[", StringComparison.Ordinal)
                ? fallbackName : localized;
            var section = GearSorting.ConfigSection(category);
            var description = IsWorldObject(prefab) ? "Changes apply to supported loaded world objects immediately."
                : $"Visual effects for {prefab}. Re-equip after changing. Suppress options override Defaults.";
            if (DiscoveredArmoryGear.Contains(prefab))
                description += " Use defaults respects any matching Custom Prefabs lists first.";
            var entry = config.Bind(section, key, EffectChoice.UseDefaults, new ConfigDescription(description, null,
                new ConfigurationManagerAttributes
                {
                    DispName = displayName,
                    Category = category,
                    Order = GearSorting.WeaponOrder(sortFamily ?? prefab),
                    CustomDrawer = setting => DrawGearChoice((ConfigEntry<EffectChoice>)setting, ref open,
                        EmissionRenderers.ContainsKey(prefab) || WorldEmissionRenderers.ContainsKey(prefab) || prefab == DualDyrnwynPrefab,
                        HasLightControl(prefab), HasParticleControl(prefab), HasIdleSoundControl(prefab))
                }));
            GearChoices.Add(prefab, entry);
            entry.SettingChanged += OnSettingChanged;
        }


        private static void DrawGearChoice(ConfigEntry<EffectChoice> entry, ref bool open,
            bool supportsEmission, bool supportsLight, bool supportsParticles, bool supportsIdleSound)
        {
            GUILayout.BeginVertical();
            var label = entry.Value switch
            {
                EffectChoice.UseDefaults => "Use defaults",
                EffectChoice.KeepOriginalEffects => "Keep original effects",
                _ => "Custom"
            };
            if (GUILayout.Button((open ? "▼ " : "▶ ") + label)) open = !open;
            if (open)
            {
                if (GUILayout.Button("Use defaults")) entry.Value = EffectChoice.UseDefaults;
                if (GUILayout.Button("Keep original effects")) entry.Value = EffectChoice.KeepOriginalEffects;
                var custom = entry.Value != EffectChoice.UseDefaults && entry.Value != EffectChoice.KeepOriginalEffects;
                if (!custom && GUILayout.Button("Customize effects"))
                {
                    var visuals = (supportsEmission ? EffectChoice.SuppressMaterialGlow : 0)
                        | (supportsLight ? EffectChoice.SuppressLight : 0)
                        | (supportsParticles ? EffectChoice.SuppressParticles : 0);
                    entry.Value = visuals == 0 && supportsIdleSound ? EffectChoice.MuteIdleSound : visuals;
                }
                if (entry.Value != EffectChoice.UseDefaults && entry.Value != EffectChoice.KeepOriginalEffects)
                {
                    var light = supportsLight && GUILayout.Toggle(HasEffect(entry.Value, EffectChoice.SuppressLight), "Suppress world light");
                    var particles = supportsParticles && GUILayout.Toggle(HasEffect(entry.Value, EffectChoice.SuppressParticles), "Hide particles");
                    var emission = supportsEmission && GUILayout.Toggle(HasEffect(entry.Value, EffectChoice.SuppressMaterialGlow), "Suppress material glow");
                    var idleSound = supportsIdleSound && GUILayout.Toggle(HasEffect(entry.Value, EffectChoice.MuteIdleSound), MuteIdleSoundLabel);
                    var selected = (light ? EffectChoice.SuppressLight : 0)
                        | (particles ? EffectChoice.SuppressParticles : 0)
                        | (emission ? EffectChoice.SuppressMaterialGlow : 0)
                        | (idleSound ? EffectChoice.MuteIdleSound : 0);
                    entry.Value = selected == 0 ? EffectChoice.KeepOriginalEffects : selected;
                }
            }
            GUILayout.EndVertical();
        }

        private static bool HasEffect(EffectChoice choice, EffectChoice effect) => (choice & effect) != 0;

        private static void OnSettingChanged(object sender, EventArgs args)
        {
            if (_prefabsReady) Apply();
        }

        internal static void Apply(bool armoryRefresh = false)
        {
            _prefabsReady = true;
            if (!_vanillaGearBound) return;
            Restore();
            var resolvedGear = new Dictionary<string, GameObject?>(StringComparer.Ordinal);
            var lightNames = ReadNames(_lights.Value);
            var particleNames = ReadNames(_particles.Value);
            var emissionNames = ReadNames(_emission.Value);
            var idleSoundNames = ReadNames(_idleSoundPrefabs.Value);
            emissionNames.Remove(LegacyDyrnwynPrefab);
            // Older configs can still list these pickup-only candidates.
            lightNames.Remove("StaffThunderBlood");
            lightNames.Remove("StaffOrbofAhri");
            lightNames.Remove(LegacyDyrnwynPrefab);
            particleNames.Remove("StaffThunderBlood");
            particleNames.Remove("StaffOrbofAhri");
            particleNames.Remove(LegacyDyrnwynPrefab);
            foreach (var pair in GearChoices)
            {
                var choice = pair.Value.Value;
                if (choice == EffectChoice.UseDefaults)
                {
                    if (_defaultMuteIdleSound.Value && HasIdleSoundControl(pair.Key)) idleSoundNames.Add(pair.Key);
                }
                else
                {
                    idleSoundNames.Remove(pair.Key);
                    if (HasEffect(choice, EffectChoice.MuteIdleSound) && HasIdleSoundControl(pair.Key))
                        idleSoundNames.Add(pair.Key);
                }
                if (choice == EffectChoice.UseDefaults && DiscoveredArmoryGear.Contains(pair.Key)
                    && (lightNames.Contains(pair.Key) || particleNames.Contains(pair.Key) || emissionNames.Contains(pair.Key)))
                    continue;

                lightNames.Remove(pair.Key);
                particleNames.Remove(pair.Key);
                emissionNames.Remove(pair.Key);
                if (IsWorldObject(pair.Key)) continue;
                if (HasLightControl(pair.Key) && (HasEffect(choice, EffectChoice.SuppressLight)
                    || (choice == EffectChoice.UseDefaults && _defaultLights.Value))) lightNames.Add(pair.Key);
                if (HasParticleControl(pair.Key) && (HasEffect(choice, EffectChoice.SuppressParticles)
                    || (choice == EffectChoice.UseDefaults && _defaultParticles.Value))) particleNames.Add(pair.Key);
            }
            if (lightNames.Contains(DyrnwynPrefab)) lightNames.Add(LegacyDyrnwynPrefab);
            if (particleNames.Contains(DyrnwynPrefab)) particleNames.Add(LegacyDyrnwynPrefab);
            foreach (var name in emissionNames)
            {
                var prefab = ResolveGear(name);
                if (prefab != null) SuppressEmission(prefab, name, null);
            }
            foreach (var rule in EmissionRenderers)
            {
                var choice = GearChoices[rule.Key].Value;
                if (!HasEffect(choice, EffectChoice.SuppressMaterialGlow)
                    && (choice != EffectChoice.UseDefaults || !_defaultEmission.Value)) continue;
                SuppressEmission(rule.Key, rule.Value);
                if (rule.Key == DyrnwynPrefab) SuppressEmission(LegacyDyrnwynPrefab, "Viking_Sword (1)");
            }
            if (GearChoices.TryGetValue(DualDyrnwynPrefab, out var dualDyrnwyn)
                && (HasEffect(dualDyrnwyn.Value, EffectChoice.SuppressMaterialGlow)
                    || (dualDyrnwyn.Value == EffectChoice.UseDefaults && _defaultEmission.Value)))
            {
                var prefab = ResolveGear(DualDyrnwynPrefab);
                if (prefab != null)
                {
                    var before = OriginalMaterials.Count;
                    SuppressEmission(prefab, DualDyrnwynPrefab, null, DyrnwynBladeMaterial);
                    if (VerboseLoggingEnabled)
                        _logger.LogInfo($"Dual Dyrnwyn: suppressed material glow on {OriginalMaterials.Count - before} renderer(s).");
                }
            }
            foreach (var name in lightNames)
            {
                var prefab = ResolveGear(name);
                if (prefab == null) continue;
                var controllersChanged = 0;
                foreach (var controller in prefab.GetComponentsInChildren<LightLod>(true))
                {
                    if (!IsGearEffect(name, controller, prefab)) continue;
                    if (DisableLightController(controller)) controllersChanged++;
                }
                foreach (var controller in prefab.GetComponentsInChildren<LightFlicker>(true))
                {
                    if (!IsGearEffect(name, controller, prefab)) continue;
                    if (DisableLightController(controller)) controllersChanged++;
                }
                var changed = 0;
                foreach (var light in prefab.GetComponentsInChildren<Light>(true))
                {
                    if (!IsGearEffect(name, light, prefab)) continue;
                    if (!light.enabled || !DisabledLights.Add(light)) continue;
                    light.enabled = false;
                    changed++;
                }
                var particleLightsChanged = 0;
                foreach (var particles in prefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (!IsGearEffect(name, particles, prefab)) continue;
                    var lights = particles.lights;
                    if (!lights.enabled || !DisabledParticleLights.Add(particles)) continue;
                    lights.enabled = false;
                    particleLightsChanged++;
                }
                if (VerboseLoggingEnabled && (!armoryRefresh || ArmoryEffects.ContainsKey(name)))
                    _logger.LogInfo($"'{name}': disabled {changed} light(s), {controllersChanged} light controller(s), and {particleLightsChanged} particle light module(s).");
            }

            foreach (var name in particleNames)
            {
                var prefab = ResolveGear(name);
                if (prefab == null) continue;
                var changed = 0;
                foreach (var renderer in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    if (!IsGearEffect(name, renderer, prefab)) continue;
                    if (name == "DragonTear" && renderer.name is not ("flare" or "smoke_expl" or "pixel flakes")) continue;
                    if (name is "CryptKey" or "BloodGoldKey" && renderer.gameObject == prefab) continue;
                    if (!renderer.enabled || !DisabledParticles.Add(renderer)) continue;
                    renderer.enabled = false;
                    changed++;
                }
                if (VerboseLoggingEnabled && (!armoryRefresh || ArmoryEffects.ContainsKey(name)))
                    _logger.LogInfo($"'{name}': hid {changed} particle renderer(s).");
            }
            foreach (var name in idleSoundNames)
            {
                var prefab = ResolveGear(name);
                if (prefab != null)
                    MuteIdleAudio(name, prefab, VerboseLoggingEnabled && (!armoryRefresh || ArmoryEffects.ContainsKey(name)));
            }
            HiddenForgeGlows.RemoveWhere(glow => glow == null);
            foreach (var transform in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                ApplyWorldEffects(transform.gameObject);
                ApplyWorldForgeGlow(transform);
            }

            GameObject? ResolveGear(string name)
            {
                if (!resolvedGear.TryGetValue(name, out var prefab))
                {
                    prefab = GetGear(name);
                    resolvedGear.Add(name, prefab);
                }
                return prefab;
            }
        }

        private static string PrefabName(string name) => name.EndsWith("(Clone)", StringComparison.Ordinal)
            ? name.Substring(0, name.Length - 7)
            : name;

        [HarmonyPatch(typeof(ZNetView), "Awake")]
        private static class ApplyVisualsToSpawnedWorldObject
        {
            private static bool Prepare() => AccessTools.Method(typeof(ZNetView), "Awake") != null;

            private static void Postfix(ZNetView __instance)
            {
                if (!_prefabsReady || !__instance.gameObject.scene.IsValid()) return;
                ApplyWorldEffects(__instance.gameObject);
                if (_hideForgeGlow?.Value == true || ForgeGlowPrefabHashes.Count > 0)
                    ApplyDroppedForgeGlow(__instance.gameObject);
            }
        }

        private static void ApplyWorldEffects(GameObject root)
        {
            var name = PrefabName(root.name);
            if (name == "MushroomYellow") name = YellowMushroom;
            if (!IsWorldObject(name) || !root.scene.IsValid() || !GearChoices.TryGetValue(name, out var setting)) return;
            var choice = setting.Value;
            var hideLight = HasEffect(choice, EffectChoice.SuppressLight) || (choice == EffectChoice.UseDefaults && _defaultLights.Value);
            var hideParticles = HasParticleControl(name)
                && (HasEffect(choice, EffectChoice.SuppressParticles) || (choice == EffectChoice.UseDefaults && _defaultParticles.Value));
            if (WorldEmissionRenderers.TryGetValue(name, out var rendererName)
                && (HasEffect(choice, EffectChoice.SuppressMaterialGlow) || (choice == EffectChoice.UseDefaults && _defaultEmission.Value)))
                SuppressEmission(root, name, rendererName);
            if (!hideLight && !hideParticles) return;
            DisabledLights.RemoveWhere(light => light == null);
            DisabledLightControllers.RemoveWhere(controller => controller == null);
            DisabledParticles.RemoveWhere(renderer => renderer == null);

            if (hideLight)
            {
                foreach (var light in root.GetComponentsInChildren<Light>(true))
                {
                    if (!IsWorldEffect(light, root, name, "Point Light")) continue;
                    var lod = light.GetComponent<LightLod>();
                    if (lod != null) DisableLightController(lod);
                    var flicker = light.GetComponent<LightFlicker>();
                    if (flicker != null) DisableLightController(flicker);
                    if (light.enabled && DisabledLights.Add(light)) light.enabled = false;
                }
            }
            if (hideParticles)
            {
                foreach (var renderer in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    var matches = name == Thistle
                        ? renderer.name.Equals("flare", StringComparison.OrdinalIgnoreCase) || renderer.name.Equals("bees", StringComparison.OrdinalIgnoreCase)
                        : IsWorldEffect(renderer, root, name, "Particle System");
                    if (matches
                        && renderer.enabled && DisabledParticles.Add(renderer)) renderer.enabled = false;
                }
            }
        }

        private static bool IsWorldEffect(Component effect, GameObject root, string prefab, string plantTarget)
        {
            if (prefab == ArtisanTable)
            {
                if (!effect.name.Equals("Point Light", StringComparison.OrdinalIgnoreCase)
                    && !effect.name.Equals("flare", StringComparison.OrdinalIgnoreCase)
                    && !effect.name.Equals("smoke_expl", StringComparison.OrdinalIgnoreCase)
                    && !effect.name.Equals("pixel flakes", StringComparison.OrdinalIgnoreCase)) return false;
            }
            else if (prefab != GaldrTable) return effect.name.Equals(plantTarget, StringComparison.OrdinalIgnoreCase);
            var effectParent = prefab == ArtisanTable ? "Tear" : "Effects";
            for (var node = effect.transform; node != null && node != root.transform; node = node.parent)
            {
                if (node.name.Equals(effectParent, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static void SuppressEmission(string prefabName, string rendererName)
        {
            var prefab = PrefabManager.Instance.GetPrefab(prefabName);
            if (prefab != null) SuppressEmission(prefab, prefabName, rendererName);
        }

        private static void SuppressEmission(GameObject prefab, string prefabName, string? rendererName, string? materialName = null)
        {
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (rendererName != null && !renderer.name.Equals(rendererName, StringComparison.OrdinalIgnoreCase)) continue;
                if (rendererName == null && (renderer is ParticleSystemRenderer || IsPickupOrUpgradeEffect(renderer, prefab))) continue;
                if (materialName != null && !IsAttachedGearEffect(renderer, prefab)) continue;
                if (OriginalMaterials.ContainsKey(renderer)) continue;
                var originals = renderer.sharedMaterials;
                Material[]? replacements = null;
                for (var i = 0; i < originals.Length; i++)
                {
                    var material = originals[i];
                    if (material == null) continue;
                    if (materialName != null && !material.name.Equals(materialName, StringComparison.OrdinalIgnoreCase)
                        && !material.name.Equals(materialName + " (Instance)", StringComparison.OrdinalIgnoreCase)) continue;
                    var keyword = material.IsKeywordEnabled("_EMISSION");
                    var skullEmission = prefabName == "StaffSkeleton" && material.name.StartsWith("SkeletonItem_mat", StringComparison.Ordinal)
                        && material.HasProperty("_EmissionColor");
                    var axeEmission = prefabName == "BattleaxeSkullSplittur"
                        && material.name.StartsWith("battleaxe_mistlands_mat", StringComparison.Ordinal)
                        && material.HasProperty("_EmissionColor");
                    var customCreature = rendererName == null && material.shader != null && material.shader.name == "Custom/Creature"
                        && material.HasProperty("_EmissionColor") && material.GetColor("_EmissionColor").maxColorComponent > 0f;
                    if (!keyword && !skullEmission && !axeEmission && !customCreature
                        && !(materialName != null && material.HasProperty("_EmissionColor"))) continue;
                    if (!MutedMaterials.TryGetValue(material, out var muted))
                    {
                        muted = new Material(material);
                        muted.DisableKeyword("_EMISSION");
                        if (muted.HasProperty("_EmissionColor")) muted.SetColor("_EmissionColor", Color.black);
                        MutedMaterials.Add(material, muted);
                    }
                    (replacements ??= (Material[])originals.Clone())[i] = muted;
                }
                if (replacements == null) continue;
                OriginalMaterials.Add(renderer, originals);
                renderer.sharedMaterials = replacements;
            }
        }

        private static bool IsPickupOrUpgradeEffect(Component component, GameObject prefab)
        {
            for (var node = component.transform; node != null && node != prefab.transform; node = node.parent)
            {
                if (IsPickupOrUpgradeNode(node)) return true;
            }
            return false;
        }

        private static bool IsPickupOrUpgradeNode(Transform node)
            => node.name.Equals("fx_ItemSparkles", StringComparison.OrdinalIgnoreCase) || IsForgeGlow(node);

        private static bool IsGearEffect(string name, Component effect, GameObject root)
            => ArmoryEffects.ContainsKey(name) ? IsAttachedGearEffect(effect, root) : !IsPickupOrUpgradeEffect(effect, root);

        private static bool IsAttachedGearEffect(Component effect, GameObject root)
        {
            for (var node = effect.transform; node != null && node != root.transform; node = node.parent)
            {
                if (IsPickupOrUpgradeNode(node)) return false;
                if (node.parent == root.transform)
                    return node.name is "attach" or "attach_back" or "attach_skin";
            }
            return false;
        }

        private static void Restore()
        {
            RestoreIdleAudio();
            foreach (var pair in OriginalMaterials)
            {
                if (pair.Key != null) pair.Key.sharedMaterials = pair.Value;
            }
            OriginalMaterials.Clear();
            foreach (var light in DisabledLights)
            {
                if (light != null) light.enabled = true;
            }
            foreach (var renderer in DisabledParticles)
            {
                if (renderer != null) renderer.enabled = true;
            }
            foreach (var particles in DisabledParticleLights)
            {
                if (particles == null) continue;
                var lights = particles.lights;
                lights.enabled = true;
            }
            foreach (var controller in DisabledLightControllers)
            {
                if (controller != null) controller.enabled = true;
            }
            DisabledLights.Clear();
            DisabledLightControllers.Clear();
            DisabledParticleLights.Clear();
            DisabledParticles.Clear();
        }

        internal static void Shutdown()
        {
            _prefabsReady = false;
            RestoreForgeGlow();
            SelectedForgeGear.Clear();
            Restore();
            foreach (var material in MutedMaterials.Values) UnityEngine.Object.Destroy(material);
            MutedMaterials.Clear();
        }

        private static bool DisableLightController(Behaviour controller)
        {
            if (!controller.enabled || !DisabledLightControllers.Add(controller)) return false;
            controller.enabled = false;
            return true;
        }

        private static HashSet<string> ReadNames(string value)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in value.Split(','))
            {
                var name = entry.Trim();
                if (name.Length > 0) names.Add(name);
            }
            return names;
        }

        private static GameObject? GetGear(string name)
        {
            var preferItemDatabase = ArmoryEffects.ContainsKey(name);
            if (preferItemDatabase)
            {
                var item = ObjectDB.instance?.GetItemPrefab(name);
                if (item != null && item.GetComponent<ItemDrop>() != null) return item;
            }
            var prefab = PrefabManager.Instance.GetPrefab(name);
            if (prefab != null && prefab.GetComponent<ItemDrop>() != null) return prefab;
            if (!preferItemDatabase)
            {
                prefab = ObjectDB.instance?.GetItemPrefab(name);
                if (prefab != null && prefab.GetComponent<ItemDrop>() != null) return prefab;
            }
            _logger.LogWarning($"'{name}' did not resolve to an item prefab.");
            return null;
        }
    }
}
