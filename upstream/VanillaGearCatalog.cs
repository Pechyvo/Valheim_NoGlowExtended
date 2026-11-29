using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace Pechyvo.NoGlowExpanded
{
    internal static partial class NoGlowExpanded
    {
        private const string DyrnwynPrefab = "SwordDyrnwyn";
        private const string LegacyDyrnwynPrefab = "SwordIronFire";

        private static readonly Dictionary<string, string> EmissionRenderers = new(StringComparer.Ordinal)
        {
            [DyrnwynPrefab] = "default",
            ["StaffFireball"] = "default (1)",
            ["StaffIceShards"] = "default (1)",
            ["StaffShield"] = "default",
            ["StaffSkeleton"] = "fi_vil_combs_props_bone_skull",
            ["BattleaxeCrystal"] = "default",
            ["MeadFrostResist"] = "default",
            ["MeadEitrMinor"] = "potion",
            ["MeadStaminaLingering"] = "potion",
            ["AncientSeed"] = "model",
            ["DragonEgg"] = "model",
            ["BattleaxeSkullSplittur"] = "battleaxe"
        };
        private const string GaldrTable = "piece_magetable";
        private const string JotunPuffs = "Pickable_Mushroom_JotunPuffs";
        private const string Magecap = "Pickable_Mushroom_Magecap";
        private const string Thistle = "Pickable_Thistle";
        private const string YellowMushroom = "Pickable_Mushroom_yellow";
        private const string ArtisanTable = "piece_artisanstation";
        private static readonly Dictionary<string, string> WorldEmissionRenderers = new(StringComparer.Ordinal)
        {
            [YellowMushroom] = "visual"
        };
        private static bool IsWorldObject(string prefab) => prefab is GaldrTable or JotunPuffs or Magecap
            or Thistle or YellowMushroom or ArtisanTable;
        private static readonly HashSet<string> LightlessGear = new(StringComparer.Ordinal)
        {
            "StaffShield", "BombBile", "BombLava", "BombDynamite", "BombBlob_Frost", "MaceSilver", "CapeFeather", "BloodGoldKey"
        };
        private static readonly (string Prefab, string Key, string Token, string Name, string Category)[] VanillaGear =
        {
            ("MeadStaminaMinor", "MeadStaminaMinor", "$item_mead_stamina_minor", "Minor Stamina Mead", "Meadows - Consumables"),
            (YellowMushroom, YellowMushroom, "$item_mushroomyellow", "Yellow Mushroom", "Black Forest - Consumables"),
            ("MeadPoisonResist", "MeadPoisonResist", "$item_mead_poisonres", "Poison Resistance Mead", "Black Forest - Consumables"),
            (Thistle, Thistle, "$item_thistle", "Thistle", "Black Forest - Ingredients"),
            ("AncientSeed", "AncientSeed", "$item_ancientseed", "Ancient Seed", "Black Forest - Items"),
            ("SurtlingCore", "SurtlingCore", "$item_surtlingcore", "Surtling Core", "Black Forest - Items"),
            ("CryptKey", "CryptKey", "$item_cryptkey", "Swamp Key", "Swamp - Items"),
            ("MeadFrostResist", "MeadFrostResist", "$item_mead_frostres", "Frost Resistance Mead", "Swamp - Consumables"),
            ("DragonEgg", "DragonEgg", "$item_dragonegg", "Dragon Egg", "Mountains - Items"),
            ("DragonTear", "DragonTear", "$item_dragontear", "Dragon Tear", "Mountains - Items"),
            ("BattleaxeCrystal", "BattleaxeCrystal", "$item_battleaxe_crystal", "Crystal Battleaxe", "Mountains - Weapons"),
            ("BowDraugrFang", "BowDraugrFang", "$item_bow_draugrfang", "Draugr Fang", "Mountains - Weapons"),
            ("MaceSilver", "MaceSilver", "$item_mace_silver", "Frostner", "Mountains - Weapons"),
            ("BombBlob_Frost", "BombBlob_Frost", "$item_bombblob_frost", "Blob Bomb: Frost", "Mountains - Weapons"),
            (ArtisanTable, ArtisanTable, "$piece_artisanstation", "Artisan Table", "Plains - Structures"),
            ("MeadStaminaMedium", "MeadStaminaMedium", "$item_mead_stamina_medium", "Medium Stamina Mead", "Plains - Consumables"),
            ("MaceNeedle", "MaceNeedle", "$item_mace_needle", "Porcupine", "Plains - Weapons"),
            (GaldrTable, GaldrTable, "$piece_magetable", "Galdr Table", "Mistlands - Structures"),
            (JotunPuffs, JotunPuffs, "$item_mushroom_jotunpuffs", "Jotun Puffs", "Mistlands - Consumables"),
            (Magecap, Magecap, "$item_mushroom_magecap", "Magecap", "Mistlands - Consumables"),
            ("AtgeirHimminAfl", "AtgeirHimminAfl", "$item_atgeir_himminafl", "Himminafl", "Mistlands - Weapons"),
            ("BattleaxeSkullSplittur", "BattleaxeSkullSplittur", "$item_battleaxe_skullsplittur", "Skull Splittur", "Mistlands - Weapons"),
            ("AxeJotunBane", "AxeJotunBane", "$item_axe_jotunbane", "Jotun Bane", "Mistlands - Weapons"),
            ("BowSpineSnap", "BowSpineSnap", "$item_bow_snipesnap", "Spinesnap", "Mistlands - Weapons"),
            ("SwordMistwalker", "SwordMistwalker", "$item_sword_mistwalker", "Mistwalker", "Mistlands - Weapons"),
            ("BombBile", "BombBile", "$item_bilebomb", "Bile Bomb", "Mistlands - Weapons"),
            ("StaffSkeleton", "StaffSkeleton", "$item_staffskeleton", "Dead Raiser", "Mistlands - Staves"),
            ("StaffFireball", "StaffFireball", "$item_stafffireball", "Staff of Embers", "Mistlands - Staves"),
            ("StaffIceShards", "StaffIceShards", "$item_stafficeshards", "Staff of Frost", "Mistlands - Staves"),
            ("StaffShield", "StaffShield", "$item_staffshield", "Staff of Protection", "Mistlands - Staves"),
            ("CapeFeather", "CapeFeather", "$item_cape_feather", "Feather Cape", "Mistlands - Armor"),
            ("MeadEitrMinor", "MeadEitrMinor", "$item_mead_eitr_minor", "Minor Eitr Mead", "Mistlands - Consumables"),
            ("MeadStaminaLingering", "MeadStaminaLingering", "$item_mead_stamina_lingering", "Lingering Stamina Mead", "Mistlands - Consumables"),
            ("MeadEitrLingering", "MeadEitrLingering", "$item_mead_eitr_lingering", "Lingering Eitr Mead", "Ashlands - Consumables"),
            (DyrnwynPrefab, DyrnwynPrefab, "$item_sword_dyrnwyn", "Dyrnwyn", "Ashlands - Weapons"),
            ("BombDynamite", "BombDynamite", "$item_bomb_dynamite", "Ember Charge", "Ashlands - Weapons"),
            ("BombLava", "BombLava", "$item_lavabomb", "Basalt Bomb", "Ashlands - Weapons"),
            ("StaffLightning", "StaffLightning", "$item_staff_lightning", "Dundr", "Ashlands - Staves"),
            ("StaffRedTroll", "StaffRedTroll", "$item_staffredtroll", "Trollstav", "Ashlands - Staves"),
            ("StaffGreenRoots", "StaffGreenRoots", "$item_staffgreenroots", "Staff of the Wild", "Ashlands - Staves"),
            ("AxeBerzerkrBlood", "AxeBerzerkrBlood", "$item_axe_berzerkr_blood", "Bleeding Berserkir Axes", "Ashlands - Blood"),
            ("AxeBerzerkrLightning", "AxeBerzerkrLightning", "$item_axe_berzerkr_lightning", "Thundering Berserkir Axes", "Ashlands - Lightning"),
            ("AxeBerzerkrNature", "AxeBerzerkrNature", "$item_axe_berzerkr_nature", "Primal Berserkir Axes", "Ashlands - Nature"),
            ("BowAshlandsBlood", "BowAshlandsBlood", "$item_bow_ashlandsblood", "Blood Fang", "Ashlands - Blood"),
            ("BowAshlandsStorm", "BowAshlandsStorm", "$item_bow_ashlandsstorm", "Storm Fang", "Ashlands - Lightning"),
            ("BowAshlandsRoot", "BowAshlandsRoot", "$item_bow_ashlandsroot", "Root Fang", "Ashlands - Nature"),
            ("CrossbowRipperBlood", "CrossbowRipperBlood", "$item_crossbow_ripper_blood", "Wound Ripper", "Ashlands - Blood"),
            ("CrossbowRipperLightning", "CrossbowRipperLightning", "$item_crossbow_ripper_lightning", "Storm Ripper", "Ashlands - Lightning"),
            ("CrossbowRipperNature", "CrossbowRipperNature", "$item_crossbow_ripper_nature", "Root Ripper", "Ashlands - Nature"),
            ("MaceEldnerBlood", "MaceEldnerBlood", "$item_mace_eldner_blood", "Bloodgeon", "Ashlands - Blood"),
            ("MaceEldnerLightning", "MaceEldnerLightning", "$item_mace_eldner_lightning", "Storm Star", "Ashlands - Lightning"),
            ("MaceEldnerNature", "MaceEldnerNature", "$item_mace_eldner_nature", "Klossen", "Ashlands - Nature"),
            ("SpearSplitner_Blood", "SpearSplitner_Blood", "$item_spear_splitner_blood", "Splitnir the Bleeding", "Ashlands - Blood"),
            ("SpearSplitner_Lightning", "SpearSplitner_Lightning", "$item_spear_splitner_lightning", "Splitnir the Storming", "Ashlands - Lightning"),
            ("SpearSplitner_Nature", "SpearSplitner_Nature", "$item_spear_splitner_nature", "Splitnir the Primal", "Ashlands - Nature"),
            ("SwordNiedhoggBlood", "SwordNiedhoggBlood", "$item_sword_niedhogg_blood", "Nidhögg the Bleeding", "Ashlands - Blood"),
            ("SwordNiedhoggLightning", "SwordNiedhoggLightning", "$item_sword_niedhogg_lightning", "Nidhögg the Thundering", "Ashlands - Lightning"),
            ("SwordNiedhoggNature", "SwordNiedhoggNature", "$item_sword_niedhogg_nature", "Nidhögg the Primal", "Ashlands - Nature"),
            ("THSwordSlayerBlood", "THSwordSlayerBlood", "$item_sword_slayer_blood", "Brutal Slayer", "Ashlands - Blood"),
            ("THSwordSlayerLightning", "THSwordSlayerLightning", "$item_sword_slayer_lightning", "Scourging Slayer", "Ashlands - Lightning"),
            ("THSwordSlayerNature", "THSwordSlayerNature", "$item_sword_slayer_nature", "Primal Slayer", "Ashlands - Nature"),
            ("BloodGoldKey", "BloodGoldKey", "$item_bloodgoldkey", "Intricate Key", "Deep North - Items"),
            ("StaffFrostOrbs", "Frost Orbs Staff", "$item_staff_frostorbs", "Northern Vengeance", "Deep North - Staves"),
            ("StaffSpiritCaller", "Spirit Caller", "$item_staff_spiritcaller", "Spirit Caller", "Deep North - Staves"),
            ("SwordGold_BloodLightning", "BloodLightning Sword", "$item_sword_gold_bloodlightning", "Thunderblood Sword", "Deep North - Thunderblood"),
            ("SwordGold_FrostFire", "FrostFire Sword", "$item_sword_gold_frostfire", "Frostfire Sword", "Deep North - Frostfire"),
        };

        private static readonly (string Family, string Name, string Token, bool FrostfireGoldSuffix, bool ThunderbloodGoldSuffix)[] DeepNorthVariants =
        {
            ("Atgeir", "Atgeir", "atgeir", false, false),
            ("Axe", "Axe", "axe", false, false),
            ("Battleaxe", "Greataxe", "axe2h", false, false),
            ("Bow", "Bow", "bow", false, false),
            ("Crossbow", "Crossbow", "crossbow", true, true),
            ("Fist", "Knucklechains", "fistweapon", true, false),
            ("Knife", "Dagger", "knife", false, false),
            ("Mace", "Mace", "mace", false, false),
            ("Sledge", "Sledge", "mace2h", false, false),
            ("Spear", "Spear", "spear", false, false),
            ("THSword", "Greatsword", "sword2h", false, false),
        };

        internal static void BindVanillaGear(ConfigFile config, ConfigFile oldConfig, ManualLogSource logger)
        {
            var items = GetVanillaGear().OrderBy(entry => GearSorting.BiomeOrder(entry.Category)).ToArray();
            var movedSettings = items
                .Select(item => new ConfigDefinition(GearSorting.ConfigSection(item.Category), item.Key));
            ConfigMigration.MoveGearSettings(oldConfig, config, movedSettings, logger);
            ConfigMigration.RemoveCheatSword(config);
            foreach (var item in items)
                BindGear(config, item.Prefab, item.Key, item.Token, item.Name, item.Category);
            _vanillaGearBound = true;
            if (_prefabsReady) Apply();
        }

        private static IEnumerable<(string Prefab, string Key, string Token, string Name, string Category)> GetVanillaGear()
        {
            foreach (var item in VanillaGear) yield return item;
            foreach (var variant in DeepNorthVariants)
            {
                var thunderblood = variant.Family + "Gold_BloodLightning";
                var frostfire = variant.Family + "Gold_FrostFire";
                var thunderbloodToken = variant.ThunderbloodGoldSuffix ? "bloodlightning_gold" : "gold_bloodlightning";
                var frostfireToken = variant.FrostfireGoldSuffix ? "frostfire_gold" : "gold_frostfire";
                yield return (thunderblood, thunderblood, $"$item_{variant.Token}_{thunderbloodToken}", $"Thunderblood {variant.Name}", "Deep North - Thunderblood");
                yield return (frostfire, frostfire, $"$item_{variant.Token}_{frostfireToken}", $"Frostfire {variant.Name}", "Deep North - Frostfire");
            }
        }
    }
}
