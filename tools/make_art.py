"""카드 그림을 만든다.

    python tools/make_art.py <render_sua.py의 출력 폴더>

캐릭터와 교복 그림은 src/Schoolgirl/Images/sua/에, 직접 그린 소품은 src/Schoolgirl/Images/에 저장한다.
두 폴더는 라이선스가 다르므로 섞지 않는다.
원작 카드 그림은 341x512이고 여기서는 그 두 배로 만든다. 소품은 원작처럼 아래에서 30픽셀쯤 띄운다.
"""
import math
import pathlib
import sys

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter, ImageOps

W, H = 682, 1024
OUT = pathlib.Path(__file__).parent.parent / "src/Schoolgirl/Images"
SHADOW = (150, 140, 100)


# ---------- 공통 ----------
def noise(size, scale, seed):
    r = np.random.default_rng(seed)
    small = Image.fromarray((r.random((max(2, size[1] // scale), max(2, size[0] // scale))) * 255).astype("uint8"))
    return np.asarray(small.resize(size, Image.BICUBIC), float) / 255


def painterly(im, seed=1, amount=.10):
    """평평한 채색에 붓 자국 같은 밝기 차이를 준다."""
    a = np.asarray(im.convert("RGBA"), float)
    n = noise(im.size, 26, seed) * .6 + noise(im.size, 7, seed + 1) * .4
    a[..., :3] = np.clip(a[..., :3] * (1 + (n[..., None] - .5) * 2 * amount), 0, 255)
    return Image.fromarray(a.astype("uint8"), "RGBA")


def shape(points, fill, blur=0):
    im = Image.new("RGBA", (W * 2, H * 2))
    ImageDraw.Draw(im).polygon([(x * 2, y * 2) for x, y in points], fill=fill)
    im = im.resize((W, H), Image.LANCZOS)
    return im.filter(ImageFilter.GaussianBlur(blur)) if blur else im


def curve(points, n=14):
    """점들을 지나는 매끄러운 닫힌 곡선(Catmull-Rom)."""
    out, m = [], len(points)
    for i in range(m):
        p0, p1, p2, p3 = (np.array(points[(i + k) % m], float) for k in (-1, 0, 1, 2))
        for t in np.linspace(0, 1, n, endpoint=False):
            out.append(tuple(.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3)))
    return out


def clip(layer, mask_of):
    layer.putalpha(ImageChops.multiply(layer.getchannel("A"), mask_of.getchannel("A")))
    return layer


def ground(im, dx=-8, dy=16):
    """원작 소품 그림처럼 바닥에 닿은 그림자를 아래에 깐다."""
    s = Image.new("RGBA", im.size)
    a = im.getchannel("A").filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(3))
    s.paste(SHADOW + (255,), (0, 0), a.point(lambda v: int(v * .85)))
    base = Image.new("RGBA", im.size)
    base.paste(s, (dx, dy))
    base.alpha_composite(im)
    return base


def outline(im, color, width=5):
    a = im.getchannel("A")
    edge = ImageChops.subtract(a, a.filter(ImageFilter.MinFilter(width)))
    line = Image.new("RGBA", im.size, color + (255,))
    line.putalpha(edge.filter(ImageFilter.GaussianBlur(.8)))
    out = im.copy()
    out.alpha_composite(line)
    return out


def save(im, name, sua=False):
    path = OUT / "sua" / f"{name}.png" if sua else OUT / f"{name}.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    im.save(path, optimize=True)
    print(path.name, im.size)


# ---------- 정글 배경 ----------
def frond(d, x, y, ang, length, color, rng, s=2):
    """야자 잎 한 장. 휘어진 줄기에서 잎 조각이 양쪽으로 난다."""
    bend = rng.uniform(-.9, .9)
    px, py = x, y
    for i in range(26):
        t = i / 25
        a = ang + bend * t * t
        nx, ny = px + math.cos(a) * length / 25, py + math.sin(a) * length / 25
        blade = length * .30 * math.sin(math.pi * min(1, t * .9 + .12))
        for side in (-1, 1):
            b = a + side * (1.0 - .35 * t)
            tip = (nx + math.cos(b) * blade, ny + math.sin(b) * blade + blade * .22)
            k = rng.uniform(.8, 1.2)
            c = tuple(int(min(255, v * k)) for v in color)
            w = max(2, length * .013)
            d.polygon([((nx - math.cos(a) * w) * s, (ny - math.sin(a) * w) * s), (tip[0] * s, tip[1] * s),
                       ((nx + math.cos(a) * w) * s, (ny + math.sin(a) * w) * s)], fill=c)
        px, py = nx, ny


def jungle(seed, sky=.30, dark=1.0):
    rng = np.random.default_rng(seed)
    im = Image.new("RGB", (W * 2, H * 2), (10, 62, 30))
    d = ImageDraw.Draw(im)
    for y in range(int(H * 2 * sky)):
        k = y / (H * 2 * sky)
        d.line([(0, y), (W * 2, y)], fill=(int(70 + 80 * k), int(185 + 25 * k), int(238 - 10 * k)))
    layers = ((46, (16, 78, 38), 330, sky * .8), (44, (18, 104, 44), 290, sky * 1.15), (40, (26, 134, 52), 240, .55), (34, (44, 164, 62), 190, .78))
    for li, (n, col, size, top) in enumerate(layers):
        if li == 1:
            for _ in range(3):      # 나무줄기
                x = rng.uniform(.05, .95) * W
                lean = rng.uniform(-60, 60)
                w = rng.uniform(16, 30)
                d.polygon([((x - w) * 2, H * 2), ((x + lean - w * .6) * 2, 0), ((x + lean + w * .6) * 2, 0), ((x + w) * 2, H * 2)], fill=(74, 58, 40))
                for yy in range(0, H * 2, 34):
                    xx = x + lean * (1 - yy / (H * 2))
                    d.line([((xx - w * .8) * 2, yy), ((xx + w * .8) * 2, yy + 14)], fill=(54, 42, 30), width=5)
        if li == 0:             # 하늘과 숲이 만나는 선을 잎으로 가린다
            for i in range(60):
                frond(d, (i / 59) * (W + 120) - 60, H * sky + rng.uniform(-10, 60), rng.uniform(-2.4, -.7), rng.uniform(110, 260), col, rng)
        for _ in range(n):
            frond(d, rng.uniform(-60, W + 60), rng.uniform(top * H, H * 1.08), rng.uniform(-math.pi, 0) + rng.uniform(-.3, .3), size * rng.uniform(.7, 1.25), col, rng)
    im = im.resize((W, H), Image.LANCZOS).filter(ImageFilter.ModeFilter(5)).filter(ImageFilter.GaussianBlur(.8))
    im = painterly(im, seed, .16).convert("RGB")
    return ImageEnhance.Brightness(im).enhance(dark).convert("RGBA")


def figure(render, sat=.92, tint=(247, 247, 238)):
    """렌더링한 캐릭터를 배경의 붓질과 빛에 맞춘다."""
    f = Image.open(render).convert("RGBA").resize((W, H), Image.LANCZOS)
    a = f.getchannel("A")
    rgb = f.convert("RGB").filter(ImageFilter.ModeFilter(3))
    rgb = ImageChops.multiply(ImageEnhance.Color(rgb).enhance(sat), Image.new("RGB", rgb.size, tint))
    out = painterly(rgb, 9, .03)
    out.putalpha(a)
    return out


def rim(bg, fig):
    """인물 둘레에 어두운 테두리를 옅게 깔아 배경과 떼어 놓는다."""
    s = Image.new("RGBA", fig.size, (6, 30, 14, 255))
    s.putalpha(fig.getchannel("A").filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(9)).point(lambda v: int(v * .55)))
    bg.alpha_composite(s)
    bg.alpha_composite(fig)
    return bg


def strap(im, a, b, color, width):
    lay = Image.new("RGBA", (W * 2, H * 2))
    d = ImageDraw.Draw(lay)
    d.line([(a[0] * 2, a[1] * 2), (b[0] * 2, b[1] * 2)], fill=tuple(int(c * .55) for c in color) + (255,), width=width * 2 + 6)
    d.line([(a[0] * 2, a[1] * 2), (b[0] * 2, b[1] * 2)], fill=color + (255,), width=width * 2)
    im.alpha_composite(lay.resize((W, H), Image.LANCZOS))


def canopy(im):
    """나뭇가지에 걸린 주황색 낙하산 천."""
    top = curve([(-60, -80), (W + 60, -80), (W + 70, 80), (590, 128), (480, 92), (341, 134), (205, 94), (90, 130), (-70, 76)])
    base = shape(top, (226, 84, 18, 255))
    for i, x in enumerate(range(-40, W + 80, 92)):
        lay = shape([(x, -90), (x + 46, -90), (341 + (x + 46 - 341) * 1.06, 150), (341 + (x - 341) * 1.06, 150)], (250, 118, 36, 255), 5)
        base.alpha_composite(clip(lay, base))
    im.alpha_composite(outline(painterly(base, 5, .12), (110, 34, 8), 7))


def scenes(r):
    bg = jungle(11, sky=.34)
    hang = figure(r / "hang.png")
    hands = HANDS
    for (x, y), side in zip(hands, (-1, 1)):
        strap(bg, (x - side * 22, 470), (x, y), (222, 120, 44), 8)      # 어깨에서 손까지 올라가는 줄
        for dx in (-70, -24, 24, 70):
            strap(bg, (x, y), (x + dx * 1.3, 60), (232, 226, 210), 2)
    canopy(bg)
    im = rim(bg, hang)
    for frm in jungle_front(3):
        im.alpha_composite(frm)
    save(im, "Event_SchoolgirlIntro1", True)

    save(rim(jungle(23, sky=.24, dark=.92), figure(r / "look.png")), "Event_SchoolgirlIntro2", True)

    # 외치는 장면은 배경을 흐리게 하고 집중선을 넣는다.
    bg = jungle(37, sky=.2, dark=.62).filter(ImageFilter.GaussianBlur(5))
    lay = Image.new("RGBA", (W * 2, H * 2))
    d = ImageDraw.Draw(lay)
    rng = np.random.default_rng(4)
    for i in range(120):
        a = i / 120 * 2 * math.pi + rng.uniform(-.02, .02)
        r0, w = rng.uniform(470, 640), rng.uniform(.006, .02)
        c = (W, H * 1.05)
        d.polygon([(c[0] + math.cos(a) * r0 * .9, c[1] + math.sin(a) * r0 * 1.25)] +
                  [(c[0] + math.cos(a + s * w) * 1700, c[1] + math.sin(a + s * w) * 1700) for s in (-1, 1)], fill=(236, 248, 226, 190))
    bg.alpha_composite(lay.resize((W, H), Image.LANCZOS))
    save(rim(bg, figure(r / "shock.png")), "Event_SchoolgirlIntro3", True)


def jungle_front(seed):
    """화면 아래쪽을 가리는 가까운 잎."""
    rng = np.random.default_rng(seed)
    im = Image.new("RGBA", (W * 2, H * 2))
    d = ImageDraw.Draw(im)
    for _ in range(16):
        x = rng.uniform(-40, W + 40)
        frond(d, x, H + 70, -math.pi / 2 + (x / W - .5) * 1.1 + rng.uniform(-.3, .3), rng.uniform(190, 290), (34, 128, 50), rng)
    yield painterly(im.resize((W, H), Image.LANCZOS), seed, .16)


def portrait(r):
    """원작 초상화처럼 누런 종이에 연필로 그린 그림으로 바꾼다."""
    f = Image.open(r / "portrait.png").convert("RGBA").resize((W, H), Image.LANCZOS)
    paper = Image.new("RGBA", (W, H), (255, 255, 255, 255))
    paper.alpha_composite(f)
    g = paper.convert("L").crop((0, 128, W, 128 + int(W * 256 / 197))).resize((394, 512), Image.LANCZOS)
    a = f.getchannel("A").crop((0, 128, W, 128 + int(W * 256 / 197))).resize((394, 512), Image.LANCZOS)
    blur = ImageOps.invert(g).filter(ImageFilter.GaussianBlur(7))
    x, b = np.asarray(g, float), np.asarray(blur, float)
    dodge = np.clip(x * 255 / np.maximum(256 - b, 1), 0, 255)          # 연필 선
    tone = 255 * (x / 255) ** .8
    n = noise((394, 512), 2, 5)
    hatch = (np.sin((np.add.outer(np.arange(512) * 1.0, np.arange(394) * 1.0)) * 1.5 + n * 5) * .5 + .5)
    dark = 1 - tone / 255
    out = np.minimum(dodge * .45 + tone * .55, 255) - hatch * 46 * dark - (n - .5) * 30 * dark
    out = np.clip((out - 26) * 1.12, 0, 255) / 255
    st = noise((394, 512), 40, 8) * .6 + noise((394, 512), 9, 9) * .4
    paper_rgb = np.array([236, 220, 192]) * (1.04 - .20 * st[..., None])
    ax = np.asarray(a, float)[..., None] / 255
    skin = paper_rgb * (1 - ax * .5) + np.array([250, 246, 238]) * ax * .5
    rgb = skin * out[..., None] + np.array([28, 24, 22]) * (1 - out[..., None])
    yy, xx = np.mgrid[0:512, 0:394]
    v = np.clip(1 - (((xx - 197) / 330) ** 4 + ((yy - 256) / 400) ** 4), .75, 1)[..., None]
    save(Image.fromarray(np.clip(rgb * v, 0, 255).astype("uint8")).convert("RGBA"), "Schoolgirl", True)


def uniform(r):
    """옷만 렌더링한 그림을 윗옷과 치마로 나눈다."""
    f = Image.open(r / "uniform.png").convert("RGBA")
    a = np.asarray(f).copy()
    h = a.shape[0]
    a[:int(h * .118)] = 0           # 얼굴에 붙은 눈과 입
    for name, part in (("SchoolUniformTop", (0, int(h * (HEM - .009)))), ("SchoolUniformSkirt", (int(h * HEM), h))):
        b = np.zeros_like(a)
        b[part[0]:part[1]] = a[part[0]:part[1]]
        im = Image.fromarray(b, "RGBA")
        im = im.crop(im.getchannel("A").point(lambda v: 255 * (v > 20)).getbbox())
        k = min(640 / im.width, 700 / im.height)
        im = im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS)
        full = Image.new("RGBA", (W, H))
        full.alpha_composite(im, ((W - im.width) // 2 + 4, H - 80 - im.height))
        full = outline(painterly(full, 3, .08), (40, 42, 58), 5)
        save(ground(full), name, True)


# ---------- 소품 ----------
def body_of_revolution(profile):
    """(y, 반지름) 목록을 좌우 대칭 외곽선으로 만든다."""
    ys = np.array([p[0] for p in profile], float)
    rs = np.array([p[1] for p in profile], float)
    y = np.linspace(ys[0], ys[-1], 220)
    m = np.zeros_like(y)
    # 단조 구간을 지키는 코사인 보간
    for i, v in enumerate(y):
        k = min(np.searchsorted(ys, v, "right") - 1, len(ys) - 2)
        t = (v - ys[k]) / (ys[k + 1] - ys[k])
        t = (1 - math.cos(math.pi * t)) / 2
        m[i] = rs[k] + (rs[k + 1] - rs[k]) * t
    return y, m


def solid(y, r, cx, color, light=(-.35, .55), rough=0):
    """회전체를 원기둥 명암으로 칠한다. color는 (빨강, 초록, 파랑, 불투명도)."""
    yy, xx = np.mgrid[0:H, 0:W].astype(float)
    rad = np.interp(yy[:, 0], y, r, left=0, right=0)[:, None]
    u = np.where(rad > 0, (xx - cx) / np.maximum(rad, 1e-3), 9)
    inside = np.where(rad > 0, np.clip((1 - np.abs(u)) * rad + .5, 0, 1), 0)
    shade = 1 - .45 * np.clip(np.abs(u - light[0] * .5), 0, 1.4) ** 2
    if rough:
        shade += (noise((W, H), 9, rough) - .5) * .08
    im = np.zeros((H, W, 4))
    im[..., :3] = np.clip(np.array(color[:3]) * shade[..., None], 0, 255)
    im[..., 3] = inside * color[3]
    return Image.fromarray(im.astype("uint8"), "RGBA"), u, inside


def glow(u, inside, y0, y1, at, width, strength):
    yy = np.mgrid[0:H, 0:W][0].astype(float)
    fade = np.clip((yy - y0) / 40, 0, 1) * np.clip((y1 - yy) / 40, 0, 1)
    a = np.exp(-((u - at) / width) ** 2) * fade * inside * strength * (.75 + .5 * noise((W, H), 14, 6))
    im = np.full((H, W, 4), 255.)
    im[..., 3] = np.clip(a, 0, 255)
    return Image.fromarray(im.astype("uint8"), "RGBA")


COLA = [(352, 38), (398, 38), (412, 44), (424, 40), (452, 42), (520, 84), (580, 104), (640, 104), (720, 88), (776, 84), (850, 104), (900, 104), (934, 92), (948, 78)]


def cola():
    """허리가 잘록하고 세로 홈이 난 페트병. 상표 그림은 넣지 않는다."""
    cx = 341
    y, r = body_of_revolution(COLA)
    for name, liquid, foam_color, edge in (("ColaBottleFull", (74, 30, 16, 246), (168, 112, 70, 255), (62, 26, 18)),
                                         ("ColaBottleWater", (58, 142, 196, 214), (190, 230, 246, 255), (30, 72, 104)),
                                         ("ColaBottle", None, None, (58, 84, 92))):
        im = Image.new("RGBA", (W, H))
        glass, u, ins = solid(y, r, cx, (176, 206, 212, 176))
        im.alpha_composite(glass)
        if liquid:
            ly = np.clip(y, 446, None)
            lr = np.where(y >= 446, np.maximum(r - 5, 0), 0)
            lq, _, _ = solid(ly, lr, cx, liquid)
            im.alpha_composite(lq)
            foam = Image.new("RGBA", (W, H))
            d = ImageDraw.Draw(foam)
            d.ellipse([cx - 39, 438, cx + 39, 456], fill=foam_color)
            im.alpha_composite(foam.filter(ImageFilter.GaussianBlur(1.5)))
        # 세로 홈: 병 둘레를 따라 같은 간격이므로 가장자리로 갈수록 촘촘하다.
        yy = np.mgrid[0:H, 0:W][0].astype(float)
        th = np.arcsin(np.clip(u, -1, 1))
        rib = np.cos(th * 11)
        zone = np.clip((yy - 486) / 40, 0, 1) * np.clip((600 - yy) / 14, 0, 1) + np.clip((yy - 712) / 14, 0, 1) * np.clip((926 - yy) / 40, 0, 1)
        for sign, col, k in ((1, (255, 255, 255), 70 if liquid else 96), (-1, (20, 34, 40), 84)):
            a = np.clip(rib * sign - .35, 0, 1) * zone * ins * k * 1.4
            lay = np.zeros((H, W, 4))
            lay[..., :3] = col
            lay[..., 3] = np.clip(a, 0, 255)
            im.alpha_composite(Image.fromarray(lay.astype("uint8"), "RGBA"))
        # 빨간 라벨과 흰 줄. 글자와 상표는 그리지 않는다.
        ly = np.linspace(606, 706, 60)
        lab, lu, li = solid(ly, np.interp(ly, y, r) + 2, cx, (206, 22, 28, 255), rough=3)
        w = np.zeros((H, W, 4))
        w[..., :3] = (246, 240, 236)
        w[..., 3] = np.maximum(np.clip(4 - np.abs(yy - 620), 0, 1), np.clip(4 - np.abs(yy - 692), 0, 1)) * li * 235
        lab.alpha_composite(Image.fromarray(w.astype("uint8"), "RGBA"))
        im.alpha_composite(lab)
        # 뚜껑
        cy = np.linspace(318, 372, 40)
        cap, cu, ci = solid(cy, np.full(40, 43.), cx, (200, 20, 26, 255))
        k = np.zeros((H, W, 4))
        k[..., 3] = np.clip(np.cos(np.arcsin(np.clip(cu, -1, 1)) * 22) - .2, 0, 1) * ci * 80 * (yy > 328)
        cap.alpha_composite(Image.fromarray(k.astype("uint8"), "RGBA"))
        im.alpha_composite(cap)
        im.alpha_composite(glow(u, ins, 452, 940, -.55, .10, 205))
        im.alpha_composite(glow(u, ins, 470, 930, .62, .06, 110))
        im = outline(painterly(im, 12, .07), edge, 5)
        save(ground(im, -6, 14), name)


def tumbler():
    """스테인리스 텀블러."""
    cx = 341
    im = Image.new("RGBA", (W, H))
    y, r = body_of_revolution([(430, 118), (700, 108), (920, 92), (940, 84)])
    b, u, ins = solid(y, r, cx, (86, 146, 158, 255), rough=4)
    im.alpha_composite(b)
    im.alpha_composite(glow(u, ins, 440, 930, -.5, .12, 150))
    im.alpha_composite(glow(u, ins, 450, 920, .7, .07, 70))
    for y0, y1, rr, c in ((904, 944, 90, (178, 184, 188)), (404, 436, 121, (196, 202, 206)), (356, 406, 112, (52, 58, 64)), (336, 360, 96, (40, 45, 50))):
        yy = np.linspace(y0, y1, 20)
        p, pu, pi = solid(yy, np.full(20, float(rr)) if y0 != 904 else np.linspace(93, 84, 20), cx, c + (255,))
        p.alpha_composite(glow(pu, pi, y0 - 40, y1 + 40, -.5, .12, 120))
        im.alpha_composite(p)
    lid = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(lid)
    d.rounded_rectangle([cx - 30, 308, cx + 46, 342], 14, fill=(58, 64, 70, 255))
    im.alpha_composite(lid.filter(ImageFilter.GaussianBlur(1)))
    save(ground(outline(painterly(im, 15, .07), (24, 40, 46), 5), -6, 14), "Tumbler")


def cloth_folds(im, seed, lines, k=60):
    lay = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(lay)
    for pts, w in lines:
        d.line(pts, fill=(10, 14, 34, k), width=w, joint="curve")
    im.alpha_composite(clip(lay.filter(ImageFilter.GaussianBlur(5)), im))
    return painterly(im, seed, .10)


def gym():
    """체육복 윗옷과 바지. 짙은 초록에 흰 줄."""
    base, white, dark = (34, 104, 82, 255), (236, 238, 230, 255), (24, 74, 60, 255)
    top = Image.new("RGBA", (W, H))
    sl = [(196, 296), (150, 320), (92, 430), (34, 640), (24, 760), (106, 780), (140, 650), (192, 520)]
    for m in (False, True):
        f = (lambda p: [(W - x, y) for x, y in p]) if m else (lambda p: p)
        s = shape(curve(f(sl)), base)
        s.alpha_composite(clip(shape(f([(120, 340), (146, 330), (78, 560), (52, 790), (24, 790), (50, 560)]), white, 1), s))
        s.alpha_composite(clip(shape(f([(0, 724), (160, 742), (160, 800), (0, 800)]), dark), s))
        top.alpha_composite(s)
    body = shape(curve([(250, 262), (196, 292), (150, 330), (176, 480), (172, 700), (168, 900), (341, 916), (514, 900), (510, 700), (506, 480), (532, 330), (486, 292), (432, 262), (341, 290)]), base)
    body.alpha_composite(clip(shape([(140, 868), (542, 868), (542, 930), (140, 930)], dark), body))
    top.alpha_composite(outline(body, (18, 52, 42), 5))
    top.alpha_composite(shape(curve([(256, 258), (266, 214), (341, 200), (416, 214), (426, 258), (384, 306), (341, 330), (298, 306)]), dark))
    top.alpha_composite(shape(curve([(286, 246), (341, 222), (396, 246), (341, 300)]), (16, 46, 38, 255)))
    d = ImageDraw.Draw(top)
    d.line([(341, 300), (341, 912)], fill=(206, 212, 208, 255), width=6)
    d.line([(341, 300), (341, 912)], fill=(120, 130, 126, 255), width=2)
    d.rounded_rectangle([332, 330, 350, 366], 4, fill=(214, 218, 216, 255))
    top = cloth_folds(top, 21, [([(190, 560), (260, 600), (300, 680)], 14), ([(500, 520), (440, 600), (400, 640)], 14), ([(186, 790), (280, 770)], 12), ([(496, 800), (420, 770)], 12), ([(80, 560), (120, 600)], 10), ([(600, 560), (560, 600)], 10)])
    save(ground(outline(top, (18, 52, 42), 5)), "GymJacket")

    pants = Image.new("RGBA", (W, H))
    leg = [(190, 262), (341, 262), (345, 420), (330, 660), (306, 930), (176, 930), (166, 660), (170, 420)]
    for m in (False, True):
        f = (lambda p: [(W - x, y) for x, y in p]) if m else (lambda p: p)
        s = shape(f(leg), base)
        s.alpha_composite(clip(shape(f([(186, 250), (214, 250), (196, 460), (194, 660), (204, 940), (176, 940), (166, 660), (170, 440)]), white, 1), s))
        s.alpha_composite(clip(shape(f([(150, 896), (350, 896), (350, 940), (150, 940)]), dark), s))
        pants.alpha_composite(outline(s, (18, 52, 42), 5))
    pants.alpha_composite(shape([(184, 250), (498, 250), (502, 298), (180, 298)], dark))
    d = ImageDraw.Draw(pants)
    for x in range(192, 498, 11):
        d.line([(x, 254), (x, 294)], fill=(18, 56, 46, 255), width=3)
    d.line([(328, 290), (314, 384)], fill=(236, 238, 230, 255), width=6)
    d.line([(350, 290), (362, 372)], fill=(236, 238, 230, 255), width=6)
    pants = cloth_folds(pants, 22, [([(230, 420), (330, 380)], 14), ([(452, 420), (352, 380)], 14), ([(220, 650), (320, 690)], 12), ([(462, 650), (370, 690)], 12), ([(220, 800), (300, 780)], 10), ([(462, 810), (390, 780)], 10)])
    save(ground(outline(pants, (18, 52, 42), 5)), "GymPants")


HANDS = ((190, 180), (492, 180))    # hang 장면에서 두 손이 있는 곳
HEM = .592                          # uniform 장면에서 셔츠 밑단의 높이

if __name__ == "__main__":
    renders = pathlib.Path(sys.argv[1])
    scenes(renders)
    portrait(renders)
    uniform(renders)
    cola()
    tumbler()
    gym()
