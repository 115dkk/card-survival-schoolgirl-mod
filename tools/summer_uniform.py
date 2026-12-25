"""sua의 교복에서 니트 조끼를 흰 반소매 셔츠로 바꾼 텍스처를 만든다.

render_sua.py가 브라우저에 보낼 때만 쓰고 sua의 파일은 고치지 않는다. 옷의 모양은 그대로이고 색만 바뀐다.
조끼 목선 아래로 들어가던 넥타이는 옷의 3차원 위치(센티미터)에 맞춰 이어서 그린다.
"""
import io
import json
import struct

import numpy as np
from PIL import Image, ImageFilter

SIZE = 2048
SHIRT, COOL, NAVY, STRIPE = (np.array(c, float) for c in ((241, 242, 245), (190, 196, 214), (52, 54, 90), (228, 229, 240)))
# 텍스처에서 조끼 조각이 있는 곳(u0, v0, u1, v1)
BODY = ((0, 0, .328, .306), (.328, 0, .629, .290))
HEM = (0, .799, .617, .888)
NECK = (0, .889, .2335, .921)
ARM = (.2335, .889, .557, .919)
SLEEVE = (.473, .574, .723, .650)
# 넥타이: 높이와 그 높이에서의 반폭
TIE = ((99.6, 0), (102.6, 2.75), (108, 2.5), (114, 2.2), (118.05, 2.0), (119.65, 1.84), (120.75, 1.58), (121.75, 1.22), (122.55, .92), (123.35, .78))


def step(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def line(x, at, width, soft=.05):
    return 1 - step(np.abs(x - at), width / 2, width / 2 + soft)


def positions(sua):
    """텍스처 픽셀마다 옷의 어느 위치인지(cm)와 앞을 보는 정도를 구한다. 조각 밖은 NaN이다."""
    raw = (sua / "export/character.vrm").read_bytes()
    n = struct.unpack("<I", raw[12:16])[0]
    gltf, data = json.loads(raw[20:20 + n]), raw[28 + n:]

    def read(i):
        a = gltf["accessors"][i]
        kind = {5126: "f4", 5125: "u4", 5123: "u2"}[a["componentType"]]
        width = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]
        start = gltf["bufferViews"][a["bufferView"]].get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.frombuffer(data, kind, a["count"] * width, start).reshape(-1, width)

    mesh = next(m for m in gltf["meshes"] if m["name"] == "Cloth")["primitives"][0]
    pos = np.c_[read(mesh["attributes"]["POSITION"]) * 100, read(mesh["attributes"]["NORMAL"])[:, 2]]
    uv = read(mesh["attributes"]["TEXCOORD_0"]).astype(float)
    out = np.full((SIZE, SIZE, 4), np.nan)
    for tri in read(mesh["indices"]).reshape(-1, 3).astype(int):
        a, b, c = uv[tri] * SIZE - .5
        centre = uv[tri].mean(0)
        if not any(r[0] <= centre[0] <= r[2] and r[1] <= centre[1] <= r[3] for r in (*BODY, HEM, NECK, ARM)):
            continue
        area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(area) < 1e-9:
            continue
        x0, y0 = np.floor(np.min((a, b, c), 0)).astype(int)
        x1, y1 = np.ceil(np.max((a, b, c), 0)).astype(int)
        yy, xx = np.mgrid[max(y0, 0):min(y1 + 1, SIZE), max(x0, 0):min(x1 + 1, SIZE)]
        s = ((xx - a[0]) * (c[1] - a[1]) - (yy - a[1]) * (c[0] - a[0])) / area
        t = ((b[0] - a[0]) * (yy - a[1]) - (b[1] - a[1]) * (xx - a[0])) / area
        inside = (s >= -.02) & (t >= -.02) & (s + t <= 1.02)
        p = pos[tri]
        out[yy[inside], xx[inside]] = p[0] + s[inside, None] * (p[1] - p[0]) + t[inside, None] * (p[2] - p[0])
    # 조각의 가장자리를 몇 픽셀 넓혀 이음매가 비치지 않게 한다.
    for _ in range(6):
        empty = np.isnan(out[..., 0])
        for axis, by in ((0, 1), (0, -1), (1, 1), (1, -1)):
            near = np.roll(out, by, axis)
            fill = empty & np.isnan(out[..., 0]) & ~np.isnan(near[..., 0])
            out[fill] = near[fill]
    return out


def area(r):
    m = np.zeros((SIZE, SIZE), bool)
    m[int(r[1] * SIZE):int(r[3] * SIZE), int(r[0] * SIZE):int(r[2] * SIZE)] = True
    return m


def blend(a, b, k):
    return a * (1 - k[..., None]) + b * k[..., None]


def textures(sua):
    """바꾼 텍스처를 파일 이름과 JPEG 내용으로 돌려준다."""
    tex = {n: np.asarray(Image.open(sua / f"viewer/tex/T_Cloth_{n}.jpg").convert("RGB"), float).copy() for n in ("BaseColor", "Normal", "ORM")}
    base, normal, orm = tex["BaseColor"], tex["Normal"], tex["ORM"]
    soft = np.asarray(Image.fromarray(base.astype("uint8")).filter(ImageFilter.GaussianBlur(3)), float).mean(2)
    smooth = np.asarray(Image.fromarray(normal.astype("uint8")).filter(ImageFilter.GaussianBlur(3)), float)
    place = positions(sua)
    x, y, front = (np.nan_to_num(place[..., i]) for i in (0, 1, 3))

    cotton = orm[int(.40 * SIZE), int(.17 * SIZE)].copy()      # 흰 셔츠 천의 재질
    body = area(BODY[0]) | area(BODY[1])
    trims = area(HEM) | area(NECK) | area(ARM)
    shirt = body | trims
    fold = np.where(body, np.clip((168 - soft) / 60, 0, 1), 0)      # 조끼에 그려진 주름은 남긴다
    colour = blend(np.broadcast_to(SHIRT, base.shape), COOL, fold)
    normal[body] = smooth[body]
    normal[trims] = (128, 128, 255)
    orm[shirt] = cotton

    # 단추 여밈과 밑단 박음질
    ahead = step(front, .1, .3) * shirt
    seam = np.maximum(line(x, 1.45, .05), line(x, -1.45, .05)) * ahead * .15
    seam = np.maximum(seam, line(y, 85.6, .06) * area(HEM) * .20)
    colour = colour * (1 - seam[..., None])
    for at in (97.2, 91.6, 86.9):
        d = np.hypot(x, y - at)
        colour = colour * (1 - .32 * ((1 - step(d, .46, .54)) * ahead)[..., None])
        colour = blend(colour, np.array([214, 218, 230.]), (1 - step(d, .36, .42)) * ahead)

    # 넥타이. 무늬의 간격과 기울기는 목선 안에 보이는 부분과 같다.
    half = np.interp(y, [p[0] for p in TIE], [p[1] for p in TIE], left=-9, right=-9)
    away = np.abs(x) - half
    colour = blend(colour, COOL * .85, (1 - step(away, 0, .9)) * ahead * .28)
    cloth = np.broadcast_to(NAVY, colour.shape)
    slope = np.hypot(1, .744)
    across = (y - 119.96 - x * .744) / slope
    for k in range(5):
        for side in (-.15, .15):
            cloth = blend(cloth, STRIPE, line(across, -4.8 * k / slope + side, .075) * .92)
    cloth = cloth * (1 - .35 * step(away, -.28, -.02))[..., None]
    colour = blend(colour, cloth, (1 - step(away, -.05, .05)) * ahead)
    base[shirt] = colour[shirt]

    base[area(SLEEVE) & (soft < 205)] = COOL      # 소매 위쪽에 조금 보이던 조끼 안단

    out = {}
    for name, a in tex.items():
        f = io.BytesIO()
        Image.fromarray(np.clip(a, 0, 255).astype("uint8")).save(f, "JPEG", quality=97, subsampling=0)
        out[f"T_Cloth_{name}.jpg"] = f.getvalue()
    return out
