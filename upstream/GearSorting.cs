using System;

namespace Pechyvo.NoGlowExpanded
{
    internal static class GearSorting
    {
        internal static string ConfigSection(string category)
        {
            var separator = category.IndexOf(" - ", StringComparison.Ordinal);
            return separator < 0 ? category : category.Substring(0, separator);
        }

        // ConfigurationManager can order categories by the sequence in which settings are bound.
        internal static int BiomeOrder(string category) => ConfigSection(category) switch
        {
            "Meadows" => 0,
            "Black Forest" => 1,
            "Swamp" => 2,
            "Mountains" => 3,
            "Plains" => 4,
            "Mistlands" => 5,
            "Ashlands" => 6,
            "Deep North" => 7,
            _ => 8
        };

        internal static int WeaponOrder(string family)
        {
            if (family.StartsWith("Pickable_Mushroom_", StringComparison.Ordinal)) return 150;
            if (family.StartsWith("Mead", StringComparison.Ordinal) || family == "CryptKey") return 140;
            if (family.StartsWith("Staff", StringComparison.Ordinal)) return 130;
            if (family.StartsWith("Atgeir", StringComparison.Ordinal)) return 120;
            if (family.StartsWith("Axe", StringComparison.Ordinal)) return 110;
            if (family.StartsWith("Bow", StringComparison.Ordinal)) return 100;
            if (family.StartsWith("Crossbow", StringComparison.Ordinal)) return 90;
            if (family.StartsWith("Knife", StringComparison.Ordinal)) return 80;
            if (family.StartsWith("Battleaxe", StringComparison.Ordinal)) return 70;
            if (family.StartsWith("THSword", StringComparison.Ordinal)) return 60;
            if (family.StartsWith("Fist", StringComparison.Ordinal)) return 50;
            if (family.StartsWith("Mace", StringComparison.Ordinal)) return 40;
            if (family.StartsWith("Sledge", StringComparison.Ordinal)) return 30;
            if (family.StartsWith("Spear", StringComparison.Ordinal)) return 20;
            if (family.StartsWith("Shield", StringComparison.Ordinal)) return 5;
            return 10;
        }
    }
}
