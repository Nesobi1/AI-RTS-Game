import ollama

from config import MODEL, OLLAMA_HOST, TEMPERATURE


class OllamaLLM:
    """Runs a locally installed Ollama model. Another backend only needs the same chat() method."""

    def __init__(self, model: str = MODEL, host: str = OLLAMA_HOST):
        self.model = model
        self.client = ollama.AsyncClient(host=host)

    async def chat(self, messages, tools=None, schema=None):
        response = await self.client.chat(
            model=self.model,
            messages=messages,
            tools=tools,
            format=schema,
            options={"temperature": TEMPERATURE},
        )
        return response.message
