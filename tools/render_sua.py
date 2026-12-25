"""sua 뷰어를 헤드리스 브라우저로 돌려 투명 배경 그림을 만든다.

    python tools/render_sua.py <sua 저장소 경로> <출력 폴더> [장면 이름 ...]

뷰어 파일은 고치지 않는다. 브라우저에 보낼 때만 바닥을 빼고 배경색을 바꾼다.
교복의 니트 조끼는 summer_uniform.py가 만든 텍스처로 바꿔 반소매 셔츠로 보이게 한다.
검은 배경과 흰 배경으로 한 번씩 찍어 두 그림의 차이로 투명도를 구한다.
"""
import functools
import http.server
import io
import json
import pathlib
import sys
import threading

import numpy as np
from PIL import Image
from playwright.sync_api import sync_playwright

import summer_uniform

HERE = pathlib.Path(__file__).parent


def matte(black, white):
    b = np.asarray(Image.open(io.BytesIO(black)).convert("RGB"), float) / 255
    w = np.asarray(Image.open(io.BytesIO(white)).convert("RGB"), float) / 255
    a = np.clip(1 - (w - b).mean(2), 0, 1)
    rgb = np.where(a[..., None] > 1e-3, b / np.maximum(a[..., None], 1e-3), 0)
    return Image.fromarray((np.dstack([np.clip(rgb, 0, 1), a]) * 255).round().astype("uint8"), "RGBA")


class Quiet(http.server.SimpleHTTPRequestHandler):
    extensions_map = {**http.server.SimpleHTTPRequestHandler.extensions_map, ".js": "text/javascript"}

    def log_message(self, *_):
        pass


def main():
    sua, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
    scenes = json.loads((HERE / "scenes.json").read_text(encoding="utf8"))
    wanted = sys.argv[3:] or list(scenes)
    out.mkdir(parents=True, exist_ok=True)

    app = (sua / "viewer/app.js").read_text(encoding="utf8")
    for old, new in (("floor.visible = true;", "floor.visible = false;"),
                     ("CLR.setRGB(BG.x, BG.y, BG.z)", "CLR.setRGB(window.__bg, window.__bg, window.__bg)")):
        if app.count(old) != 1:
            raise SystemExit(f"sua 뷰어가 바뀌어 고칠 곳을 찾지 못했습니다: {old}")
        app = app.replace(old, new)

    server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), functools.partial(Quiet, directory=str(sua / "viewer")))
    threading.Thread(target=server.serve_forever, daemon=True).start()
    with sync_playwright() as p:
        browser = p.chromium.launch(args=["--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"])
        page = browser.new_page(viewport={"width": 682, "height": 1024}, device_scale_factor=2)
        page.on("pageerror", lambda e: print("page error:", e))
        page.route("**/app.js", lambda r: r.fulfill(body=app, content_type="text/javascript"))
        page.route("https://fonts.g*/**", lambda r: r.fulfill(body="", content_type="text/css"))
        shirt = summer_uniform.textures(sua)
        page.route("**/tex/T_Cloth_*.jpg", lambda r: r.fulfill(body=shirt[r.request.url.split("/")[-1]], content_type="image/jpeg"))
        page.add_init_script("window.__bg = 1")
        page.goto(f"http://127.0.0.1:{server.server_port}/index.html?shot=1&n=1")
        page.wait_for_function("window.__ready || window.__err", timeout=180000)
        page.add_style_tag(content="body{display:block!important}aside,header,#fold,#load{display:none!important}")
        page.add_script_tag(content=(HERE / "pose.js").read_text(encoding="utf8"))
        for name in wanted:
            info = page.evaluate("s => window.prepare(s)", scenes[name])
            shots = []
            for bg in (0, 1):
                page.evaluate("b => { window.__bg = b; api.render(); }", bg)
                shots.append(page.locator("canvas#view").screenshot())
            matte(*shots).save(out / f"{name}.png")
            print(name, info or "")
        browser.close()
    server.shutdown()


main()
