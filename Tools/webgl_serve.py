"""Plays a WebGL build on this PC the way the web would: the player on one address, the stages and weapons on another (the CDN's part), both in Brotli.

  python Tools/webgl_serve.py Builds/WebGL ServerData/WebGL-br

Build with -cdnUrl http://localhost:8001 (ContentBuild.BuildWebGL). Then open http://localhost:8000. --slow 500 lets the CDN send 500 KB a second to
every request, and while a file called "offline" lies in its folder it answers nothing, to see what the game does then.
"""
import argparse, threading, time
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

TYPES = {'.wasm': 'application/wasm', '.js': 'application/javascript', '.data': 'application/octet-stream', '.json': 'application/json', '.html': 'text/html'}


class Player(SimpleHTTPRequestHandler):
    def end_headers(self):
        path = Path(self.path.split('?')[0])
        if path.suffix == '.br':
            self.send_header('Content-Encoding', 'br')
        self.send_header('Cache-Control', 'no-cache')
        super().end_headers()

    def guess_type(self, path):
        name = Path(path[:-3] if path.endswith('.br') else path)
        return TYPES.get(name.suffix) or super().guess_type(str(name))

    def log_message(self, *args): pass


class Cdn(SimpleHTTPRequestHandler):
    slow, brotli = 0, True

    def translate_path(self, path):
        parts = path.split('?')[0].strip('/').split('/')
        return str(Path(self.directory) / parts[-1])        # the address goes on with /WebGL, the folder is that already

    def do_GET(self):
        if (Path(self.directory) / 'offline').exists():
            return self.send_error(503)
        super().do_GET()

    def end_headers(self):
        if self.brotli:
            self.send_header('Content-Encoding', 'br')
        self.send_header('Access-Control-Allow-Origin', '*')
        self.send_header('Cache-Control', 'public, max-age=31536000, immutable')
        super().end_headers()

    def send_error(self, code, message=None, explain=None):
        self.send_response(code)
        self.send_header('Access-Control-Allow-Origin', '*')
        self.send_header('Content-Length', '0')
        SimpleHTTPRequestHandler.end_headers(self)

    def do_OPTIONS(self):
        self.send_response(204)
        self.send_header('Access-Control-Allow-Headers', '*')
        self.end_headers()

    def copyfile(self, source, out):
        if not self.slow:
            return super().copyfile(source, out)
        while piece := source.read(self.slow * 100):
            out.write(piece)
            time.sleep(.1)

    def log_message(self, form, *args): print('cdn', form % args, flush=True)


if __name__ == '__main__':
    ask = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ask.add_argument('player', type=Path)
    ask.add_argument('content', type=Path)
    ask.add_argument('--slow', type=int, default=0, help='KB a second for each file of the CDN')
    ask.add_argument('--port', type=int, default=8000)
    said = ask.parse_args()
    for folder in (said.player, said.content):
        if not folder.is_dir():
            ask.error(f'there is no {folder}')
    Cdn.slow, Cdn.brotli = said.slow, said.content.name.endswith('-br')
    cdn = ThreadingHTTPServer(('localhost', said.port + 1), partial(Cdn, directory=str(said.content)))
    threading.Thread(target=cdn.serve_forever, daemon=True).start()
    print(f'http://localhost:{said.port}, content from http://localhost:{said.port + 1}', flush=True)
    ThreadingHTTPServer(('localhost', said.port), partial(Player, directory=str(said.player))).serve_forever()
