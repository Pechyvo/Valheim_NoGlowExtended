# No Glow Expanded

> I started this as a fun little project for a friend playing Valheim on a potato PC.

Disable the light, particles, or material glow on selected Valheim items. Settings are applied on your client and can be changed in-game with ConfigurationManager.

Built for **Valheim 1.0.30**.

## Supported effects

- **World light** — light an item casts on the floor, walls, or your character.
- **Particles** — effects attached to an item, such as sparks, flames, or fog.
- **Material glow** — parts of the model that glow on their own, such as runes, crystals, or a blade.

Each item shows the controls it supports. The mod is aimed at persistent visuals and preserves ordinary pickup sparkles.

## Coverage

| Category | Examples |
| --- | --- |
| **Deep North** | Thunderblood and Frostfire weapon variants, Northern Vengeance, Spirit Caller, Intricate Key |
| **Ashlands** | Blood, Lightning, and Nature weapon variants, Dyrnwyn, Dundr, Trollstav, Staff of the Wild |
| **Mistlands** | Mistwalker, Himminafl, Jotun Bane, Spinesnap, Skull Splittur, staffs, Feather Cape |
| **Earlier biomes** | Frostner, Draugr Fang, Crystal Battleaxe, Porcupine, Dragon Egg, Dragon Tear, Surtling Core, Ancient Seed |
| **Plants and crafting stations** | Thistle, Yellow Mushroom, Jotun Puffs, Magecap, Artisan Table, Galdr Table |

The complete list is in the config, grouped by biome and item type.

## Installation

- **Required:** [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) and [Jötunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/).
- **Recommended:** [ConfigurationManager by shudnal](https://thunderstore.io/c/valheim/p/shudnal/ConfigurationManager/) for in-game settings.

Install with your mod manager and launch Valheim modded. If you already use [A2 No Glow](https://thunderstore.io/c/valheim/p/A2/No_Glow/), disable it before enabling this fork.

## Configuration

Press **F1** in ConfigurationManager. Set your preferences in **No Glow Expanded - Global Settings → Defaults**. Open **No Glow Expanded - Vanilla Gear** to adjust individual vanilla items.

- **Use defaults** applies your shared settings to the effects that item supports.
- **Keep original effects** restores the item’s original visuals.
- **Customize effects** lets you choose effects individually. For example, enable **Suppress world light** and leave **Hide particles** off to keep a weapon’s sparks.

**Hide refinement glow** is off by default. It controls the glow added by the Forge of Potential separately from the item’s own effects.

To hide refinement glow on specific items, leave the global toggle off and enter their prefab IDs in **Global Settings → Custom Prefabs → Hide refinement glow**. Re-equip held gear to apply a newly added ID.

Re-equip gear or pick up and re-drop an item after changing its settings. Supported world objects can update in place. Without ConfigurationManager, close the game and edit `BepInEx/config/Pechyvo.NoGlowExpanded.cfg` for global settings or `BepInEx/config/Pechyvo.NoGlowExpanded.VanillaGear.cfg` for vanilla gear.

Open **Global Settings → Custom Prefabs** to enter comma-separated prefab IDs for each effect. Dedicated item settings generally take precedence.

## ValheimArmory

No Glow Expanded includes optional support for [ValheimArmory by MidnightMods](https://thunderstore.io/c/valheim/p/MidnightMods/ValheimArmory/). With Armory installed, load into a world and open **F1 → No Glow Expanded - Valheim Armory**. Settings are grouped by biome and weapon type and use the global **Defaults**. Per-item overrides are saved in `BepInEx/config/Pechyvo.NoGlowExpanded.ValheimArmory.cfg`.

Only gear with a detected supported effect gets a row. To see why a prefab was skipped, enable **Advanced** and set **Debug → Logging level** to **Verbose** before loading into a world.

Newly discovered gear appears under **Uncategorized**. If you already listed it in **Custom Prefabs**, **Use defaults** keeps those effect choices. Selecting **Customize effects** or **Keep original effects** overrides the lists for that item.

ValheimArmory gear with a detected looping sound uses **Mute idle sound** by default. Change it in **Global Settings → Defaults** or override it per item under **Customize effects**. The **Custom Prefabs** list can also mute attached loops by prefab ID. Re-equip the item after changing the setting.

## Bug reports and suggestions

Found an effect that still shows, or want support for another item? [Open a GitHub issue](https://github.com/Pechyvo/Valheim_NoGlowExtended/issues).

For bug reports, include the in-game item name, your Valheim and No Glow Expanded versions, and whether the effect appears when the item is equipped or dropped. A screenshot or relevant BepInEx log excerpt helps if you have one.

## Source and credits

- [No Glow Expanded source on GitHub](https://github.com/Pechyvo/Valheim_NoGlowExtended)
- The project started from A2 No Glow v1.2.3 and has since grown into No Glow Expanded. Thanks to A2 Valheim Mods for the original mod and icon design. The original MIT license is included. [A2 No Glow](https://thunderstore.io/c/valheim/p/A2/No_Glow/) · [MIT license](https://github.com/Pechyvo/Valheim_NoGlowExtended/blob/main/LICENSE.md)
