"""
Generates noise-free, painterly 2D pixel tiles (Concept 1 olive-sage & terracotta palette)
for Assets/Resources/Sprites/tiles.png, path_auto.png, water_auto.png, and shadow.png.
Preserves exact grid indices used by ChunkTerrain.cs and PixelSprites.cs.
"""
import math
import os
import struct
import zlib

OUT_DIR = os.path.join("Assets", "Resources", "Sprites")


def write_png(path, w, h, rows):
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        raw.extend(rows[y])
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)
    idat = zlib.compress(bytes(raw), 9)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", idat) + chunk(b"IEND", b""))


def make_canvas(w, h):
    return [bytearray(w * 4) for _ in range(h)]


def put(rows, x, y, c):
    r, g, b, a = c
    i = x * 4
    row = rows[y]
    row[i], row[i + 1], row[i + 2], row[i + 3] = r, g, b, a


def lerp_c(c1, c2, t):
    t = max(0.0, min(1.0, t))
    return (
        int(c1[0] + (c2[0] - c1[0]) * t + 0.5),
        int(c1[1] + (c2[1] - c1[1]) * t + 0.5),
        int(c1[2] + (c2[2] - c1[2]) * t + 0.5),
        int(c1[3] + (c2[3] - c1[3]) * t + 0.5),
    )


def hex_c(h, a=255):
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def tile_wave(x, y, size, phase=0.0):
    """Seamless periodic painterly wave in [0, 1] with ZERO salt-and-pepper noise."""
    u = 2.0 * math.pi * x / size
    v = 2.0 * math.pi * y / size
    w = (
        0.48 * math.sin(u + phase) * math.cos(v - phase * 0.7)
        + 0.30 * math.sin(2.0 * u - v + phase * 1.3)
        + 0.22 * math.cos(u + 2.0 * v + phase * 0.5)
    )
    return 0.5 + 0.5 * w


def build_tiles():
    """256x128 = 4x2 grid of 64x64 seamless grass variants + tilled soil + dirt/water."""
    S = 64
    W, H = S * 4, S * 2
    rows = make_canvas(W, H)

    # Row 0: 4 calm painterly biome grass tiles (clean meadow without polka-dot ovals)
    grass_palettes = [
        (hex_c("5a7e35"), hex_c("62873a"), hex_c("6d9241")),  # 0: Calm Konsept-1 meadow olive
        (hex_c("3e6034"), hex_c("45683a"), hex_c("4e7342")),  # 1: Pine grove moss
        (hex_c("62873a"), hex_c("6b9140"), hex_c("769d48")),  # 2: Wildflower warm sage
        (hex_c("5b743a"), hex_c("637d40"), hex_c("6d8848")),  # 3: Highland olive-stone
    ]
    for col, (dark, mid, light) in enumerate(grass_palettes):
        ox = col * S
        for y in range(S):
            for x in range(S):
                # Subtle horizontal meadow breeze bands (very gentle contrast so zero grid/spots)
                w = tile_wave(x * 0.5, y * 1.5, S, col * 1.9)
                if w < 0.16:
                    c = lerp_c(dark, mid, 0.55)
                elif w > 0.84:
                    c = lerp_c(mid, light, 0.55)
                else:
                    c = mid
                put(rows, ox + x, y, c)
        # Delicate 3px pixel grass blade tufts
        for tx, ty in [(9, 14), (42, 18), (24, 42), (51, 50), (16, 56)]:
            px, py = ox + (tx + col * 11) % (S - 8) + 4, (ty + col * 13) % (S - 8) + 4
            put(rows, px, py, dark)
            put(rows, px, py - 1, light)
            put(rows, px + 1, py - 1, light)
            put(rows, px - 1, py, mid)

    # Row 1 Col 0 & 1: Tilled Dry & Wet soil (clean warm furrows with rounded ends)
    for col, wet in [(0, False), (1, True)]:
        ox = col * S
        oy = S
        bg = hex_c("593a23") if not wet else hex_c("3b2314")
        ridge = hex_c("724c30") if not wet else hex_c("4c2e1b")
        groove = hex_c("422918") if not wet else hex_c("28150b")
        edge = hex_c("342113") if not wet else hex_c("1e1008")
        for y in range(S):
            for x in range(S):
                if x < 2 or x >= S - 2 or y < 2 or y >= S - 2:
                    put(rows, ox + x, oy + y, edge)
                    continue
                band = (y - 3) % 12
                if band < 3:
                    c = groove
                elif band < 7:
                    c = bg
                elif band < 10:
                    c = ridge
                else:
                    c = bg
                put(rows, ox + x, oy + y, c)

    # Row 1 Col 2: Calm warm terracotta path fill
    ox = 2 * S
    oy = S
    d_dark, d_mid, d_light = hex_c("845d3d"), hex_c("8d6442"), hex_c("966c48")
    for y in range(S):
        for x in range(S):
            w = tile_wave(x, y, S, 2.4)
            c = d_dark if w < 0.22 else d_mid if w < 0.78 else d_light
            put(rows, ox + x, oy + y, c)

    # Row 1 Col 3: Calm horizontal water ripples (no polka-dots!)
    ox = 3 * S
    oy = S
    w_dark, w_mid, w_light = hex_c("3b6f8f"), hex_c("42789a"), hex_c("4b85a8")
    for y in range(S):
        for x in range(S):
            u = 2.0 * math.pi * x / S
            v = 2.0 * math.pi * y / S
            w = 0.5 + 0.5 * (0.65 * math.sin(2.0 * v + math.cos(u) * 0.6) + 0.35 * math.cos(u + 3.0 * v))
            c = w_dark if w < 0.22 else w_mid if w < 0.80 else w_light
            put(rows, ox + x, oy + y, c)

    write_png(os.path.join(OUT_DIR, "tiles.png"), W, H, rows)


def mask_sdf(x, y, S, m):
    """
    Smooth dual-grid signed coverage in [-1, +1] (>0 inside mask) at 64x64 cell.
    Corners match CornerMask: SW=1 (x=0,y=S), SE=2 (x=S,y=S), NE=4 (x=S,y=0), NW=8 (x=0,y=0).
    Uses wide gentle curves & clean diagonals so diagonal paths look fluid, NOT bubbly Lego nubs!
    """
    u = (x + 0.5) / S  # 0..1 left->right
    v = (y + 0.5) / S  # 0..1 top->bottom (top=N=+Z, bottom=S=-Z in PNG)
    # Bilinear corner ownership field in [0,1] — super smooth organic contours!
    c_nw = 1.0 if (m & 8) else 0.0
    c_ne = 1.0 if (m & 4) else 0.0
    c_sw = 1.0 if (m & 1) else 0.0
    c_se = 1.0 if (m & 2) else 0.0
    top = c_nw * (1.0 - u) + c_ne * u
    bot = c_sw * (1.0 - u) + c_se * u
    field = top * (1.0 - v) + bot * v
    # Tiny organic wave along edges (symmetric on tile edges for seamless stitching!)
    edge_wobble = 0.045 * math.sin(u * math.pi * 4.0) * math.sin(v * math.pi * 4.0)
    return (field + edge_wobble) - 0.46


def build_dual_grid(filename, fill_pal, rim_outer, rim_inner, grass_edge, is_water=False):
    """256x256 = 4x4 grid of 64x64 Dual-Grid auto-tiles with calm surfaces & grass tufts."""
    S = 64
    W, H = S * 4, S * 4
    rows = make_canvas(W, H)
    f_dark, f_mid, f_light = fill_pal
    g_dark, g_light = grass_edge

    for m in range(16):
        if m == 0:
            continue
        col = m & 3
        row_i = m >> 2
        ox, oy = col * S, row_i * S
        for y in range(S):
            for x in range(S):
                d = mask_sdf(x, y, S, m)
                if d < -0.055:
                    continue
                if d < 0.0:
                    tuft = math.sin((x * 0.75 + y * 0.35)) + math.cos((x * 0.35 - y * 0.8))
                    if tuft > 0.35 and d > -0.038:
                        c = g_light if tuft > 0.95 else g_dark
                    else:
                        continue
                elif d < 0.035:
                    c = rim_outer
                elif d < 0.085:
                    c = rim_inner
                else:
                    if is_water:
                        u = 2.0 * math.pi * x / S
                        v = 2.0 * math.pi * y / S
                        w = 0.5 + 0.5 * (0.65 * math.sin(2.0 * v + math.cos(u) * 0.6) + 0.35 * math.cos(u + 3.0 * v))
                    else:
                        w = tile_wave(x, y, S, 1.1)
                    c = f_dark if w < 0.22 else f_mid if w < 0.80 else f_light
                put(rows, ox + x, oy + y, c)

    write_png(os.path.join(OUT_DIR, filename), W, H, rows)


def build_shadow():
    W, H = 32, 20
    rows = make_canvas(W, H)
    cx, cy = W * 0.5, H * 0.5
    for y in range(H):
        for x in range(W):
            dx = (x + 0.5 - cx) / (W * 0.46)
            dy = (y + 0.5 - cy) / (H * 0.44)
            d = dx * dx + dy * dy
            if d < 1.0:
                a = int(165 * (1.0 - d) ** 0.75)
                put(rows, x, y, (24, 20, 28, a))
    write_png(os.path.join(OUT_DIR, "shadow.png"), W, H, rows)


if __name__ == "__main__":
    build_tiles()
    build_dual_grid(
        "path_auto.png",
        fill_pal=(hex_c("845d3d"), hex_c("8d6442"), hex_c("966c48")),
        rim_outer=hex_c("4c331e"),
        rim_inner=hex_c("6d492d"),
        grass_edge=(hex_c("4c682b"), hex_c("65873b")),
        is_water=False,
    )
    build_dual_grid(
        "water_auto.png",
        fill_pal=(hex_c("3b6f8f"), hex_c("42789a"), hex_c("4b85a8")),
        rim_outer=hex_c("2a3922"),
        rim_inner=hex_c("4f6e33"),
        grass_edge=(hex_c("435e28"), hex_c("5f8037")),
        is_water=True,
    )
    build_shadow()
    print("Generated clean ground tiles + shadow in", OUT_DIR)
