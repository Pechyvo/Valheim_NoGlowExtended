# Build No Glow Expanded

Use a .NET 8 SDK or newer, a local Valheim installation, and a Valheim profile with BepInEx and Jötunn. From the repository root, run:

```powershell
dotnet build .\NoGlowExpanded.csproj -c Release `
  "-p:ValheimPath=C:\path\to\Valheim" `
  "-p:BepInExCore=C:\path\to\BepInEx\core" `
  "-p:JotunnDll=C:\path\to\Jotunn.dll"
```

The output is `bin/Release/netstandard2.1/NoGlowExpanded.dll`. For Thunderstore, place it under `plugins/` in the ZIP. Put the root README, changelog, and license and the files from `release/` at the root of the ZIP. Valheim, BepInEx, and Jötunn assemblies are local build references.

The standard build includes the optional ValheimArmory integration in the same DLL. ValheimArmory is detected at runtime and is unnecessary for building the project.

The same DLL includes the effect audit. In ConfigurationManager, enable **Advanced**, open **No Glow Expanded - Global Settings → Debug**, and set **Logging level** to **Verbose**. Use **Write effect audit** (F10 by default) while in a world. Reports are saved in the profile’s `BepInEx` folder.

The audit defaults to live held items. Set **Effect audit scope** to **FullCatalog** to include registered prefabs.
