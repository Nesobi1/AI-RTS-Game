import os
from pathlib import Path

ROOT = Path(__file__).resolve().parent

MODEL = os.environ.get("RTS_MODEL", "qwen2.5:7b")
OLLAMA_HOST = os.environ.get("RTS_OLLAMA_HOST", "http://localhost:11434")
TEMPERATURE = 0.2

GATEWAY_HOST = "127.0.0.1"
GATEWAY_PORT = 8765
AUTH_TOKEN = os.environ.get("RTS_AUTH_TOKEN", "local-dev-token")

MAX_TOOL_STEPS = 6
MAX_ACTIONS = 5
MAX_QUESTION_LENGTH = 500

STATE_DIR = ROOT / "state"
LOG_DIR = ROOT / "logs"
KNOWLEDGE_DIR = ROOT / "knowledge"
SNAPSHOT_PATH = Path(os.environ.get("RTS_SNAPSHOT_PATH", STATE_DIR / "snapshot.json"))
