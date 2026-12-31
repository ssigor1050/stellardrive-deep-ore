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

The parts move while they work: the crusher's roller turns, the concentrator's stirrer turns, the furnace's firebox glows and flickers, and the prospector's lamp pulses. Nothing to switch on, it follows the machine.

## The extractor

Mining by hand is still the honest way, but a ship parked on a field can leave the digging to a machine. The **Extractor** stands on a hull, reaches 8 m, and bites ore out of the rocks around it into the chest beside it.

| Mark | Speed | Bites |
|---|---|---|
| MK I | 1 ore every 4 s | iron, copper |
| MK II | 1 ore every 2.5 s | iron, copper, bauxite |
| MK III | 2 ore every 1.5 s | iron, copper, bauxite, quartz |

A rock holds less after every bite, so switching the machine off and finishing by hand still gives you what is left. The rock is taken out of the world once the last ore leaves it. The extractor does not care what the ore is worth, it never takes metal, and it never touches a rock that is already empty.

## Research

| Research | Needs | Unlocks |
|---|---|---|
| Crushing | nothing | Crusher |
| Smelting | Crushing | Furnace |
| Concentration | Smelting | Concentrator |
| Geology | nothing | Prospector |
| Extraction | Concentration | Extractor MK I, MK II, MK III |

The first two cost only wood, glass and shard, so the chain can start before you have any metal.

## Installing

1. MelonLoader 0.7 or newer in the game folder.
2. [SDModKit](https://github.com/Krunk-theduck/SDModKit) 1.3.3 or newer in `Mods`.
3. `DeepOre.dll` in `Mods`.

Every player in a multiplayer game needs the same version, and the host needs the mod.

## Reporting a problem

`powershell -ExecutionPolicy Bypass -File tools\test-cycle.ps1` does one whole cycle: removes duplicate DLLs, installs the mod, starts the game and prints every Deep Ore line, including the Test bench answer, while you load a world.

`powershell -ExecutionPolicy Bypass -File tools/log.ps1` writes one file to your desktop with the MelonLoader log, the mods in the folder and the Deep Ore version that was actually loaded. Pass `-Game "D:\...\StellarDrive Demo"` if the game lives elsewhere.

## Test bench

The mod page has a **Test bench** section, for a world you only want to test in:

- **Chests → Build and fill** builds a wall of storage chests in front of you on the nearest ship and fills them with a stack of every item the game has.
- **Research → Unlock all** marks this mod's research as done, so every machine can be built at once.
- **Pockets → Give everything** puts every item in your inventory instead, for a place with no ship to build on.

On a hosted game only the host can use it, and the answer is written under the buttons, so nothing happens silently.

`Testing / ChestsOnLoad` does the chests by itself a few seconds after a world loads, once per ship: a ship that already carries six or more chests is left alone. `Testing / ItemsPerKind` decides how many of each item go into a chest.

## Settings

The mod page in the SDModKit menu shows what it did to the rocks, what it left alone, and the full recipe list. An extractor's own page shows its mark, its reach, its speed, and which ore it cannot bite yet.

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
