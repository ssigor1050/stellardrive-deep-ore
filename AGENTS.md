# Notes for future work on this repository

## What this is

A StellarDrive mod (MelonLoader + Harmony + SDModKit). It adds ore, crushing, washing, smelting and a prospector.

## Build

```
dotnet build -c Release -p:GamePath="<game folder>"
dotnet run -c Release --project tests
```

`GamePath` must contain `StellarDrive_Data/Managed` (game assemblies), `MelonLoader/net35` (MelonLoader and Harmony) and `Mods/SDModKit.dll`.

A fresh workspace has none of that. In order:

1. `apt-get install -y libicu-dev`, then `curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0 --install-dir $HOME/.dotnet --no-path`; run `dotnet` with `DOTNET_ROOT=$HOME/.dotnet DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`.
2. MelonLoader: `MelonLoader.x64.zip` from the v0.7.5 release; use its `net35` folder.
3. SDModKit: `SDModKit.zip` from the v1.3.3 release; it holds `Mods/SDModKit.dll`.
4. Game assemblies: they cannot be downloaded here. SteamCMD refuses the demo depot without a licence, and the assemblies are not redistributable. They live in the private repo `ssigor1050/stellardrive-refs` as a release asset `Managed.zip`, uploaded from the player's own install; fetch it with the push token and unpack it to `<GamePath>/StellarDrive_Data/Managed`.

Without the game assemblies, `tests` still runs but the mod cannot compile. A syntax-only check is possible: parse every file in `src/` with Roslyn `CSharpSyntaxTree.ParseText` and fail on error diagnostics.

## Layout

- `src/` — the mod. `Plugin.cs` registers behaviours and loads the pack, `Machine.cs` is the machine base, `Recipes.cs` is the whole chain, `RockDrops.cs` rewrites rock drops, `Slots.cs` reaches item slots.
- `src/Rocks.cs` — the only place that touches rocks: type lookup, listing, amounts, and taking a rock out of the world. `RockDrops` and `Extractor` both go through it.
- `src/Extractor.cs` + `src/Extraction.cs` — the digging machine and its pure tier rules. `ModelList.cs` lists the parts that carry a moving piece.
- `content/pack.json` — items, parts and research. Embedded as `DeepOre.pack.json`.
- `Mods/mod.json` — what the mod manager reads.
- `tests/` — pure logic tests, no game needed.

## Numbers used by this mod

- Items: 27200–27230. Parts: 27250–27256. Research: 27260–27267.
- `material automation` owns 27100–27134, so stay out of that block.

## Moving parts

A mesh child of a part model is named after its `.obj` file, so the animation is chosen by name: `do_spin_x_`, `do_spin_y_`, `do_spin_z_` turn (the axis is in the name), `do_fire_` adds a flickering light, `do_lamp_` a pulsing one. `Models.Dress()` adds the component to the template; the game calls `SetContext` on each placed copy, and the piece reads the part's storage state to know when it is busy. Renaming a mesh means renaming it in `tools/meshgen.py`, `tools/pack.py`, `tools/preview.py` and `src/ModelList.cs` stays as is unless the part itself changes.

## Test bench

`src/TestBench.cs` is the testing aid behind the mod page buttons: it hands out every item, fills chests, and unlocks this mod's research. Two game paths it uses are not in the interfaces mods build against, so they go through reflection and must stay guarded: `TrackedShipServer.AddStatefulPart` (placing a part) and `ResearchNetworkedState.ServerMarkResearchAsDone` (unlocking a research node). Items are enumerated through `ItemCatalog.All` for the same reason. Item ids come back as `ushort`, not `uint`, so read them with `Convert.ToUInt32` and never with a `(uint)` cast. Nothing here may run when the mod is not the host.

## Rules

- Anything that reaches into `Planets.*` or `Items.*` goes through reflection with a guard, and must leave the game untouched when it fails.
- Host only for world changes (`GameRefs.IsServer`).
- Every recipe change needs a test in `tests/Tests.cs`.
- The mod must never throw out of `OnInitializeMelon`, `OnUpdate` or a UI page.
