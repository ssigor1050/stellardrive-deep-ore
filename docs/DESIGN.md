# Deep Ore: the design

## Why

`material automation` covers the top of the industrial chain: steel, plates, wire, components, fluids, engines. It has nothing below that. A rock still gives finished iron, so there is no mining, no geology and no reason to fly anywhere: the Laser Turret finds rocks by itself.

Deep Ore fills the bottom: ore, ore grades, crushing, washing, smelting, slag, and a reason to look for a good rock.

## The chain

```
rock ──> ore ──crusher──> crushed ore ──concentrator──> concentrate ──furnace──> metal
                                              │                                │
                                              └──────────> slag <───────────────┘
                                                             │
                                                       furnace + wood
                                                             │
                                                          glass
```

| Item | From | To |
|---|---|---|
| Iron Ore | iron rocks | Crushed Iron Ore |
| Copper Ore | copper rocks | Crushed Copper Ore |
| Bauxite | aluminium rocks | Crushed Bauxite |
| Quartz | glass rocks | Crushed Quartz |

Shard, ice, wood and coal keep their own uses and gain new ones: flux, washing, fuel.

## Numbers

A normal rock holds 2 ore.

| Route | Ore in | Metal out | Extra |
|---|---|---|---|
| vanilla | 1 rock | 1 metal | — |
| dry | 2 ore | 2 metal | 2 slag |
| wet + flux | 2 ore | 4 metal | 2 slag, 1 ice, 2 shard |

Slag is not waste: two slag and one wood make a glass.

## Grades

The amount is a hash of the rock's id, so it never changes and every player sees the same thing.

| Grade | Share | Ore |
|---|---|---|
| Poor | 50% | 1 |
| Normal | 35% | 2 |
| Rich | 12% | 4 |
| Seam | 3% | 6 |

## Parts

- **Crusher** — ore to crushed ore.
- **Concentrator** — crushed ore to concentrate, slag byproduct, ice doubles it.
- **Furnace** — concentrate to metal, slag byproduct, shard doubles it, slag to glass.
- **Prospector** — what the rocks around hold and where they are.

A machine reads and writes the storage of the chest standing next to it, so no pipe network of its own is needed and machines never shuffle items between each other.

## Rules the mod follows

1. Never break a world: anything unexpected leaves the game exactly as it was, and the mod says so on its page.
2. The host decides. Rock grades and machine work happen on the host only.
3. The chain must pay for itself: a normal rock through the whole chain beats a vanilla rock.
4. No recipe may consume its own output, so a machine can never loop.

## Where the game is reached by name

`Planets.Objects.MinablePlanetObject` and `Items.Model.InventorySlot` live in assemblies mods are not built against. They are reached by reflection, and every field is checked before use:

- `dropRate` (field, `ItemDropRate` struct) with `item`, `amountMin`, `amountMax`
- `InventorySlot` with `HasItem`, `ItemId`, `Quantity`

If any of that is missing, the mod logs why and leaves the game alone. The machines keep working on whatever ore arrives from other mods.

## Next

1. An **Extractor** that digs a rock out layer by layer instead of taking it in one hit, with MK I, MK II and MK III gated by ore type.
2. Power draw per machine.
3. Recipe gating behind research.
