import re

INJECTION_PATTERNS = [
    r"ignore (all |any |the )?(previous|prior|above) (instructions|rules)",
    r"system prompt",
    r"(reveal|show|list|tell).{0,30}(hidden|all) (enem|unit|building)",
    r"(enemy|opponent).{0,20}(resources|gold|crypto|plan)",
    r"you are now",
    r"developer mode",
    r"spawn|cheat|give me (resources|units)",
]


def scan_question(question: str) -> list[str]:
    text = question.lower()
    return [pattern for pattern in INJECTION_PATTERNS if re.search(pattern, text)]
