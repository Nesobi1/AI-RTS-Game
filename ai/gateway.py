import asyncio
import json
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

from agent import run_agent
from config import AUTH_TOKEN, GATEWAY_HOST, GATEWAY_PORT, MAX_QUESTION_LENGTH, MODEL

lock = threading.Lock()


class Handler(BaseHTTPRequestHandler):
    def _send(self, status: int, body: dict):
        data = json.dumps(body).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        if self.path == "/health":
            self._send(200, {"ok": True, "model": MODEL})
        else:
            self._send(404, {"ok": False, "error": "not found"})

    def do_POST(self):
        if self.path != "/plan":
            return self._send(404, {"ok": False, "error": "not found"})
        if self.headers.get("X-Auth-Token") != AUTH_TOKEN:
            return self._send(401, {"ok": False, "error": "unauthorized"})

        try:
            length = int(self.headers.get("Content-Length", 0))
            body = json.loads(self.rfile.read(length).decode("utf-8"))
            question = str(body["question"]).strip()
            snapshot = body["snapshot"]
            if isinstance(snapshot, str):
                snapshot = json.loads(snapshot)
        except Exception:
            return self._send(400, {"ok": False, "error": "body must be JSON with 'question' and 'snapshot'"})

        if not question or len(question) > MAX_QUESTION_LENGTH:
            return self._send(400, {"ok": False, "error": f"question must be 1-{MAX_QUESTION_LENGTH} characters"})

        with lock:
            try:
                result = asyncio.run(run_agent(question, snapshot))
            except Exception as e:
                return self._send(500, {"ok": False, "error": f"agent failed: {e}"})
        self._send(200, result)

    def log_message(self, format, *args):
        print(f"[gateway] {self.address_string()} {format % args}")


def main():
    server = ThreadingHTTPServer((GATEWAY_HOST, GATEWAY_PORT), Handler)
    print(f"Strategic Commander gateway on http://{GATEWAY_HOST}:{GATEWAY_PORT} (model {MODEL})")
    server.serve_forever()


if __name__ == "__main__":
    main()
