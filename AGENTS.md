# Notes for future work on this repository

## What this is

A StellarDrive mod (MelonLoader + Harmony + SDModKit). It adds ore, crushing, washing, smelting and a prospector.

## Build

```
dotnet build -c Release -p:GamePath="<game folder>"
dotnet run -c Release --project tests
```

`GamePath` must contain `StellarDrive_Data/Managed` (game assemblies), `MelonLoader/net35` (MelonLoader and Harmony) and `Mods/SDModKit.dll`.

## Layout

- `src/` — the mod. `Plugin.cs` registers behaviours and loads the pack, `Machine.cs` is the machine base, `Recipes.cs` is the whole chain, `RockDrops.cs` rewrites rock drops, `Slots.cs` reaches item slots.
- `content/pack.json` — items, parts and research. Embedded as `DeepOre.pack.json`.
- `Mods/mod.json` — what the mod manager reads.
- `tests/` — pure logic tests, no game needed.

## Numbers used by this mod

- Items: 27200–27230. Parts: 27250–27253. Research: 27260–27266.
- `material automation` owns 27100–27134, so stay out of that block.

## Rules

- Anything that reaches into `Planets.*` or `Items.*` goes through reflection with a guard, and must leave the game untouched when it fails.
- Host only for world changes (`GameRefs.IsServer`).
- Every recipe change needs a test in `tests/Tests.cs`.
- The mod must never throw out of `OnInitializeMelon`, `OnUpdate` or a UI page.
