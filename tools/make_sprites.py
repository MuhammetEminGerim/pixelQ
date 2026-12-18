"""Generates crisp dark-outlined 2D Stardew-style pixel-art PNG sprite sheets
into Assets/Resources/Sprites/ using only the Python standard library.
"""
import os
import struct
import zlib
import math

OUT_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
                       "Assets", "Resources", "Sprites")
os.makedirs(OUT_DIR, exist_ok=True)


def hex_rgba(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def lerp_col(c1, c2, t):
    t = max(0.0, min(1.0, t))
    return (
        int(c1[0] + (c2[0] - c1[0]) * t),
        int(c1[1] + (c2[1] - c1[1]) * t),
        int(c1[2] + (c2[2] - c1[2]) * t),
        int(c1[3] + (c2[3] - c1[3]) * t),
    )


def shade(col, factor):
    return (
        max(0, min(255, int(col[0] * factor))),
        max(0, min(255, int(col[1] * factor))),
        max(0, min(255, int(col[2] * factor))),
        col[3],
    )


OUTLINE = hex_rgba("1b1828")
SHADOW = (18, 16, 28, 92)


class Canvas:
    def __init__(self, w, h):
        self.w = w
        self.h = h
        self.px = [(0, 0, 0, 0)] * (w * h)

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.px[y * self.w + x]
        return (0, 0, 0, 0)

    def set(self, x, y, col):
        if 0 <= x < self.w and 0 <= y < self.h and col[3] > 0:
            if col[3] == 255:
                self.px[y * self.w + x] = col
            else:
                bg = self.px[y * self.w + x]
                a = col[3] / 255.0
                ia = 1.0 - a
                if bg[3] == 0:
                    self.px[y * self.w + x] = col
                else:
                    self.px[y * self.w + x] = (
                        int(col[0] * a + bg[0] * ia),
                        int(col[1] * a + bg[1] * ia),
                        int(col[2] * a + bg[2] * ia),
                        max(bg[3], col[3]),
                    )

    def rect(self, x0, y0, w, h, col):
        for y in range(y0, y0 + h):
            for x in range(x0, x0 + w):
                self.set(x, y, col)

    def ellipse(self, cx, cy, rx, ry, col):
        x0, x1 = int(math.floor(cx - rx - 1)), int(math.ceil(cx + rx + 1))
        y0, y1 = int(math.floor(cy - ry - 1)), int(math.ceil(cy + ry + 1))
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                dx = (x + 0.5 - cx) / max(0.5, rx)
                dy = (y + 0.5 - cy) / max(0.5, ry)
                if dx * dx + dy * dy <= 1.0:
                    self.set(x, y, col)

    def shaded_blob(self, cx, cy, rx, ry, base, hi, lo, seed=0):
        x0, x1 = int(math.floor(cx - rx - 1)), int(math.ceil(cx + rx + 1))
        y0, y1 = int(math.floor(cy - ry - 1)), int(math.ceil(cy + ry + 1))
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                dx = (x + 0.5 - cx) / max(0.5, rx)
                dy = (y + 0.5 - cy) / max(0.5, ry)
                d = dx * dx + dy * dy
                if d <= 1.0:
                    hval = ((x * 73856093) ^ (y * 19349663) ^ (seed * 83492791)) & 15
                    light = -dx * 0.45 - dy * 0.65 + (hval - 7.5) * 0.03
                    if light > 0.28:
                        self.set(x, y, hi)
                    elif light < -0.22 or d > 0.82:
                        self.set(x, y, lo)
                    else:
                        self.set(x, y, base)

    def line(self, x0, y0, x1, y1, col):
        steps = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(steps + 1):
            t = i / steps
            self.set(int(round(x0 + (x1 - x0) * t)), int(round(y0 + (y1 - y0) * t)), col)

    def outline(self, col=OUTLINE, skip_alpha_below=180):
        src = list(self.px)
        for y in range(self.h):
            for x in range(self.w):
                if src[y * self.w + x][3] >= skip_alpha_below:
                    continue
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if 0 <= nx < self.w and 0 <= ny < self.h:
                        if src[ny * self.w + nx][3] >= skip_alpha_below:
                            self.px[y * self.w + x] = col
                            break

    def blit(self, dst, dx, dy):
        for y in range(self.h):
            for x in range(self.w):
                c = self.px[y * self.w + x]
                if c[3] > 0:
                    dst.set(dx + x, dy + y, c)

    def save_png(self, path):
        raw = bytearray()
        for y in range(self.h):
            raw.append(0)
            row_start = y * self.w
            for x in range(self.w):
                r, g, b, a = self.px[row_start + x]
                raw.extend((r, g, b, a))

        def chunk(tag, data):
            return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

        ihdr = struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0)
        idat = zlib.compress(bytes(raw), 9)
        with open(path, "wb") as f:
            f.write(b"\x89PNG\r\n\x1a\n")
            f.write(chunk(b"IHDR", ihdr))
            f.write(chunk(b"IDAT", idat))
            f.write(chunk(b"IEND", b""))


def hhash(x, y, s=0):
    n = (x * 374761393 + y * 668265263 + s * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n ^= (n >> 16)
    return (n & 0xFFFF) / 65535.0


# ------------------------------------------------------------------ 1. PLAYER (4x2 of 32x32)
def draw_player_frame(walk=0, swing=0, dash=False, hurt=False):
    c = Canvas(32, 32)
    bob = -1 if walk in (1, 2) else (1 if swing == 1 else 0)
    lean = 2 if dash else (1 if swing == 2 else 0)

    skin = hex_rgba("f6c89e")
    skin_s = hex_rgba("dc9e72")
    shirt = hex_rgba("d95344")
    shirt_s = hex_rgba("a8392f")
    over = hex_rgba("3c649c")
    over_l = hex_rgba("5282c2")
    over_s = hex_rgba("294670")
    straw = hex_rgba("ecc352")
    straw_l = hex_rgba("fae078")
    straw_s = hex_rgba("bf8e32")
    band = hex_rgba("b84438")
    scarf = hex_rgba("f2e3bc")
    scarf_s = hex_rgba("cbb687")
    hair = hex_rgba("5a3b26")
    boot = hex_rgba("3c2820")
    eye = hex_rgba("1e1a2a")

    cx = 16 + lean
    # legs & boots
    l_off = -2 if walk == 1 else (1 if walk == 2 else 0)
    r_off = 1 if walk == 1 else (-2 if walk == 2 else 0)
    c.rect(cx - 4, 24 + l_off, 3, 4, over_s)
    c.rect(cx - 4, 27 + l_off, 3, 3, boot)
    c.rect(cx + 1, 24 + r_off, 3, 4, over_s)
    c.rect(cx + 1, 27 + r_off, 3, 3, boot)

    # torso & overalls
    by = 16 + bob
    c.rect(cx - 5, by, 10, 8, shirt)
    c.rect(cx - 5, by + 5, 10, 3, shirt_s)
    c.rect(cx - 4, by + 3, 8, 6, over)
    c.rect(cx - 3, by + 1, 6, 4, over_l)
    c.rect(cx - 3, by, 2, 3, over_s)
    c.rect(cx + 1, by, 2, 3, over_s)
    c.rect(cx - 4, by + 7, 8, 2, over_s)

    # scarf + flying tail
    c.rect(cx - 5, by - 1, 10, 3, scarf)
    c.rect(cx - 5, by + 1, 10, 1, scarf_s)
    tail_x = cx - 8 if dash else cx - 7
    c.rect(tail_x, by, 3, 2, scarf)
    c.rect(tail_x - 2, by + 1, 3, 2, scarf_s)

    # back arm
    c.rect(cx - 7, by + 1, 2, 5, shirt_s)
    c.rect(cx - 7, by + 5, 2, 2, skin_s)

    # head & face
    hy = 8 + bob
    c.rect(cx - 4, hy, 8, 7, skin)
    c.rect(cx - 4, hy + 5, 8, 2, skin_s)
    c.rect(cx - 5, hy + 1, 2, 4, hair)
    c.rect(cx + 3, hy + 1, 1, 3, hair)
    c.set(cx + 1, hy + 3, eye)
    c.set(cx + 3, hy + 3, eye)
    c.set(cx + 2, hy + 5, skin_s)

    # straw hat (wide brim + domed crown + red ribbon)
    c.ellipse(cx, hy + 1, 8.2, 2.2, straw_s)
    c.ellipse(cx, hy, 7.6, 1.8, straw)
    c.ellipse(cx - 1, hy - 3, 4.8, 3.0, straw)
    c.ellipse(cx - 1.5, hy - 4, 3.0, 1.8, straw_l)
    c.rect(cx - 5, hy - 1, 10, 1, band)

    # front arm + tool swing pose
    if swing == 1:
        c.rect(cx + 4, by - 2, 3, 4, shirt)
        c.rect(cx + 5, by - 4, 2, 3, skin)
        c.line(cx + 6, by - 4, cx + 10, by - 9, hex_rgba("8f5b34"))
        c.rect(cx + 9, by - 11, 4, 3, hex_rgba("d0dae4"))
    elif swing == 2:
        c.rect(cx + 5, by + 2, 4, 2, shirt)
        c.rect(cx + 8, by + 2, 2, 2, skin)
        c.line(cx + 9, by + 3, cx + 13, by + 6, hex_rgba("8f5b34"))
        c.rect(cx + 12, by + 5, 3, 3, hex_rgba("d0dae4"))
    else:
        c.rect(cx + 5, by + 1, 2, 5, shirt)
        c.rect(cx + 5, by + 5, 2, 2, skin)

    if hurt:
        for i, p in enumerate(c.px):
            if p[3] > 0:
                c.px[i] = lerp_col(p, (255, 220, 210, p[3]), 0.55)

    c.outline()
    return c


def make_player_sheet():
    sheet = Canvas(128, 64)
    frames = [
        draw_player_frame(walk=0),
        draw_player_frame(walk=1),
        draw_player_frame(walk=2),
        draw_player_frame(walk=1, dash=True),
        draw_player_frame(swing=1),
        draw_player_frame(swing=2),
        draw_player_frame(hurt=True),
        draw_player_frame(walk=0),
    ]
    for idx, fr in enumerate(frames):
        fr.blit(sheet, (idx % 4) * 32, (idx // 4) * 32)
    sheet.save_png(os.path.join(OUT_DIR, "player.png"))


# ------------------------------------------------------------------ 2. ROT CREATURES (4x1 of 32x32)
def draw_rot_frame(phase=0, hurt=False):
    c = Canvas(32, 32)
    bob = -1 if phase == 1 else (1 if phase == 2 else 0)
    body_d = hex_rgba("44335c")
    body = hex_rgba("5f487e")
    body_l = hex_rgba("8065a6")
    spore = hex_rgba("5ba85a")
    eye_g = hex_rgba("9aff58")
    eye_c = hex_rgba("eaffc4")
    mouth = hex_rgba("221830")

    cy = 18 + bob
    c.shaded_blob(16, cy, 8.2, 8.5, body, body_l, body_d, seed=phase)
    # wispy bottom tendrils like Concept 1 purple-green slime wisps
    c.ellipse(10, cy + 7, 2.5, 2.2, body_d)
    c.ellipse(16, cy + 8, 2.8, 2.4, body)
    c.ellipse(22, cy + 7, 2.3, 2.0, body_d)
    # spore blobs on top
    c.ellipse(12, cy - 8, 2.2, 1.6, spore)
    c.ellipse(20, cy - 7, 1.8, 1.4, spore)
    c.set(11, cy - 11, spore)
    c.set(21, cy - 10, hex_rgba("88e06c"))
    # glowing eyes
    c.rect(11, cy - 2, 3, 3, eye_g)
    c.set(12, cy - 1, eye_c)
    c.rect(18, cy - 2, 3, 3, eye_g)
    c.set(19, cy - 1, eye_c)
    # jagged little mouth
    c.rect(13, cy + 3, 6, 2, mouth)
    c.set(14, cy + 3, eye_g)
    c.set(17, cy + 3, eye_g)

    if hurt:
        for i, p in enumerate(c.px):
            if p[3] > 0:
                c.px[i] = lerp_col(p, (255, 255, 255, p[3]), 0.72)

    c.outline()
    return c


def make_rot_sheet():
    sheet = Canvas(128, 32)
    for i in range(4):
        draw_rot_frame(phase=i % 3, hurt=(i == 3)).blit(sheet, i * 32, 0)
    sheet.save_png(os.path.join(OUT_DIR, "rot.png"))


# ------------------------------------------------------------------ 3. TREES (4x1 of 48x64)
def draw_oak(variant=0):
    c = Canvas(48, 64)
    trunk = hex_rgba("6d472c")
    trunk_d = hex_rgba("4b301d")
    trunk_l = hex_rgba("8c5d3a")
    g_base = hex_rgba("3c7c3e") if variant == 0 else hex_rgba("478942")
    g_hi = hex_rgba("6bb354") if variant == 0 else hex_rgba("7bc15b")
    g_lo = hex_rgba("28552e") if variant == 0 else hex_rgba("2f6033")

    # trunk + roots
    c.rect(20, 38, 8, 21, trunk)
    c.rect(25, 38, 3, 21, trunk_d)
    c.rect(21, 39, 2, 18, trunk_l)
    c.ellipse(19, 59, 3.2, 2.0, trunk_d)
    c.ellipse(29, 59, 3.2, 2.0, trunk_d)
    c.ellipse(24, 59, 4.0, 2.2, trunk)

    # lush rounded clusters
    c.shaded_blob(24, 30, 16, 13, g_base, g_hi, g_lo, seed=10 + variant)
    c.shaded_blob(14, 28, 10, 9, g_base, g_hi, g_lo, seed=20 + variant)
    c.shaded_blob(34, 29, 10, 9, g_base, g_hi, g_lo, seed=30 + variant)
    c.shaded_blob(24, 18, 13, 11, g_base, g_hi, g_lo, seed=40 + variant)
    c.shaded_blob(19, 14, 8, 6, g_hi, hex_rgba("8fd16a"), g_base, seed=50 + variant)
    c.outline()
    return c


def draw_pine(variant=0):
    c = Canvas(48, 64)
    trunk = hex_rgba("613e27")
    trunk_d = hex_rgba("422919")
    p_base = hex_rgba("2e6844") if variant == 0 else hex_rgba("36754e")
    p_hi = hex_rgba("4d965d") if variant == 0 else hex_rgba("58a468")
    p_lo = hex_rgba("1d452e") if variant == 0 else hex_rgba("235238")

    c.rect(21, 46, 6, 14, trunk)
    c.rect(25, 46, 2, 14, trunk_d)
    c.ellipse(24, 60, 4.5, 1.8, trunk_d)

    tiers = [(42, 16.5, 9.0), (31, 13.5, 8.5), (21, 10.5, 7.5), (12, 7.0, 6.5)]
    for idx, (ty, rx, ry) in enumerate(tiers):
        for y in range(int(ty - ry), int(ty + ry + 2)):
            t = max(0.0, (y - (ty - ry)) / (2.0 * ry))
            half_w = rx * (0.25 + 0.85 * t)
            for x in range(int(24 - half_w), int(24 + half_w + 1)):
                # scalloped pine edge
                dx = (x - 24) / max(1.0, half_w)
                scallop = math.sin(dx * 7.5 + idx) * 1.1
                if y <= ty + ry + scallop:
                    hv = ((x * 73856093) ^ (y * 19349663) ^ variant) & 7
                    if dx < -0.15 and t < 0.72 and hv > 1:
                        c.set(x, y, p_hi)
                    elif dx > 0.35 or t > 0.82:
                        c.set(x, y, p_lo)
                    else:
                        c.set(x, y, p_base)
    c.outline()
    return c


def make_trees_sheet():
    sheet = Canvas(192, 64)
    draw_oak(0).blit(sheet, 0, 0)
    draw_oak(1).blit(sheet, 48, 0)
    draw_pine(0).blit(sheet, 96, 0)
    draw_pine(1).blit(sheet, 144, 0)
    sheet.save_png(os.path.join(OUT_DIR, "trees.png"))


# ------------------------------------------------------------------ 4. NATURE (4x2 of 32x32)
def draw_bush(picked=False):
    c = Canvas(32, 32)
    b = hex_rgba("3c7b40")
    hi = hex_rgba("67b052")
    lo = hex_rgba("26522b")
    c.shaded_blob(16, 20, 10.5, 8.2, b, hi, lo, seed=3)
    c.shaded_blob(10, 21, 5.5, 5.2, b, hi, lo, seed=4)
    c.shaded_blob(22, 21, 5.5, 5.2, b, hi, lo, seed=5)
    c.shaded_blob(16, 14, 7.2, 5.5, b, hi, lo, seed=6)
    if not picked:
        for bx, by in ((11, 18), (15, 13), (20, 17), (14, 22), (21, 22)):
            c.rect(bx, by, 2, 2, hex_rgba("e84a54"))
            c.set(bx, by, hex_rgba("ff9ea4"))
    c.outline()
    return c


def draw_rock(variant=0):
    c = Canvas(32, 32)
    r_base = hex_rgba("828a94")
    r_hi = hex_rgba("adb6c2")
    r_lo = hex_rgba("575e68")
    moss = hex_rgba("55984b")
    if variant == 0:
        c.shaded_blob(16, 21, 10.2, 7.2, r_base, r_hi, r_lo, seed=11)
        c.shaded_blob(12, 16, 6.2, 5.0, r_base, r_hi, r_lo, seed=12)
        c.shaded_blob(13, 13, 4.5, 2.0, moss, hex_rgba("78bf64"), hex_rgba("3c7036"), seed=13)
    else:
        c.shaded_blob(14, 21, 8.5, 7.5, r_base, r_hi, r_lo, seed=14)
        c.shaded_blob(21, 22, 6.0, 5.0, r_base, r_hi, r_lo, seed=15)
        c.shaded_blob(12, 15, 3.8, 2.0, moss, hex_rgba("78bf64"), hex_rgba("3c7036"), seed=16)
    c.outline()
    return c


def draw_stump():
    c = Canvas(32, 32)
    c.ellipse(16, 25, 7.2, 3.5, hex_rgba("5c3c24"))
    c.rect(11, 18, 10, 7, hex_rgba("6d472c"))
    c.rect(18, 18, 3, 7, hex_rgba("4d301c"))
    c.ellipse(16, 18, 5.2, 2.8, hex_rgba("cfa46c"))
    c.ellipse(16, 18, 3.0, 1.5, hex_rgba("b4844e"))
    c.outline()
    return c


def draw_pebbles():
    c = Canvas(32, 32)
    c.shaded_blob(12, 23, 3.6, 2.6, hex_rgba("828a94"), hex_rgba("adb6c2"), hex_rgba("575e68"), seed=21)
    c.shaded_blob(19, 24, 3.0, 2.2, hex_rgba("727982"), hex_rgba("9ba3ae"), hex_rgba("4d535c"), seed=22)
    c.shaded_blob(16, 21, 2.4, 1.8, hex_rgba("949ca6"), hex_rgba("bcc4ce"), hex_rgba("626872"), seed=23)
    c.outline()
    return c


def draw_reeds():
    c = Canvas(32, 32)
    st = hex_rgba("48843f")
    stl = hex_rgba("6fb359")
    head = hex_rgba("7c4a2d")
    head_l = hex_rgba("9d6542")
    for sx, top in ((11, 11), (15, 8), (19, 13), (22, 10)):
        c.line(sx, 28, sx + (1 if sx < 16 else -1), top, st)
        c.set(sx, top + 6, stl)
        if sx in (11, 15, 22):
            c.rect(sx - 1, top, 3, 5, head)
            c.set(sx - 1, top, head_l)
    c.outline()
    return c


def draw_lily():
    c = Canvas(32, 32)
    pad = hex_rgba("479447")
    pad_l = hex_rgba("6dbe5c")
    pad_d = hex_rgba("2e6a34")
    c.ellipse(16, 20, 7.5, 4.5, pad)
    c.ellipse(14, 19, 4.5, 2.5, pad_l)
    c.ellipse(19, 21, 3.0, 2.0, pad_d)
    # notch
    c.px[20 * 32 + 22] = (0, 0, 0, 0)
    c.px[20 * 32 + 23] = (0, 0, 0, 0)
    # pink lotus flower
    c.ellipse(15, 16, 3.0, 2.2, hex_rgba("f49ac1"))
    c.ellipse(15, 15, 1.8, 1.2, hex_rgba("ffd1e6"))
    c.set(15, 16, hex_rgba("ffe066"))
    c.outline()
    return c


def make_nature_sheet():
    sheet = Canvas(128, 64)
    items = [
        draw_bush(False), draw_bush(True), draw_rock(0), draw_rock(1),
        draw_stump(), draw_pebbles(), draw_reeds(), draw_lily(),
    ]
    for i, it in enumerate(items):
        it.blit(sheet, (i % 4) * 32, (i // 4) * 32)
    sheet.save_png(os.path.join(OUT_DIR, "nature.png"))


# ------------------------------------------------------------------ 5. CAMP & STRUCTURES (4x2 of 48x48)
def draw_tent():
    c = Canvas(48, 48)
    cl = hex_rgba("e2cfa6")
    cl_l = hex_rgba("f4e7c8")
    cl_s = hex_rgba("b69c72")
    dark = hex_rgba("2c2233")
    wood = hex_rgba("784f30")

    # pitched tent silhouette
    for y in range(14, 42):
        t = (y - 14) / 27.0
        lx = int(20 - t * 14)
        rx = int(31 + t * 12)
        for x in range(lx, rx + 1):
            if x < 24:
                c.set(x, y, cl_l if (x + y) % 7 != 0 and t < 0.7 else cl)
            else:
                c.set(x, y, cl if t < 0.45 else cl_s)
    # dark triangular tent doorway on front
    for y in range(24, 42):
        t = (y - 24) / 17.0
        hw = int(1 + t * 6.5)
        for x in range(18 - hw, 18 + hw + 1):
            c.set(x, y, dark)
    # ridge pole & pegs
    c.rect(19, 13, 13, 2, wood)
    c.rect(17, 13, 2, 29, wood)
    c.rect(5, 40, 2, 3, wood)
    c.rect(42, 40, 2, 3, wood)
    c.outline()
    return c


def draw_campfire_base():
    c = Canvas(48, 48)
    st = hex_rgba("828a94")
    st_l = hex_rgba("acb4c0")
    st_d = hex_rgba("545b66")
    log = hex_rgba("6e4429")
    ash = hex_rgba("342d3a")
    c.ellipse(24, 34, 11.5, 6.2, ash)
    c.line(16, 36, 32, 31, log)
    c.line(17, 30, 31, 37, log)
    ring = [(14, 34), (17, 30), (24, 29), (31, 30), (34, 34), (31, 38), (24, 40), (17, 38)]
    for rx, ry in ring:
        c.shaded_blob(rx, ry, 2.8, 2.2, st, st_l, st_d, seed=rx)
    c.outline()
    return c


def draw_workbench():
    c = Canvas(48, 48)
    w = hex_rgba("9a6539")
    wl = hex_rgba("bd834f")
    wd = hex_rgba("694022")
    metal = hex_rgba("c5ced8")
    # legs
    c.rect(11, 28, 3, 14, wd)
    c.rect(34, 28, 3, 14, wd)
    c.rect(14, 30, 3, 11, w)
    c.rect(31, 30, 3, 11, w)
    # tabletop + plank lines
    c.rect(8, 20, 32, 9, w)
    c.rect(9, 20, 30, 4, wl)
    c.rect(8, 28, 32, 2, wd)
    c.line(10, 23, 38, 23, wd)
    # hammer & planks on top
    c.line(14, 23, 21, 18, wd)
    c.rect(19, 16, 5, 3, metal)
    c.rect(27, 19, 9, 4, hex_rgba("d8ba84"))
    c.outline()
    return c


def draw_crate():
    c = Canvas(48, 48)
    w = hex_rgba("9a6539")
    wl = hex_rgba("c08652")
    wd = hex_rgba("694022")
    c.rect(14, 22, 20, 18, w)
    c.rect(14, 20, 20, 5, wl)
    c.rect(16, 26, 16, 12, wd)
    c.rect(17, 27, 14, 10, w)
    c.line(17, 27, 30, 36, wd)
    c.line(17, 36, 30, 27, wd)
    c.outline()
    return c


def draw_lantern():
    c = Canvas(48, 48)
    wood = hex_rgba("694022")
    iron = hex_rgba("3c404c")
    glow = hex_rgba("ffda6b")
    c.rect(22, 22, 4, 20, wood)
    c.rect(20, 40, 8, 3, iron)
    c.rect(19, 14, 10, 9, iron)
    c.rect(21, 16, 6, 5, glow)
    c.rect(18, 12, 12, 2, iron)
    c.rect(21, 10, 6, 2, iron)
    c.outline()
    return c


def draw_fence():
    c = Canvas(48, 48)
    w = hex_rgba("9b663a")
    wl = hex_rgba("bf8450")
    wd = hex_rgba("683e20")
    # two vertical posts + 2 horizontal rails
    for px in (12, 32):
        c.rect(px, 18, 5, 22, w)
        c.rect(px, 18, 5, 3, wl)
        c.rect(px + 3, 21, 2, 19, wd)
    c.rect(7, 23, 34, 4, wl)
    c.rect(7, 26, 34, 1, wd)
    c.rect(7, 31, 34, 4, w)
    c.rect(7, 34, 34, 1, wd)
    c.outline()
    return c


def draw_monolith(variant=0):
    c = Canvas(48, 48)
    st = hex_rgba("788088")
    stl = hex_rgba("9ca4ae")
    std = hex_rgba("525862")
    rune = hex_rgba("5ee6dc")
    c.ellipse(24, 42, 10, 4, std)
    for y in range(8, 42):
        hw = 7 - int((42 - y) * 0.08)
        for x in range(24 - hw, 24 + hw + 1):
            c.set(x, y, stl if x < 22 else (std if x > 27 else st))
    # glowing rune
    c.rect(22, 17, 4, 8, rune)
    c.rect(21, 20, 6, 2, rune)
    if variant == 1:
        c.rect(22, 28, 3, 4, rune)
    c.outline()
    return c


def make_camp_sheet():
    sheet = Canvas(192, 96)
    items = [
        draw_tent(), draw_campfire_base(), draw_workbench(), draw_crate(),
        draw_lantern(), draw_fence(), draw_monolith(0), draw_monolith(1),
    ]
    for i, it in enumerate(items):
        it.blit(sheet, (i % 4) * 48, (i // 4) * 48)
    sheet.save_png(os.path.join(OUT_DIR, "camp.png"))


# ------------------------------------------------------------------ 6. FLAME (4x1 of 24x24)
def make_flame_sheet():
    sheet = Canvas(96, 24)
    o = hex_rgba("ff6f28")
    m = hex_rgba("ffb238")
    core = hex_rgba("fff090")
    for f in range(4):
        c = Canvas(24, 24)
        dx = (-1, 1, 0, -1)[f]
        h = (13, 15, 14, 12)[f]
        c.ellipse(12, 17, 6.2, 5.2, o)
        c.ellipse(12 + dx, 15 - (h - 12) // 2, 4.2, 5.0, m)
        c.ellipse(12, 18, 2.8, 3.0, core)
        c.set(10 + f * 2, 6 + (f % 2) * 2, core)
        c.outline(hex_rgba("8f2818"))
        c.blit(sheet, f * 24, 0)
    sheet.save_png(os.path.join(OUT_DIR, "flame.png"))


# ------------------------------------------------------------------ 7. CROPS (4x1 of 24x24)
def make_crops_sheet():
    sheet = Canvas(96, 24)
    g = hex_rgba("4c9844")
    gl = hex_rgba("78c85a")
    gd = hex_rgba("2e642d")
    pk = hex_rgba("ef7627")
    pkl = hex_rgba("ffa94d")
    pkd = hex_rgba("b64918")
    for stage in range(4):
        c = Canvas(24, 24)
        if stage == 0:
            c.rect(11, 16, 2, 5, gd)
            c.ellipse(9, 15, 2.5, 1.5, gl)
            c.ellipse(14, 15, 2.5, 1.5, g)
        elif stage == 1:
            c.rect(11, 14, 2, 7, gd)
            c.ellipse(8, 15, 3.5, 2.2, g)
            c.ellipse(15, 14, 3.5, 2.2, gl)
            c.ellipse(12, 11, 3.0, 2.0, gl)
        elif stage == 2:
            c.ellipse(8, 18, 4.0, 2.5, gd)
            c.ellipse(16, 18, 4.0, 2.5, g)
            c.shaded_blob(12, 16, 4.0, 3.5, hex_rgba("8eb844"), hex_rgba("c6dc5c"), hex_rgba("5e842c"))
            c.rect(11, 11, 2, 3, gd)
        else:
            c.ellipse(6, 19, 3.5, 2.2, gd)
            c.ellipse(18, 19, 3.5, 2.2, g)
            c.shaded_blob(12, 16, 7.0, 5.8, pk, pkl, pkd, seed=9)
            c.line(10, 11, 10, 21, pkd)
            c.line(14, 11, 14, 21, pkd)
            c.rect(11, 8, 2, 4, hex_rgba("4a7432"))
        c.outline()
        c.blit(sheet, stage * 24, 0)
    sheet.save_png(os.path.join(OUT_DIR, "crops.png"))


# ------------------------------------------------------------------ 8. DECOR (4x2 of 16x16)
def make_decor_sheet():
    sheet = Canvas(64, 32)
    cols = [hex_rgba("ffd859"), hex_rgba("70b8ff"), hex_rgba("f488b8")]
    for i, fc in enumerate(cols):
        c = Canvas(16, 16)
        c.rect(7, 9, 2, 5, hex_rgba("40803a"))
        c.ellipse(8, 7, 3.0, 2.6, fc)
        c.set(8, 7, hex_rgba("fff5b8"))
        c.outline()
        c.blit(sheet, i * 16, 0)
    # red & brown mushrooms
    for idx, cap in enumerate((hex_rgba("e24844"), hex_rgba("b67a44"))):
        c = Canvas(16, 16)
        c.rect(7, 9, 3, 5, hex_rgba("ebd9bc"))
        c.ellipse(8, 7, 4.5, 3.0, cap)
        if idx == 0:
            c.set(6, 6, hex_rgba("fff4df"))
            c.set(10, 7, hex_rgba("fff4df"))
        c.outline()
        c.blit(sheet, ((3 + idx) % 4) * 16, ((3 + idx) // 4) * 16)
    # grass tufts
    for idx in range(3):
        c = Canvas(16, 16)
        g = hex_rgba("4b9444")
        gl = hex_rgba("74c05a")
        c.line(6, 13, 4, 8 - idx, g)
        c.line(8, 13, 8, 6, gl)
        c.line(10, 13, 12, 8, g)
        c.outline()
        c.blit(sheet, ((5 + idx) % 4) * 16, ((5 + idx) // 4) * 16)
    sheet.save_png(os.path.join(OUT_DIR, "decor.png"))


# ------------------------------------------------------------------ 9. SEAMLESS ORGANIC GROUND TILES (4x2 of 32x32)
def make_tiles_sheet():
    sheet = Canvas(128, 64)
    # 0: Grass Meadow, 1: Pine Moss Grass, 2: Wildflower Grass, 3: Rocky Grass
    grass_pal = [
        (hex_rgba("4b8940"), hex_rgba("569848"), hex_rgba("3e7736")),
        (hex_rgba("37693a"), hex_rgba("427844"), hex_rgba("2c5730")),
        (hex_rgba("599a47"), hex_rgba("68aa52"), hex_rgba("4a863c")),
        (hex_rgba("616c56"), hex_rgba("727d64"), hex_rgba("515b48")),
    ]
    for idx, (base, hi, lo) in enumerate(grass_pal):
        c = Canvas(32, 32)
        for y in range(32):
            for x in range(32):
                r = hhash(x, y, idx + 1)
                col = hi if r > 0.78 else (lo if r < 0.2 else base)
                c.set(x, y, col)
        # tiny soft grass blade marks (organic pixel painting, NOT harsh square borders!)
        for k in range(10):
            gx = int(hhash(k, idx, 91) * 28) + 2
            gy = int(hhash(k, idx, 92) * 28) + 2
            c.set(gx, gy, hi)
            c.set(gx, gy + 1, lo)
        c.blit(sheet, idx * 32, 0)

    # 4: Dry Tilled Soil, 5: Wet Tilled Soil
    for idx, (bg, furrow, hi) in enumerate((
        (hex_rgba("8f633a"), hex_rgba("6b4626"), hex_rgba("a6784b")),
        (hex_rgba("543624"), hex_rgba("392216"), hex_rgba("6b4630")),
    )):
        c = Canvas(32, 32)
        for y in range(32):
            for x in range(32):
                if 2 <= x <= 29 and 2 <= y <= 29:
                    row = (y % 6) in (0, 1)
                    col = furrow if row else (hi if hhash(x, y, idx + 20) > 0.72 else bg)
                    c.set(x, y, col)
        c.blit(sheet, idx * 32, 32)

    # 6: Warm Dirt Path
    c = Canvas(32, 32)
    db, dhi, dlo = hex_rgba("966e46"), hex_rgba("ad8256"), hex_rgba("7b5836")
    for y in range(32):
        for x in range(32):
            r = hhash(x, y, 77)
            c.set(x, y, dhi if r > 0.8 else (dlo if r < 0.18 else db))
    c.blit(sheet, 64, 32)

    # 7: Shimmering Water
    c = Canvas(32, 32)
    wb, whi, wlo = hex_rgba("3d82b0"), hex_rgba("76bde0"), hex_rgba("2e6a94")
    for y in range(32):
        for x in range(32):
            r = hhash(x, y, 88)
            c.set(x, y, wlo if r < 0.25 else wb)
    for rx, ry in ((4, 7), (18, 12), (9, 22), (21, 27)):
        c.line(rx, ry, rx + 5, ry, whi)
    c.blit(sheet, 96, 32)

    sheet.save_png(os.path.join(OUT_DIR, "tiles.png"))


def make_autotile_sheet(name, fill_fn, rim_fn=None, rim_w=2.4):
    """4x4 grid of 32x32 dual-grid tiles for 4-bit corner mask:
    bit0=SW (-X,-Z), bit1=SE (+X,-Z), bit2=NE (+X,+Z), bit3=NW (-X,+Z).
    Each tile is centered on a grid vertex and fills the quadrants of its 4 corner cells.
    Exposed edges wobble periodically and corners get smooth convex/concave rounding so
    cardinal terrain shapes read as organic curved paths and sandy ponds."""
    sheet = Canvas(128, 128)
    R = 6.4
    two_pi = math.pi * 2.0

    # Periodic over 32px so neighbouring dual tiles join seamlessly in world space.
    def wob_v(v):
        t = (v + 16.0) * two_pi / 32.0
        return 0.80 * math.sin(t + 0.7) + 0.36 * math.sin(2.0 * t + 2.1)

    def wob_h(u):
        t = (u + 16.0) * two_pi / 32.0
        return 0.80 * math.sin(t + 2.3) + 0.36 * math.sin(2.0 * t + 0.4)

    vbit_for = {1: 2, 2: 1, 4: 8, 8: 4}
    hbit_for = {1: 8, 2: 4, 4: 2, 8: 1}

    for mask in range(16):
        cnt = bin(mask).count("1")
        if cnt == 0:
            continue
        c = Canvas(32, 32)
        for y in range(32):
            for x in range(32):
                u = x + 0.5 - 16.0
                v = 16.0 - (y + 0.5)
                if u < 0:
                    qbit = 1 if v < 0 else 8
                else:
                    qbit = 2 if v < 0 else 4
                if not (mask & qbit):
                    continue
                adj_v = (mask & vbit_for[qbit]) != 0
                adj_h = (mask & hbit_for[qbit]) != 0
                in_v = 99.0 if adj_v else ((-u + wob_v(v)) if u < 0 else (u - wob_v(v)))
                in_h = 99.0 if adj_h else ((-v + wob_h(u)) if v < 0 else (v - wob_h(u)))
                if in_v < 0.0 or in_h < 0.0:
                    continue
                edge_d = min(in_v, in_h)
                if not adj_v and not adj_h:
                    # convex corner at the vertex: replace the sharp 90deg tip with a round arc
                    if in_v < R and in_h < R:
                        dv = R - in_v
                        dh = R - in_h
                        if dv * dv + dh * dh > R * R:
                            continue
                        edge_d = min(edge_d, R - math.hypot(dv, dh))
                elif cnt == 3:
                    # concave inner corner: carve a smooth round fillet around the empty quadrant
                    rad = math.hypot(u, v)
                    if rad < R:
                        continue
                    edge_d = min(edge_d, rad - R)
                if rim_fn is not None and edge_d < rim_w:
                    c.set(x, y, rim_fn(x, y))
                else:
                    c.set(x, y, fill_fn(x, y))
        c.blit(sheet, (mask % 4) * 32, (mask // 4) * 32)
    sheet.save_png(os.path.join(OUT_DIR, name))


def make_auto_sheets():
    db, dhi, dlo = hex_rgba("966e46"), hex_rgba("b08558"), hex_rgba("785534")
    make_autotile_sheet(
        "path_auto.png",
        lambda x, y: dhi if hhash(x, y, 77) > 0.78 else (dlo if hhash(x, y, 77) < 0.18 else db),
        lambda x, y: dlo if hhash(x, y, 51) > 0.35 else hex_rgba("63472b"),
        rim_w=2.6,
    )

    wb, whi, wlo = hex_rgba("3c84b4"), hex_rgba("8cd2f2"), hex_rgba("2b6894")
    sb, shi = hex_rgba("d9c58e"), hex_rgba("ead8a8")

    def water_px(x, y):
        if hhash(x // 2, y, 88) > 0.955:
            return whi if (x & 1) == 0 else wlo
        return wlo if hhash(x, y, 88) < 0.26 else wb

    def sand_rim(x, y):
        return shi if hhash(x, y, 33) > 0.62 else sb

    make_autotile_sheet("water_auto.png", water_px, sand_rim, rim_w=5.8)

    sh = Canvas(24, 16)
    sh.ellipse(12, 8, 9.5, 5.0, (20, 18, 32, 95))
    sh.ellipse(12, 8, 6.5, 3.2, (16, 14, 26, 130))
    sh.save_png(os.path.join(OUT_DIR, "shadow.png"))


if __name__ == "__main__":
    make_player_sheet()
    make_rot_sheet()
    make_trees_sheet()
    make_nature_sheet()
    make_camp_sheet()
    make_flame_sheet()
    make_crops_sheet()
    make_decor_sheet()
    make_tiles_sheet()
    make_auto_sheets()
    print("Generated pixel-art sheets in:", OUT_DIR)
