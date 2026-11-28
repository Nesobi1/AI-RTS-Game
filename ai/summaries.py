import math
from collections import Counter

from game_data import UNITS

MILITARY = {name for name, data in UNITS.items() if data["damage"] > 0}


def size_label(count: int) -> str:
    if count == 0:
        return "none"
    if count <= 3:
        return "small"
    if count <= 8:
        return "medium"
    return "large"


def amount_label(amount: int) -> str:
    if amount < 100:
        return "low"
    if amount < 400:
        return "moderate"
    return "plenty"


def composition(types) -> str:
    counts = Counter(types)
    return ", ".join(f"{n} {t}" for t, n in counts.most_common()) or "nothing"


def base_cell(snapshot: dict):
    for b in snapshot.get("buildings", []):
        if b["type"] == "TownCenter":
            return b["x"], b["z"]
    return None


def distance_label(snapshot: dict, x: int, z: int) -> str:
    base = base_cell(snapshot)
    if base is None:
        return "unknown distance"
    d = math.dist(base, (x, z))
    if d < 15:
        return "near your base"
    if d < 40:
        return "mid-map"
    return "far from your base"


def overview(snapshot: dict) -> str:
    units = snapshot.get("units", [])
    army = [u for u in units if u["type"] in MILITARY]
    workers = [u for u in units if u["type"] == "Worker"]
    minutes = snapshot.get("time", 0) / 60
    phase = "early game" if minutes < 5 else "mid game" if minutes < 15 else "late game"
    enemies = len(snapshot.get("visibleEnemies", []))
    return (f"Game time {minutes:.1f} min ({phase}). "
            f"Workers: {len(workers)}. Army: {size_label(len(army))}. "
            f"Buildings: {composition(b['type'] for b in snapshot.get('buildings', []))}. "
            f"Visible enemies: {size_label(enemies)}.")


def economy(snapshot: dict) -> str:
    res = snapshot.get("resources", {})
    units = snapshot.get("units", [])
    workers = [u for u in units if u["type"] == "Worker"]
    idle = [u for u in workers if u["idle"]]
    buildings = [b["type"] for b in snapshot.get("buildings", [])]
    tiles = snapshot.get("knownResourceTiles", [])
    free = Counter(t["type"] for t in tiles if not t["hasExtractor"])

    lines = [
        "Resources: " + ", ".join(f"{r} {amount_label(res.get(r, 0))} ({res.get(r, 0)})" for r in ("crypto", "nanofiber", "sustenance")) + ".",
        f"Workers: {len(workers)} total, {len(idle)} idle, {len(workers) - len(idle)} busy.",
        f"Extractors: {buildings.count('CryptoMine')} CryptoMine, {buildings.count('NanofiberFactory')} NanofiberFactory, "
        f"{buildings.count('NutriantVat')} NutriantVat (passive sustenance).",
        f"Known free resource tiles: {free.get('Crypto', 0)} Crypto, {free.get('Nanofiber', 0)} Nanofiber.",
    ]
    if buildings.count("CryptoMine") == 0:
        lines.append("No CryptoMine yet: crypto income is zero until one is built on a Crypto tile.")
    if buildings.count("NanofiberFactory") == 0:
        lines.append("No NanofiberFactory yet: nanofiber income is zero until one is built on a Nanofiber tile.")
    return "\n".join(lines)


def army(snapshot: dict) -> str:
    units = [u for u in snapshot.get("units", []) if u["type"] in MILITARY]
    idle = [u for u in units if u["idle"]]
    barracks = [b for b in snapshot.get("buildings", []) if b["type"] == "Barrack"]
    queued = sum(b.get("trainingQueue", 0) for b in barracks)
    if not units:
        text = "Army: none."
    else:
        text = f"Army: {size_label(len(units))} ({composition(u['type'] for u in units)}). {len(idle)} idle."
    text += f" Barracks: {len(barracks)}, units in training queue: {queued}."
    if not barracks:
        text += " Military units need a Barrack."
    return text


def threats(snapshot: dict) -> str:
    enemies = snapshot.get("visibleEnemies", [])
    remembered = snapshot.get("rememberedEnemyBuildings", [])
    lines = []
    if not enemies:
        lines.append("No enemies currently visible (areas outside your vision are unknown).")
    else:
        groups = {}
        for e in enemies:
            groups.setdefault(distance_label(snapshot, e["x"], e["z"]), []).append(e)
        for where, group in groups.items():
            ids = ", ".join(str(e["id"]) for e in group)
            lines.append(f"Enemy group {where}: {size_label(len(group))} ({composition(e['type'] for e in group)}). Target ids: {ids}.")
    if remembered:
        lines.append("Remembered enemy buildings (last seen, may be outdated): " +
                     ", ".join(f"{r['type']} (id {r['id']}, {distance_label(snapshot, r['x'], r['z'])})" for r in remembered) + ".")
    return "\n".join(lines)


def technology(snapshot: dict) -> str:
    researched = snapshot.get("researchedTech", [])
    researching = sorted({b["research"] for b in snapshot.get("buildings", []) if b.get("research") and b.get("researching")})
    available = sorted({b["research"] for b in snapshot.get("buildings", []) if b.get("research")} - set(researching))
    parts = [f"Researched: {', '.join(researched) or 'none'}."]
    parts.append(f"In progress: {', '.join(researching) or 'none'}.")
    parts.append(f"Available to research now: {', '.join(available) or 'none (needs a Barrack)'}.")
    return " ".join(parts)
