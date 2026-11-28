import json
import time

from mcp.server.fastmcp import FastMCP

import summaries
from action_plan import Action, action_cost
from config import LOG_DIR, SNAPSHOT_PATH
from game_data import RESOURCES
from rag import KnowledgeBase

mcp = FastMCP("rts-commander", log_level="WARNING")
knowledge = KnowledgeBase()


def load_snapshot() -> dict:
    if not SNAPSHOT_PATH.exists():
        return {}
    return json.loads(SNAPSHOT_PATH.read_text(encoding="utf-8"))


def log_call(tool: str, args: dict, result: str):
    LOG_DIR.mkdir(exist_ok=True)
    entry = {"time": time.time(), "tool": tool, "args": args, "result": result[:500]}
    with open(LOG_DIR / "tool_calls.jsonl", "a", encoding="utf-8") as f:
        f.write(json.dumps(entry) + "\n")


def run(tool: str, args: dict, fn) -> str:
    snapshot = load_snapshot()
    result = fn(snapshot) if snapshot else "No game state available yet."
    log_call(tool, args, result)
    return result


@mcp.tool()
def get_game_overview() -> str:
    """Short summary of the match: game time, worker count, army size, buildings and visible enemy count."""
    return run("get_game_overview", {}, summaries.overview)


@mcp.tool()
def get_economy() -> str:
    """Resource levels, worker activity, extractor buildings and free resource tiles you know about."""
    return run("get_economy", {}, summaries.economy)


@mcp.tool()
def get_army_status() -> str:
    """Your army size and composition, idle military units and units being trained."""
    return run("get_army_status", {}, summaries.army)


@mcp.tool()
def get_visible_threats() -> str:
    """Enemies you can currently see (with target ids) and enemy buildings you remember. Hidden enemies are never included."""
    return run("get_visible_threats", {}, summaries.threats)


@mcp.tool()
def get_technology_status() -> str:
    """Technologies already researched, in progress, and available to research now."""
    return run("get_technology_status", {}, summaries.technology)


@mcp.tool()
def search_game_knowledge(query: str) -> str:
    """Search the game rulebook for unit stats, counters, building requirements, technology effects and strategy tips."""
    results = knowledge.search(query, top_k=3)
    text = "\n\n".join(f"[{chunk.source} / {chunk.title}] {chunk.text}" for _, chunk in results) or "Nothing relevant found."
    log_call("search_game_knowledge", {"query": query}, text)
    return text


@mcp.tool()
def estimate_plan_cost(actions: list[dict]) -> str:
    """Estimate the total cost of planned actions and whether you can afford them.
    Each action is like {"type": "TRAIN", "unit_type": "Soldier", "count": 3} or {"type": "BUILD", "building_type": "Barrack"}."""
    snapshot = load_snapshot()
    total = {r: 0 for r in RESOURCES}
    for raw in actions:
        try:
            cost = action_cost(Action(reason="estimate", **raw))
        except Exception:
            continue
        for r in RESOURCES:
            total[r] += cost[r]
    have = snapshot.get("resources", {})
    missing = {r: total[r] - have.get(r, 0) for r in RESOURCES if total[r] > have.get(r, 0)}
    text = "Total cost: " + ", ".join(f"{total[r]} {r}" for r in RESOURCES) + ". "
    text += "Affordable." if not missing else "Not affordable, missing: " + ", ".join(f"{v} {r}" for r, v in missing.items()) + "."
    log_call("estimate_plan_cost", {"actions": actions}, text)
    return text


if __name__ == "__main__":
    mcp.run()
