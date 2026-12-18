"""Generates high-craft dark-outlined 2D Stardew-style pixel-art PNG sprite sheets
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


OUTLINE = hex_rgba("1b1828")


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
                    light = -dx * 0.45 - dy * 0.65 + (hval - 7.5) * 0.032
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


# ------------------------------------------------------------------ 1. PLAYER (4x2 of 48x48 -> 192x96)
def draw_player_frame(walk=0, swing=0, dash=False, hurt=False):
    c = Canvas(48, 48)
    bob = -1 if walk in (1, 2) else (1 if swing == 1 else 0)
    lean = 3 if dash else (1 if swing == 2 else 0)

    skin = hex_rgba("f6c89e")
    skin_s = hex_rgba("d99a6c")
    shirt = hex_rgba("d95344")
    shirt_s = hex_rgba("a6362c")
    over = hex_rgba("3c649c")
    over_l = hex_rgba("5688cc")
    over_s = hex_rgba("28446e")
    straw = hex_rgba("ecc352")
    straw_l = hex_rgba("fce27c")
    straw_s = hex_rgba("bc8a2c")
    band = hex_rgba("b84438")
    scarf = hex_rgba("f4e6c2")
    scarf_s = hex_rgba("cbb687")
    hair = hex_rgba("5a3b26")
    boot = hex_rgba("442b20")
    boot_l = hex_rgba("634132")
    eye = hex_rgba("1e1a2a")

    cx = 23 + lean
    l_off = -3 if walk == 1 else (2 if walk == 2 else 0)
    r_off = 2 if walk == 1 else (-3 if walk == 2 else 0)
    # legs & boots
    c.rect(cx - 5, 36 + l_off, 4, 6, over_s)
    c.rect(cx - 6, 40 + l_off, 5, 4, boot)
    c.rect(cx - 5, 40 + l_off, 3, 2, boot_l)
    c.rect(cx + 1, 36 + r_off, 4, 6, over)
    c.rect(cx + 1, 40 + r_off, 5, 4, boot)
    c.rect(cx + 2, 40 + r_off, 3, 2, boot_l)

    # torso & overalls
    by = 24 + bob
    c.rect(cx - 7, by, 14, 12, shirt)
    c.rect(cx - 7, by + 8, 14, 4, shirt_s)
    c.rect(cx - 6, by + 4, 12, 9, over)
    c.rect(cx - 4, by + 1, 8, 6, over_l)
    c.rect(cx - 4, by, 3, 4, over_s)
    c.rect(cx + 1, by, 3, 4, over_s)
    c.rect(cx - 6, by + 10, 12, 3, over_s)
    c.set(cx - 3, by + 4, straw_l)  # brass overall button
    c.set(cx + 2, by + 4, straw_l)

    # flowing scarf
    c.rect(cx - 7, by - 1, 14, 4, scarf)
    c.rect(cx - 7, by + 2, 14, 1, scarf_s)
    tail_x = cx - 12 if dash else cx - 10
    c.rect(tail_x, by, 5, 3, scarf)
    c.rect(tail_x - 3, by + 1, 4, 3, scarf_s)
    c.rect(tail_x - 4, by + 3, 3, 2, scarf)

    # back arm
    c.rect(cx - 10, by + 1, 3, 7, shirt_s)
    c.rect(cx - 10, by + 7, 3, 3, skin_s)

    # head & face
    hy = 12 + bob
    c.rect(cx - 6, hy, 12, 11, skin)
    c.rect(cx - 6, hy + 8, 12, 3, skin_s)
    c.rect(cx - 7, hy + 1, 3, 7, hair)
    c.rect(cx + 4, hy + 1, 2, 5, hair)
    c.rect(cx + 1, hy + 4, 2, 3, eye)
    c.rect(cx + 4, hy + 4, 2, 3, eye)
    c.set(cx + 1, hy + 4, (255, 255, 255, 255))
    c.set(cx + 3, hy + 8, skin_s)

    # straw hat (detailed woven crown & brim)
    c.ellipse(cx, hy + 1, 11.5, 3.0, straw_s)
    c.ellipse(cx, hy, 10.8, 2.4, straw)
    c.ellipse(cx - 1, hy - 4, 6.8, 4.2, straw)
    c.ellipse(cx - 2, hy - 5.5, 4.4, 2.5, straw_l)
    c.rect(cx - 7, hy - 2, 14, 2, band)

    # front arm & axe
    if swing == 1:
        c.rect(cx + 6, by - 3, 4, 5, shirt)
        c.rect(cx + 7, by - 6, 3, 4, skin)
        c.line(cx + 8, by - 5, cx + 15, by - 13, hex_rgba("8f5b34"))
        c.rect(cx + 13, by - 16, 6, 4, hex_rgba("dce6f0"))
        c.rect(cx + 16, by - 16, 3, 4, hex_rgba("f8fcff"))
    elif swing == 2:
        c.rect(cx + 7, by + 3, 6, 3, shirt)
        c.rect(cx + 12, by + 3, 3, 3, skin)
        c.line(cx + 13, by + 4, cx + 19, by + 9, hex_rgba("8f5b34"))
        c.rect(cx + 17, by + 7, 5, 5, hex_rgba("dce6f0"))
    else:
        c.rect(cx + 7, by + 2, 3, 7, shirt)
        c.rect(cx + 7, by + 8, 3, 3, skin)
        c.line(cx + 8, by + 9, cx + 14, by + 13, hex_rgba("8f5b34"))
        c.rect(cx + 13, by + 11, 4, 4, hex_rgba("cdd8e4"))

    if hurt:
        for i, p in enumerate(c.px):
            if p[3] > 0:
                c.px[i] = lerp_col(p, (255, 220, 210, p[3]), 0.55)

    c.outline()
    return c


def make_player_sheet():
    sheet = Canvas(192, 96)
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
        fr.blit(sheet, (idx % 4) * 48, (idx // 4) * 48)
    sheet.save_png(os.path.join(OUT_DIR, "player.png"))


# ------------------------------------------------------------------ 2. ROT CREATURES (4x1 of 48x48 -> 192x48)
def draw_rot_frame(phase=0, hurt=False):
    c = Canvas(48, 48)
    bob = -2 if phase == 1 else (1 if phase == 2 else 0)
    body_d = hex_rgba("3c2b56")
    body = hex_rgba("5c4480")
    body_l = hex_rgba("8367ad")
    rim = hex_rgba("4a8858")
    spore = hex_rgba("6ec864")
    eye_g = hex_rgba("9eff56")
    eye_c = hex_rgba("f0ffd0")
    mouth = hex_rgba("1d142b")

    cy = 27 + bob
    c.shaded_blob(24, cy, 12.5, 12.0, body, body_l, body_d, seed=phase)
    # ghostly ooze tendrils
    c.ellipse(14, cy + 10, 4.0, 3.2, body_d)
    c.ellipse(24, cy + 11, 4.5, 3.6, body)
    c.ellipse(34, cy + 10, 3.8, 3.0, body_d)
    # glowing spore wisps on crown
    c.shaded_blob(17, cy - 11, 3.5, 2.5, rim, spore, body_d, seed=1)
    c.shaded_blob(30, cy - 10, 3.0, 2.2, rim, spore, body_d, seed=2)
    c.ellipse(14, cy - 16, 1.5, 1.5, spore)
    c.ellipse(33, cy - 15, 1.2, 1.2, eye_g)
    # intense lime eyes with inner glow
    c.ellipse(17, cy - 3, 3.2, 3.0, eye_g)
    c.ellipse(17, cy - 3, 1.6, 1.5, eye_c)
    c.ellipse(30, cy - 3, 3.2, 3.0, eye_g)
    c.ellipse(30, cy - 3, 1.6, 1.5, eye_c)
    # jagged grin
    c.rect(19, cy + 4, 10, 3, mouth)
    c.set(21, cy + 4, eye_g)
    c.set(24, cy + 6, eye_g)
    c.set(27, cy + 4, eye_g)

    if hurt:
        for i, p in enumerate(c.px):
            if p[3] > 0:
                c.px[i] = lerp_col(p, (255, 255, 255, p[3]), 0.72)

    c.outline()
    return c


def make_rot_sheet():
    sheet = Canvas(192, 48)
    for i in range(4):
        draw_rot_frame(phase=i % 3, hurt=(i == 3)).blit(sheet, i * 48, 0)
    sheet.save_png(os.path.join(OUT_DIR, "rot.png"))


# ------------------------------------------------------------------ 3. TREES (4x1 of 64x80 -> 256x80)
def draw_oak(variant=0):
    c = Canvas(64, 80)
    trunk = hex_rgba("6f472c")
    trunk_d = hex_rgba("4a2e1b")
    trunk_l = hex_rgba("93613c")
    g_base = hex_rgba("3c7c3e") if variant == 0 else hex_rgba("468942")
    g_hi = hex_rgba("70b856") if variant == 0 else hex_rgba("7ec55f")
    g_top = hex_rgba("94d66e")
    g_lo = hex_rgba("24502b") if variant == 0 else hex_rgba("2b5a30")

    # gnarled roots & bark
    c.rect(27, 48, 10, 26, trunk)
    c.rect(33, 48, 4, 26, trunk_d)
    c.rect(28, 50, 3, 22, trunk_l)
    c.ellipse(25, 74, 4.5, 2.5, trunk_d)
    c.ellipse(39, 74, 4.5, 2.5, trunk_d)
    c.ellipse(32, 74, 5.5, 3.0, trunk)

    # deep multi-clustered leafy canopy
    c.shaded_blob(32, 40, 22, 16, g_lo, g_base, g_lo, seed=1 + variant)
    c.shaded_blob(18, 36, 13, 12, g_base, g_hi, g_lo, seed=12 + variant)
    c.shaded_blob(46, 37, 13, 12, g_base, g_hi, g_lo, seed=23 + variant)
    c.shaded_blob(32, 32, 18, 14, g_base, g_hi, g_lo, seed=34 + variant)
    c.shaded_blob(23, 22, 13, 11, g_base, g_hi, g_lo, seed=45 + variant)
    c.shaded_blob(40, 24, 12, 10, g_base, g_hi, g_lo, seed=56 + variant)
    c.shaded_blob(31, 16, 12, 9, g_hi, g_top, g_base, seed=67 + variant)
    c.outline()
    return c


def draw_pine(variant=0):
    c = Canvas(64, 80)
    trunk = hex_rgba("613e27")
    trunk_d = hex_rgba("3e2617")
    trunk_l = hex_rgba("825536")
    p_base = hex_rgba("2c6844") if variant == 0 else hex_rgba("34744c")
    p_hi = hex_rgba("529b5f") if variant == 0 else hex_rgba("5ea96a")
    p_lo = hex_rgba("1a402a") if variant == 0 else hex_rgba("204d34")

    c.rect(28, 58, 8, 17, trunk)
    c.rect(33, 58, 3, 17, trunk_d)
    c.rect(29, 59, 2, 14, trunk_l)
    c.ellipse(32, 75, 6.2, 2.4, trunk_d)

    tiers = [(54, 22.0, 11.5), (41, 18.0, 10.5), (28, 14.0, 9.5), (17, 9.5, 8.5), (9, 5.0, 5.5)]
    for idx, (ty, rx, ry) in enumerate(tiers):
        for y in range(int(ty - ry), int(ty + ry + 3)):
            t = max(0.0, (y - (ty - ry)) / (2.0 * ry))
            half_w = rx * (0.22 + 0.85 * t)
            for x in range(int(32 - half_w), int(32 + half_w + 1)):
                dx = (x - 32) / max(1.0, half_w)
                scallop = math.sin(dx * 8.5 + idx * 1.3) * 1.4
                if y <= ty + ry + scallop:
                    hv = ((x * 73856093) ^ (y * 19349663) ^ variant) & 7
                    if dx < -0.1 and t < 0.72 and hv > 1:
                        c.set(x, y, p_hi)
                    elif dx > 0.32 or t > 0.80:
                        c.set(x, y, p_lo)
                    else:
                        c.set(x, y, p_base)
    c.outline()
    return c


def make_trees_sheet():
    sheet = Canvas(256, 80)
    draw_oak(0).blit(sheet, 0, 0)
    draw_oak(1).blit(sheet, 64, 0)
    draw_pine(0).blit(sheet, 128, 0)
    draw_pine(1).blit(sheet, 192, 0)
    sheet.save_png(os.path.join(OUT_DIR, "trees.png"))


# ------------------------------------------------------------------ 4. NATURE (4x2 of 32x32)
def draw_bush(picked=False):
    c = Canvas(32, 32)
    b = hex_rgba("3c7b40")
    hi = hex_rgba("6ab454")
    lo = hex_rgba("245029")
    c.shaded_blob(16, 20, 11.2, 8.6, b, hi, lo, seed=3)
    c.shaded_blob(9, 21, 5.8, 5.5, b, hi, lo, seed=4)
    c.shaded_blob(23, 21, 5.8, 5.5, b, hi, lo, seed=5)
    c.shaded_blob(16, 13, 7.6, 5.8, b, hi, lo, seed=6)
    if not picked:
        for bx, by in ((10, 18), (15, 12), (21, 17), (13, 22), (20, 22)):
            c.rect(bx, by, 2, 2, hex_rgba("eb4b55"))
            c.set(bx, by, hex_rgba("ffadb2"))
    c.outline()
    return c


def draw_rock(variant=0):
    c = Canvas(32, 32)
    r_base = hex_rgba("7f8792")
    r_hi = hex_rgba("aeb8c4")
    r_lo = hex_rgba("535a64")
    moss = hex_rgba("529448")
    if variant == 0:
        c.shaded_blob(16, 21, 11.0, 7.5, r_base, r_hi, r_lo, seed=11)
        c.shaded_blob(12, 16, 6.8, 5.2, r_base, r_hi, r_lo, seed=12)
        c.shaded_blob(13, 12, 5.0, 2.2, moss, hex_rgba("78bf64"), hex_rgba("386b32"), seed=13)
    else:
        c.shaded_blob(13, 21, 9.0, 7.8, r_base, r_hi, r_lo, seed=14)
        c.shaded_blob(21, 22, 6.5, 5.2, r_base, r_hi, r_lo, seed=15)
        c.shaded_blob(12, 14, 4.2, 2.2, moss, hex_rgba("78bf64"), hex_rgba("386b32"), seed=16)
    c.outline()
    return c


def draw_stump():
    c = Canvas(32, 32)
    c.ellipse(16, 25, 7.8, 3.6, hex_rgba("5c3c24"))
    c.rect(11, 18, 10, 7, hex_rgba("6d472c"))
    c.rect(18, 18, 3, 7, hex_rgba("4d301c"))
    c.ellipse(16, 18, 5.5, 2.9, hex_rgba("cfa46c"))
    c.ellipse(16, 18, 3.2, 1.6, hex_rgba("b4844e"))
    c.outline()
    return c


def draw_pebbles():
    c = Canvas(32, 32)
    c.shaded_blob(12, 23, 3.8, 2.8, hex_rgba("828a94"), hex_rgba("adb6c2"), hex_rgba("575e68"), seed=21)
    c.shaded_blob(19, 24, 3.2, 2.4, hex_rgba("727982"), hex_rgba("9ba3ae"), hex_rgba("4d535c"), seed=22)
    c.shaded_blob(16, 21, 2.6, 2.0, hex_rgba("949ca6"), hex_rgba("bcc4ce"), hex_rgba("626872"), seed=23)
    c.outline()
    return c


def draw_reeds():
    c = Canvas(32, 32)
    st = hex_rgba("48843f")
    stl = hex_rgba("74ba5e")
    head = hex_rgba("7c4a2d")
    head_l = hex_rgba("a36a46")
    for sx, top in ((9, 10), (14, 7), (18, 12), (22, 9), (25, 14)):
        c.line(sx, 29, sx + (1 if sx < 16 else -1), top, st)
        c.set(sx, top + 6, stl)
        if sx in (9, 14, 22):
            c.rect(sx - 1, top, 3, 6, head)
            c.set(sx - 1, top, head_l)
    c.outline()
    return c


def draw_lily():
    c = Canvas(32, 32)
    pad = hex_rgba("489848")
    pad_l = hex_rgba("74c862")
    pad_d = hex_rgba("2c6832")
    c.ellipse(16, 20, 9.5, 5.5, pad)
    c.ellipse(13, 19, 5.5, 3.0, pad_l)
    c.ellipse(20, 21, 3.5, 2.2, pad_d)
    c.px[20 * 32 + 24] = (0, 0, 0, 0)
    c.px[20 * 32 + 25] = (0, 0, 0, 0)
    c.ellipse(15, 15, 3.5, 2.5, hex_rgba("f69ec4"))
    c.ellipse(15, 14, 2.0, 1.4, hex_rgba("ffd8ea"))
    c.set(15, 15, hex_rgba("ffe46e"))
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


# ------------------------------------------------------------------ 5. CAMP & STRUCTURES (4x2 of 64x64 -> 256x128)
def draw_tent():
    c = Canvas(64, 64)
    cl = hex_rgba("e2cfa6")
    cl_l = hex_rgba("f6ebd0")
    cl_s = hex_rgba("b69c72")
    dark = hex_rgba("291f30")
    wood = hex_rgba("784f30")
    rope = hex_rgba("8c7250")

    # wide cozy canvas tent with stitched shading & guy ropes
    for y in range(18, 55):
        t = (y - 18) / 36.0
        lx = int(24 - t * 18)
        rx = int(42 + t * 15)
        for x in range(lx, rx + 1):
            seam = (x + y) % 9 == 0
            if x < 31:
                c.set(x, y, cl if seam else (cl_l if t < 0.72 else cl))
            else:
                c.set(x, y, cl_s if seam or t > 0.42 else cl)
    # dark open front doorway + rolled flap highlights
    for y in range(30, 55):
        t = (y - 30) / 24.0
        hw = int(1 + t * 9.0)
        for x in range(23 - hw, 23 + hw + 1):
            c.set(x, y, dark)
    c.line(23, 30, 14, 54, cl_l)
    c.line(23, 30, 32, 54, cl_s)
    # ridge pole, posts & guy-ropes
    c.rect(23, 16, 20, 3, wood)
    c.rect(22, 16, 2, 39, wood)
    c.line(6, 54, 3, 57, rope)
    c.line(57, 54, 60, 57, rope)
    c.rect(2, 55, 2, 4, wood)
    c.rect(59, 55, 2, 4, wood)
    c.outline()
    return c


def draw_campfire_base():
    c = Canvas(64, 64)
    st = hex_rgba("828a94")
    st_l = hex_rgba("aeb6c2")
    st_d = hex_rgba("525964")
    log = hex_rgba("6e4429")
    ash = hex_rgba("342d3a")
    c.ellipse(32, 46, 15.0, 8.0, ash)
    c.line(21, 48, 43, 42, log)
    c.line(22, 41, 42, 49, log)
    ring = [(19, 46), (23, 40), (32, 38), (41, 40), (45, 46), (41, 51), (32, 53), (23, 51)]
    for rx, ry in ring:
        c.shaded_blob(rx, ry, 3.6, 2.8, st, st_l, st_d, seed=rx)
    c.outline()
    return c


def draw_workbench():
    c = Canvas(64, 64)
    w = hex_rgba("9b6639")
    wl = hex_rgba("c28752")
    wd = hex_rgba("663d1f")
    metal = hex_rgba("cad4de")
    c.rect(14, 37, 4, 19, wd)
    c.rect(46, 37, 4, 19, wd)
    c.rect(18, 40, 4, 14, w)
    c.rect(42, 40, 4, 14, w)
    # tabletop + plank grain
    c.rect(10, 26, 44, 12, w)
    c.rect(11, 26, 42, 5, wl)
    c.rect(10, 36, 44, 3, wd)
    c.line(12, 30, 52, 30, wd)
    # tool rack / hammer / saw / wood planks
    c.line(16, 30, 25, 22, wd)
    c.rect(23, 19, 7, 4, metal)
    c.rect(35, 23, 13, 6, hex_rgba("dfc28a"))
    c.line(36, 26, 47, 26, hex_rgba("b69358"))
    c.rect(49, 21, 3, 7, metal)  # chisel/saw blade
    c.outline()
    return c


def draw_crate():
    c = Canvas(64, 64)
    w = hex_rgba("9a6539")
    wl = hex_rgba("c08652")
    wd = hex_rgba("694022")
    c.rect(18, 28, 28, 25, w)
    c.rect(18, 25, 28, 7, wl)
    c.rect(21, 33, 22, 17, wd)
    c.rect(22, 34, 20, 15, w)
    c.line(22, 34, 41, 48, wd)
    c.line(22, 48, 41, 34, wd)
    c.outline()
    return c


def draw_lantern():
    c = Canvas(64, 64)
    wood = hex_rgba("694022")
    iron = hex_rgba("3c404c")
    glow = hex_rgba("ffe074")
    c.rect(30, 28, 4, 28, wood)
    c.rect(27, 54, 10, 4, iron)
    c.rect(26, 17, 12, 12, iron)
    c.rect(28, 19, 8, 8, glow)
    c.rect(24, 14, 16, 3, iron)
    c.rect(28, 11, 8, 3, iron)
    c.outline()
    return c


def draw_fence():
    c = Canvas(64, 64)
    w = hex_rgba("9b663a")
    wl = hex_rgba("c28752")
    wd = hex_rgba("683e20")
    for px in (10, 48):
        c.rect(px, 24, 6, 30, w)
        c.rect(px, 24, 6, 4, wl)
        c.rect(px + 4, 28, 2, 26, wd)
    c.rect(2, 31, 60, 5, wl)
    c.rect(2, 35, 60, 2, wd)
    c.rect(2, 42, 60, 5, w)
    c.rect(2, 46, 60, 2, wd)
    c.outline()
    return c


def draw_monolith(variant=0):
    c = Canvas(64, 64)
    st = hex_rgba("788088")
    stl = hex_rgba("9fa8b2")
    std = hex_rgba("525862")
    rune = hex_rgba("64efe4")
    c.ellipse(32, 56, 14, 5, std)
    for y in range(10, 56):
        hw = 10 - int((56 - y) * 0.09)
        for x in range(32 - hw, 32 + hw + 1):
            c.set(x, y, stl if x < 29 else (std if x > 36 else st))
    c.rect(29, 22, 6, 11, rune)
    c.rect(27, 26, 10, 3, rune)
    if variant == 1:
        c.rect(30, 37, 4, 6, rune)
    c.outline()
    return c


def make_camp_sheet():
    sheet = Canvas(256, 128)
    items = [
        draw_tent(), draw_campfire_base(), draw_workbench(), draw_crate(),
        draw_lantern(), draw_fence(), draw_monolith(0), draw_monolith(1),
    ]
    for i, it in enumerate(items):
        it.blit(sheet, (i % 4) * 64, (i // 4) * 64)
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


# ------------------------------------------------------------------ 7. CROPS (4x1 of 32x32 -> 128x32)
def make_crops_sheet():
    sheet = Canvas(128, 32)
    g = hex_rgba("4c9844")
    gl = hex_rgba("7cd05e")
    gd = hex_rgba("2c622b")
    pk = hex_rgba("ef7627")
    pkl = hex_rgba("ffb052")
    pkd = hex_rgba("b64918")
    for stage in range(4):
        c = Canvas(32, 32)
        if stage == 0:
            c.rect(15, 21, 2, 7, gd)
            c.ellipse(12, 20, 3.5, 2.0, gl)
            c.ellipse(19, 20, 3.5, 2.0, g)
        elif stage == 1:
            c.rect(15, 17, 2, 10, gd)
            c.ellipse(10, 20, 4.8, 3.0, g)
            c.ellipse(21, 19, 4.8, 3.0, gl)
            c.ellipse(16, 14, 4.2, 2.8, gl)
        elif stage == 2:
            c.ellipse(10, 23, 5.5, 3.2, gd)
            c.ellipse(22, 23, 5.5, 3.2, g)
            c.shaded_blob(16, 20, 5.5, 4.6, hex_rgba("94be46"), hex_rgba("c9e05e"), hex_rgba("5e842c"))
            c.rect(15, 13, 2, 4, gd)
        else:
            c.ellipse(7, 24, 5.0, 3.2, gd)
            c.ellipse(25, 24, 5.0, 3.2, g)
            c.shaded_blob(16, 20, 9.5, 7.8, pk, pkl, pkd, seed=9)
            c.line(13, 13, 13, 27, pkd)
            c.line(19, 13, 19, 27, pkd)
            c.rect(15, 9, 3, 5, hex_rgba("4a7432"))
        c.outline()
        c.blit(sheet, stage * 32, 0)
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
    for idx, cap in enumerate((hex_rgba("e24844"), hex_rgba("b67a44"))):
        c = Canvas(16, 16)
        c.rect(7, 9, 3, 5, hex_rgba("ebd9bc"))
        c.ellipse(8, 7, 4.5, 3.0, cap)
        if idx == 0:
            c.set(6, 6, hex_rgba("fff4df"))
            c.set(10, 7, hex_rgba("fff4df"))
        c.outline()
        c.blit(sheet, ((3 + idx) % 4) * 16, ((3 + idx) // 4) * 16)
    for idx in range(3):
        c = Canvas(16, 16)
        g = hex_rgba("468c40")
        gl = hex_rgba("74c05a")
        c.line(6, 13, 4, 8 - idx, g)
        c.line(8, 13, 8, 6, gl)
        c.line(10, 13, 12, 8, g)
        c.outline()
        c.blit(sheet, ((5 + idx) % 4) * 16, ((5 + idx) // 4) * 16)
    sheet.save_png(os.path.join(OUT_DIR, "decor.png"))


# ------------------------------------------------------------------ 9. GROUND TILES (4x2 of 32x32)
def make_tiles_sheet():
    sheet = Canvas(128, 64)
    grass_pal = [
        (hex_rgba("4a883f"), hex_rgba("589a4a"), hex_rgba("3b7333")),
        (hex_rgba("37693a"), hex_rgba("447c45"), hex_rgba("2b562f")),
        (hex_rgba("579846"), hex_rgba("68aa52"), hex_rgba("46823a")),
        (hex_rgba("606b54"), hex_rgba("727e64"), hex_rgba("4e5845")),
    ]
    for idx, (base, hi, lo) in enumerate(grass_pal):
        c = Canvas(32, 32)
        for y in range(32):
            for x in range(32):
                r = hhash(x, y, idx + 1)
                col = hi if r > 0.78 else (lo if r < 0.2 else base)
                c.set(x, y, col)
        # soft painterly moss/blade clusters
        for k in range(14):
            gx = int(hhash(k, idx, 91) * 26) + 3
            gy = int(hhash(k, idx, 92) * 26) + 3
            c.set(gx, gy, hi)
            c.set(gx + 1, gy, hi)
            c.set(gx, gy + 1, lo)
        c.blit(sheet, idx * 32, 0)

    for idx, (bg, furrow, hi) in enumerate((
        (hex_rgba("8f633a"), hex_rgba("6b4626"), hex_rgba("a6784b")),
        (hex_rgba("543624"), hex_rgba("392216"), hex_rgba("6b4630")),
    )):
        c = Canvas(32, 32)
        for y in range(32):
            for x in range(32):
                if 1 <= x <= 30 and 1 <= y <= 30:
                    row = (y % 6) in (0, 1)
                    col = furrow if row else (hi if hhash(x, y, idx + 20) > 0.72 else bg)
                    c.set(x, y, col)
        c.blit(sheet, idx * 32, 32)

    c = Canvas(32, 32)
    db, dhi, dlo = hex_rgba("966e46"), hex_rgba("ad8256"), hex_rgba("7b5836")
    for y in range(32):
        for x in range(32):
            r = hhash(x, y, 77)
            c.set(x, y, dhi if r > 0.8 else (dlo if r < 0.18 else db))
    c.blit(sheet, 64, 32)

    c = Canvas(32, 32)
    wb, whi, wlo = hex_rgba("367aa8"), hex_rgba("7ec4ea"), hex_rgba("265f88")
    for y in range(32):
        for x in range(32):
            r = hhash(x, y, 88)
            c.set(x, y, wlo if r < 0.25 else wb)
    for rx, ry in ((4, 7), (18, 12), (9, 22), (21, 27)):
        c.line(rx, ry, rx + 5, ry, whi)
    c.blit(sheet, 96, 32)
    sheet.save_png(os.path.join(OUT_DIR, "tiles.png"))


# ------------------------------------------------------------------ 10. DUAL-GRID AUTOTILES WITH GRASS OVERHANGS
def make_autotile_sheet(name, fill_fn, rim_fn=None, rim_w=3.2):
    sheet = Canvas(128, 128)
    R = 7.4
    two_pi = math.pi * 2.0

    def wob_v(v):
        t = (v + 16.0) * two_pi / 32.0
        return 0.90 * math.sin(t + 0.7) + 0.42 * math.sin(2.0 * t + 2.1)

    def wob_h(u):
        t = (u + 16.0) * two_pi / 32.0
        return 0.90 * math.sin(t + 2.3) + 0.42 * math.sin(2.0 * t + 0.4)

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
                qbit = (1 if v < 0 else 8) if u < 0 else (2 if v < 0 else 4)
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
                    if in_v < R and in_h < R:
                        dv, dh = R - in_v, R - in_h
                        if dv * dv + dh * dh > R * R:
                            continue
                        edge_d = min(edge_d, R - math.hypot(dv, dh))
                elif cnt == 3:
                    rad = math.hypot(u, v)
                    if rad < R:
                        continue
                    edge_d = min(edge_d, rad - R)
                if rim_fn is not None and edge_d < rim_w:
                    c.set(x, y, rim_fn(x, y, edge_d))
                else:
                    c.set(x, y, fill_fn(x, y))
        c.blit(sheet, (mask % 4) * 32, (mask // 4) * 32)
    sheet.save_png(os.path.join(OUT_DIR, name))


def make_auto_sheets():
    db, dhi, dlo = hex_rgba("936a43"), hex_rgba("ae8156"), hex_rgba("74502f")
    peb = hex_rgba("bba588")
    grass_tuft = hex_rgba("3c7634")
    grass_hi = hex_rgba("5ea24a")

    def path_px(x, y):
        r = hhash(x, y, 77)
        if r > 0.986:
            return peb
        return dhi if r > 0.78 else (dlo if r < 0.18 else db)

    def path_rim(x, y, d):
        # Grass-blade overhangs poking onto the path edge!
        if d < 1.35 and hhash(x, y // 2, 13) > 0.42:
            return grass_hi if (x + y) % 3 == 0 else grass_tuft
        return dlo if hhash(x, y, 51) > 0.35 else hex_rgba("5c4026")

    make_autotile_sheet("path_auto.png", path_px, path_rim, rim_w=2.5)

    wb, whi, wlo = hex_rgba("387bab"), hex_rgba("8cd2f4"), hex_rgba("28608a")
    bank_d, bank_g, bank_gl = hex_rgba("34482e"), hex_rgba("486e3c"), hex_rgba("68964e")

    def water_px(x, y):
        if hhash(x // 2, y, 88) > 0.955:
            return whi if (x & 1) == 0 else wlo
        return wlo if hhash(x, y, 88) < 0.28 else wb

    def water_rim(x, y, d):
        if d < 1.55:
            return bank_gl if hhash(x, y, 31) > 0.55 else bank_g
        if d < 2.6:
            return bank_d
        return hex_rgba("275578")

    make_autotile_sheet("water_auto.png", water_px, water_rim, rim_w=3.8)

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
    print("Generated upgraded pixel-art sheets in:", OUT_DIR)
