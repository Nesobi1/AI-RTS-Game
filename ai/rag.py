import math
import re
from collections import Counter
from dataclasses import dataclass

from config import KNOWLEDGE_DIR

STOPWORDS = {"the", "a", "an", "and", "or", "of", "to", "is", "in", "on", "for", "it", "be", "can", "with",
             "your", "you", "at", "by", "are", "as", "this", "that", "do", "i", "my", "what", "how", "should"}


@dataclass
class Chunk:
    source: str
    title: str
    text: str
    terms: Counter


def tokenize(text: str) -> list[str]:
    words = re.findall(r"[a-z0-9]+", text.lower())
    return [w[:-1] if w.endswith("s") and len(w) > 3 else w for w in words if w not in STOPWORDS]


def load_chunks() -> list[Chunk]:
    chunks = []
    for path in sorted(KNOWLEDGE_DIR.glob("*.md")):
        for block in re.split(r"^# ", path.read_text(encoding="utf-8"), flags=re.M):
            block = block.strip()
            if not block:
                continue
            title, _, body = block.partition("\n")
            chunks.append(Chunk(path.name, title.strip(), body.strip(), Counter(tokenize(title + " " + title + " " + body))))
    return chunks


class KnowledgeBase:
    def __init__(self):
        self.chunks = load_chunks()
        doc_freq = Counter()
        for chunk in self.chunks:
            doc_freq.update(set(chunk.terms))
        n = len(self.chunks)
        self.idf = {term: math.log((n + 1) / (df + 1)) + 1 for term, df in doc_freq.items()}

    def _vector(self, terms: Counter) -> dict:
        return {t: c * self.idf.get(t, 0.0) for t, c in terms.items()}

    def search(self, query: str, top_k: int = 3) -> list[tuple[float, Chunk]]:
        q = self._vector(Counter(tokenize(query)))
        q_norm = math.sqrt(sum(v * v for v in q.values())) or 1.0
        scored = []
        for chunk in self.chunks:
            d = self._vector(chunk.terms)
            d_norm = math.sqrt(sum(v * v for v in d.values())) or 1.0
            score = sum(q[t] * d.get(t, 0.0) for t in q) / (q_norm * d_norm)
            if score > 0:
                scored.append((score, chunk))
        scored.sort(key=lambda s: s[0], reverse=True)
        return scored[:top_k]
