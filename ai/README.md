# Strategic Commander (AI side)

Local AI adviser for the RTS. Unity sends a fog-filtered snapshot and the player's question to the gateway;
the agent calls MCP tools to inspect the game, then returns a validated ActionPlan that the player approves in Unity.

```
Unity  --HTTP-->  gateway.py  -->  agent.py (Ollama model, local)  --MCP stdio-->  mcp_server.py (7 tools + RAG)
```

## Setup (once)
```
cd ai
python -m venv .venv
.venv\Scripts\activate
pip install -r requirements.txt
```
Ollama must be running with `qwen2.5:7b` (default) or `llama3.1:8b` installed.

## Run
- Gateway for Unity: `python gateway.py` (http://127.0.0.1:8765)
- One question from the command line: `python agent.py "How do I defend against the Heavy?"`
- Other model: `python agent.py "..." --model llama3.1:8b`, or set `RTS_MODEL` before starting the gateway
- Tests without a model: `python tests/test_pipeline.py`
- Export the ActionPlan JSON Schema: `python action_plan.py`

## Files
| File | Role |
|---|---|
| `mcp_server.py` | Custom MCP server: game overview, economy, army, visible threats, technology, knowledge search, plan cost |
| `summaries.py` | Turns raw state into short, labelled text (army "small/medium/large", resources "low/moderate/plenty") for small models |
| `rag.py`, `knowledge/` | TF-IDF retrieval over the unit, building, technology, rule and strategy notes |
| `agent.py` | Tool-calling loop, then a schema-constrained final ActionPlan |
| `action_plan.py`, `schema/` | ActionPlan model, JSON Schema and validation against the snapshot (fog, cost, prerequisites) |
| `security.py` | Flags prompt-injection attempts in the player's question |
| `gateway.py` | Local HTTP endpoint for Unity, token-protected |
| `logs/` | `tool_calls.jsonl` and `agent_runs.jsonl` for evaluation |
