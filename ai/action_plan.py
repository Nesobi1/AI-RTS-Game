import json
from typing import Literal, Optional

from pydantic import BaseModel, Field

from config import MAX_ACTIONS, ROOT
from game_data import BUILDINGS, RESOURCES, TECHS, UNITS, cost_of

ActionType = Literal["TRAIN", "BUILD", "GATHER", "RESEARCH", "ATTACK", "DEFEND"]


class Action(BaseModel):
    type: ActionType
    unit_type: Optional[Literal["Worker", "Soldier", "Netrunner", "Heavy"]] = None
    count: Optional[int] = Field(default=None, ge=1, le=5)
    building_type: Optional[Literal["Barrack", "CryptoMine", "NanofiberFactory", "NutriantVat"]] = None
    resource: Optional[Literal["Crypto", "Nanofiber"]] = None
    tech: Optional[Literal["Smart Ammo"]] = None
    target_id: Optional[int] = None
    reason: str = Field(max_length=200)


class ActionPlan(BaseModel):
    summary: str = Field(max_length=400)
    actions: list[Action] = Field(max_length=MAX_ACTIONS)


FIELDS_BY_TYPE = {
    "TRAIN": {"unit_type", "count"},
    "BUILD": {"building_type"},
    "GATHER": {"resource", "count"},
    "RESEARCH": {"tech"},
    "ATTACK": {"target_id"},
    "DEFEND": set(),
}
OPTIONAL_FIELDS = {"unit_type", "count", "building_type", "resource", "tech", "target_id"}


def clean_plan(plan: ActionPlan) -> ActionPlan:
    for action in plan.actions:
        for field in OPTIONAL_FIELDS - FIELDS_BY_TYPE[action.type]:
            setattr(action, field, None)
    return plan


def export_schema():
    path = ROOT / "schema" / "action_plan.schema.json"
    path.write_text(json.dumps(ActionPlan.model_json_schema(), indent=2), encoding="utf-8")
    return path


def action_cost(action: Action) -> dict:
    if action.type == "TRAIN" and action.unit_type:
        return cost_of("unit", action.unit_type, action.count or 1)
    if action.type == "BUILD" and action.building_type:
        return cost_of("building", action.building_type)
    if action.type == "RESEARCH" and action.tech:
        return cost_of("tech", action.tech)
    return {r: 0 for r in RESOURCES}


def validate_plan(plan: ActionPlan, snapshot: dict) -> list[dict]:
    units = snapshot.get("units", [])
    buildings = snapshot.get("buildings", [])
    building_types = [b["type"] for b in buildings]
    army = [u for u in units if UNITS[u["type"]]["damage"] > 0] if units else []
    workers = [u for u in units if u["type"] == "Worker"]
    known_targets = {e["id"] for e in snapshot.get("visibleEnemies", [])} | {e["id"] for e in snapshot.get("rememberedEnemyBuildings", [])}
    free_tiles = {t["type"] for t in snapshot.get("knownResourceTiles", []) if not t["hasExtractor"]}
    budget = dict(snapshot.get("resources", {}))

    results = []
    for action in plan.actions:
        problem = check_action(action, buildings, building_types, army, workers, known_targets, free_tiles, snapshot)
        if problem is None:
            cost = action_cost(action)
            if any(budget.get(r, 0) < cost[r] for r in RESOURCES):
                problem = "not enough resources for this step"
            else:
                for r in RESOURCES:
                    budget[r] = budget.get(r, 0) - cost[r]
        results.append({"action": action.model_dump(exclude_none=True), "valid": problem is None, "problem": problem})
    return results


def check_action(action, buildings, building_types, army, workers, known_targets, free_tiles, snapshot):
    if action.type == "TRAIN":
        if not action.unit_type:
            return "unit_type is required"
        if not any(action.unit_type in b.get("canTrain", []) for b in buildings):
            return f"no building that can train {action.unit_type}"
    elif action.type == "BUILD":
        if not action.building_type:
            return "building_type is required"
        tile = BUILDINGS[action.building_type].get("needs_tile")
        if tile and tile not in free_tiles:
            return f"no known free {tile} tile"
    elif action.type == "GATHER":
        if not action.resource:
            return "resource is required"
        extractor = "CryptoMine" if action.resource == "Crypto" else "NanofiberFactory"
        if extractor not in building_types:
            return f"no {extractor} to gather from"
        if not workers:
            return "no workers"
    elif action.type == "RESEARCH":
        if not action.tech:
            return "tech is required"
        if action.tech in snapshot.get("researchedTech", []):
            return "already researched"
        if not any(b.get("research") == action.tech and not b.get("researching") for b in buildings):
            return "no building can research this right now"
    elif action.type == "ATTACK":
        if action.target_id is None:
            return "target_id is required"
        if action.target_id not in known_targets:
            return "target is not visible or remembered (fog of war)"
        if not army:
            return "no military units"
    elif action.type == "DEFEND":
        if not army:
            return "no military units"
    return None


if __name__ == "__main__":
    print(export_schema())
