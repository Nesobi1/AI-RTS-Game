UNITS = {
    "Worker": {"cost": {"crypto": 0, "nanofiber": 0, "sustenance": 5}, "health": 60, "damage": 0, "range": 0,
               "speed": 30, "train_time": 2.5, "trained_at": "TownCenter", "role": "economy"},
    "Soldier": {"cost": {"crypto": 50, "nanofiber": 0, "sustenance": 5}, "health": 100, "damage": 20, "range": 50,
                "speed": 30, "train_time": 5, "trained_at": "Barrack", "role": "cheap all-round infantry",
                "strong_vs": "Netrunner", "weak_vs": "Heavy"},
    "Netrunner": {"cost": {"crypto": 100, "nanofiber": 0, "sustenance": 10}, "health": 70, "damage": 15, "range": 70,
                  "speed": 33, "train_time": 10, "trained_at": "Barrack", "role": "long-range hacker, fragile",
                  "strong_vs": "Heavy", "weak_vs": "Soldier"},
    "Heavy": {"cost": {"crypto": 200, "nanofiber": 0, "sustenance": 20}, "health": 350, "damage": 40, "range": 40,
              "speed": 20, "train_time": 20, "trained_at": "Barrack", "role": "slow armored brawler",
              "strong_vs": "Soldier", "weak_vs": "Netrunner"},
}

BUILDINGS = {
    "TownCenter": {"cost": {"crypto": 0, "nanofiber": 0, "sustenance": 0}, "buildable": False},
    "Barrack": {"cost": {"crypto": 50, "nanofiber": 200, "sustenance": 0}, "buildable": True},
    "CryptoMine": {"cost": {"crypto": 0, "nanofiber": 50, "sustenance": 0}, "buildable": True, "needs_tile": "Crypto"},
    "NanofiberFactory": {"cost": {"crypto": 50, "nanofiber": 0, "sustenance": 0}, "buildable": True, "needs_tile": "Nanofiber"},
    "NutriantVat": {"cost": {"crypto": 200, "nanofiber": 200, "sustenance": 0}, "buildable": True},
}

TECHS = {
    "Smart Ammo": {"cost": {"crypto": 100, "nanofiber": 100, "sustenance": 0}, "researched_at": "Barrack",
                   "effect": "+25% damage for all your units"},
}

RESOURCES = ("crypto", "nanofiber", "sustenance")


def cost_of(kind: str, name: str, count: int = 1) -> dict:
    table = {"unit": UNITS, "building": BUILDINGS, "tech": TECHS}[kind]
    base = table[name]["cost"]
    return {r: base[r] * count for r in RESOURCES}
