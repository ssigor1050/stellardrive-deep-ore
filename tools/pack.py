"""Builds content/pack.json: items, parts and research. Run after tools/meshgen.py."""
import json
import os

ROOT = os.path.join(os.path.dirname(__file__), "..")
PACK = os.path.join(ROOT, "content", "pack.json")

DARK = [0.30, 0.30, 0.32]
MID = [0.62, 0.62, 0.64]
LIGHT = [0.86, 0.86, 0.86]
ACCENT = [1.00, 0.54, 0.24]
FIRE = [1.00, 0.72, 0.25]
YELLOW = [1.00, 0.89, 0.25]

FAMILIES = [
    (101, 27200, 27210, 27220, "Iron Ore", "Crushed Iron Ore", "Iron Concentrate", "do_ore_a.obj", [0.55, 0.55, 0.58]),
    (112, 27201, 27211, 27221, "Copper Ore", "Crushed Copper Ore", "Copper Concentrate", "do_ore_b.obj", [0.72, 0.42, 0.22]),
    (104, 27202, 27212, 27222, "Bauxite", "Crushed Bauxite", "Alumina", "do_ore_c.obj", [0.62, 0.45, 0.35]),
    (102, 27203, 27213, 27223, "Quartz", "Crushed Quartz", "Silica", "do_ore_d.obj", [0.85, 0.86, 0.90]),
]


def brighter(colour, factor):
    return [min(1.0, round(c * factor, 3)) for c in colour]


def mesh(resource, colour, position=(0, 0, 0), rotation=None):
    entry = {"resource": resource, "position": list(position), "scale": [1, 1, 1], "color": colour}
    if rotation:
        entry["rotation"] = rotation
    return entry


def item(item_id, name, mass, resource, colour):
    return {"id": item_id, "name": name, "mass": mass, "maxStack": 20,
            "model": {"meshes": [mesh(resource, colour)]}}


def build():
    items = []
    for material, ore, crushed, concentrate, ore_name, crushed_name, concentrate_name, ore_mesh, colour in FAMILIES:
        items.append(item(ore, ore_name, 2, ore_mesh, colour))
        items.append(item(crushed, crushed_name, 1, "do_crushed.obj", brighter(colour, 1.1)))
        items.append(item(concentrate, concentrate_name, 1, "do_pellet.obj", brighter(colour, 1.25)))
    items.append(item(27230, "Slag", 1, "do_slag.obj", [0.32, 0.30, 0.28]))

    parts = [
        {
            "id": 27250, "asset": "DOCrusher", "label": "Crusher",
            "description": "Turns ore into crushed ore. Put it next to a chest, drop ore in the chest, and it works on its own. Crushed ore is twice the amount, so the concentrator has something to wash.",
            "donor": "StorageChest", "state": "StorageState", "menu": "config",
            "buildTab": "Factory", "buildRow": 0, "mass": 90, "snapping": "PreciseOnAny",
            "bounds": {"center": [0, 0.5, 0], "size": [1.0, 1.0, 0.9]},
            "visual": {"clearDonor": True, "fitInteraction": True, "meshes": [
                mesh("do_crusher_body.obj", DARK),
                mesh("do_crusher_hopper.obj", LIGHT),
                mesh("do_spin_x_roller.obj", MID),
                mesh("do_crusher_accent.obj", ACCENT),
            ]},
            "cost": {"110": 30, "103": 5},
            "behaviour": "do_crusher",
        },
        {
            "id": 27251, "asset": "DOConcentrator", "label": "Concentrator",
            "description": "Washes crushed ore into concentrate and leaves slag behind. Two crushed ore make one concentrate, or two if you also give it ice. Put a chest next to it.",
            "donor": "StorageChest", "state": "StorageState", "menu": "config",
            "buildTab": "Factory", "buildRow": 1, "mass": 120, "snapping": "PreciseOnAny",
            "bounds": {"center": [0, 0.55, 0], "size": [1.0, 1.1, 0.9]},
            "visual": {"clearDonor": True, "fitInteraction": True, "meshes": [
                mesh("do_concentrator_body.obj", DARK),
                mesh("do_concentrator_funnel.obj", MID),
                mesh("do_concentrator_tank.obj", LIGHT),
                mesh("do_concentrator_ring.obj", ACCENT),
                mesh("do_concentrator_pipe.obj", MID),
                mesh("do_spin_y_stirrer.obj", ACCENT),
            ]},
            "cost": {"101": 30, "102": 10, "112": 10},
            "behaviour": "do_concentrator",
        },
        {
            "id": 27252, "asset": "DOFurnace", "label": "Furnace",
            "description": "Smelts concentrate back into metal. One concentrate and one wood make one metal; add a shard instead of wood and you get two. Also melts slag into glass. Put a chest next to it.",
            "donor": "StorageChest", "state": "StorageState", "menu": "config",
            "buildTab": "Factory", "buildRow": 2, "mass": 110, "snapping": "PreciseOnAny",
            "bounds": {"center": [0, 0.55, 0], "size": [1.0, 1.1, 0.9]},
            "visual": {"clearDonor": True, "fitInteraction": True, "meshes": [
                mesh("do_furnace_body.obj", DARK),
                mesh("do_furnace_door.obj", LIGHT),
                mesh("do_fire_glow.obj", FIRE),
                mesh("do_furnace_chimney.obj", MID),
                mesh("do_furnace_cap.obj", DARK),
            ]},
            "cost": {"110": 25, "102": 15},
            "behaviour": "do_furnace",
        },
        {
            "id": 27253, "asset": "DOProspector", "label": "Prospector",
            "description": "Looks at the rocks within 80 m and says what each one holds and how far away it is. Rich rocks show in orange. Needs no chest and no research past Geology.",
            "donor": "StorageChest", "state": "StorageState", "menu": "config",
            "buildTab": "Automation", "buildRow": 2, "mass": 30, "snapping": "PreciseOnAny",
            "bounds": {"center": [0, 0.4, 0], "size": [0.6, 0.8, 0.6]},
            "visual": {"clearDonor": True, "fitInteraction": True, "meshes": [
                mesh("do_prospector_body.obj", DARK),
                mesh("do_prospector_mast.obj", MID),
                mesh("do_prospector_dish.obj", LIGHT),
                mesh("do_lamp_beacon.obj", ACCENT),
            ]},
            "cost": {"110": 20, "103": 5},
            "behaviour": "do_prospector",
        },
        {
            "id": 27254, "asset": "DOExtractorI", "label": "Extractor MK I",
            "description": "Digs ore out of the rocks around it and puts it in the chest beside it. Bites iron and copper. A rock holds less after every bite, so nothing is lost if you switch it off.",
            "donor": "StorageChest", "state": "StorageState", "menu": "config",
            "buildTab": "Factory", "buildRow": 3, "mass": 120, "snapping": "PreciseOnAny",
            "bounds": {"center": [0, 0.9, 0], "size": [0.9, 1.8, 0.9]},
            "visual": {"clearDonor": True, "fitInteraction": True, "meshes": [
                mesh("do_extractor_body.obj", DARK),
                mesh("do_extractor_tower.obj", MID),
                mesh("do_extractor_head.obj", LIGHT),
                mesh("do_spin_y_bit.obj", MID),
                mesh("do_extractor_accent.obj", ACCENT),
            ]},
            "cost": {"110": 20, "103": 4},
            "behaviour": "do_extractor",
        },
        {
            "id": 27255, "asset": "DOExtractorII", "label": "Extractor MK II",
            "description": "Faster bits that also bite bauxite. Same reach as MK I, one ore every two and a half seconds.",
            "donor": "StorageChest", "state": "StorageState", "menu": "config",
            "buildTab": "Factory", "buildRow": 4, "mass": 150, "snapping": "PreciseOnAny",
            "bounds": {"center": [0, 0.9, 0], "size": [0.9, 1.8, 0.9]},
            "visual": {"clearDonor": True, "fitInteraction": True, "meshes": [
                mesh("do_extractor_body.obj", DARK),
                mesh("do_extractor_tower.obj", MID),
                mesh("do_extractor_head.obj", LIGHT),
                mesh("do_spin_y_bit.obj", MID),
                mesh("do_extractor_accent.obj", YELLOW),
            ]},
            "cost": {"110": 30, "103": 8, "101": 10},
            "behaviour": "do_extractor",
        },
        {
            "id": 27256, "asset": "DOExtractorIII", "label": "Extractor MK III",
            "description": "Hardened bits that bite quartz, and two ore at a time. The fastest way to feed a crusher without mining by hand.",
            "donor": "StorageChest", "state": "StorageState", "menu": "config",
            "buildTab": "Factory", "buildRow": 5, "mass": 180, "snapping": "PreciseOnAny",
            "bounds": {"center": [0, 0.9, 0], "size": [0.9, 1.8, 0.9]},
            "visual": {"clearDonor": True, "fitInteraction": True, "meshes": [
                mesh("do_extractor_body.obj", DARK),
                mesh("do_extractor_tower.obj", MID),
                mesh("do_extractor_head.obj", LIGHT),
                mesh("do_spin_y_bit.obj", ACCENT),
                mesh("do_extractor_accent.obj", YELLOW),
            ]},
            "cost": {"101": 25, "102": 10, "103": 12},
            "behaviour": "do_extractor",
        },
    ]

    research = [
        {"id": 27261, "name": "Crushing", "position": [7, 0], "requires": [], "parts": ["DOCrusher"], "cost": {"110": 30, "103": 5}},
        {"id": 27263, "name": "Smelting", "position": [7, 1], "requires": [27261], "parts": ["DOFurnace"], "cost": {"110": 25, "102": 15}},
        {"id": 27262, "name": "Concentration", "position": [7, 2], "requires": [27263], "parts": ["DOConcentrator"], "cost": {"101": 30, "102": 10}},
        {"id": 27260, "name": "Geology", "position": [8, 0], "requires": [], "parts": ["DOProspector"], "cost": {"110": 20, "103": 5}},
        {"id": 27267, "name": "Extraction", "position": [8, 1], "requires": [27262], "parts": ["DOExtractorI", "DOExtractorII", "DOExtractorIII"], "cost": {"101": 30, "103": 10}},
    ]

    pack = {"id": "stellardrive.deepore", "name": "Deep Ore", "version": "0.2.0",
            "items": items, "parts": parts, "research": research}
    with open(PACK, "w") as handle:
        json.dump(pack, handle, indent=2)
    print("items %d, parts %d, research %d" % (len(items), len(parts), len(research)))

    missing = []
    for entry in items:
        for m in entry["model"]["meshes"]:
            if not os.path.exists(os.path.join(ROOT, "content", "meshes", m["resource"])):
                missing.append(m["resource"])
    for entry in parts:
        for m in entry["visual"]["meshes"]:
            if not os.path.exists(os.path.join(ROOT, "content", "meshes", m["resource"])):
                missing.append(m["resource"])
    print("missing meshes:", sorted(set(missing)) or "none")


if __name__ == "__main__":
    build()
