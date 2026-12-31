# Deep Ore

A StellarDrive mod that turns rocks into ore and puts a real production chain between the rock and the metal.

Rocks stop giving finished iron, copper, aluminium and glass. They give **ore**, and ore is worth nothing until you build the machines that crush it, wash it and smelt it back into metal.

## What it does

| Step | Machine | Takes | Makes |
|---|---|---|---|
| 1 | **Crusher** | 1 ore | 2 crushed ore |
| 2 | **Concentrator** | 2 crushed ore | 1 concentrate + 1 slag |
| 2b | **Concentrator** | 2 crushed ore + 1 ice | 2 concentrate + 1 slag |
| 3 | **Furnace** | 1 concentrate + 1 wood | 1 metal + 1 slag |
| 3b | **Furnace** | 1 concentrate + 1 shard | 2 metal + 1 slag |
| 4 | **Furnace** | 2 slag + 1 wood | 1 glass |

Ores: Iron Ore, Copper Ore, Bauxite, Quartz. Each has its own crushed ore and concentrate, and each goes back to the metal the game already knows.

Every mined material in the game is used: iron, copper, aluminium and glass become ore; shard becomes flux; ice doubles the concentrate; wood fuels the furnace.

## Rocks hold different amounts

Each rock holds one, two, four or six ore, decided from the rock's own id, so it is the same for every player and every session. Half the rocks are poor, a third normal, one in eight rich, one in thirty-three a seam.

The **Prospector** lists the rocks within 80 m, what each holds and how far away it is, and marks the rich ones.

## Machines

A machine needs no pipes: put a chest or a silo right next to it, drop ore in the chest, and the machine pulls what it needs and hands the result back. Open the machine to see what it is doing and what it can make.

## Research

| Research | Needs | Unlocks |
|---|---|---|
| Crushing | nothing | Crusher |
| Smelting | Crushing | Furnace |
| Concentration | Smelting | Concentrator |
| Geology | nothing | Prospector |

The first two cost only wood, glass and shard, so the chain can start before you have any metal.

## Installing

1. MelonLoader 0.7 or newer in the game folder.
2. [SDModKit](https://github.com/Krunk-theduck/SDModKit) 1.3.3 or newer in `Mods`.
3. `DeepOre.dll` in `Mods`.

Every player in a multiplayer game needs the same version, and the host needs the mod.

## Settings

The mod page in the SDModKit menu shows what it did to the rocks, what it left alone, and the full recipe list.

- `World / OreDrops` turns the ore drops off and leaves the game exactly as it was.
- `Diagnostics / VerboseLog` writes every change to the log.

## Building

```
dotnet build -c Release -p:GamePath="C:\Program Files (x86)\Steam\steamapps\common\StellarDrive Demo"
```

The build needs the game's managed assemblies, MelonLoader and SDModKit, all found through `GamePath`.
Point `MelonLoaderDir` and `SDModKitDll` at other places if yours are not inside the game folder.

Tests run without the game:

```
dotnet run -c Release --project tests
```

## Status

0.1.0, first release. The chain, the research and the rock rewriting are in place and the rules are covered by tests that run outside the game. Not yet seen in the game, so treat it as a test build and send the log if something goes wrong.
