"""Sokenzane mod icons, pixel-art style (option B).

Same system as icons.py, on a 32x32 grid scaled x8 (nearest neighbour) to 256x256:
dithered dark ground lit from above, accent frame with the bottom-right corner cut,
hazard tape behind the cut, (S) stamp on the cut, one pictogram with a 1px ink outline.
Run: python3 pixel.py <outdir>
"""
import sys, os
from PIL import Image, ImageDraw

N = 32
INK = (18, 15, 21, 255)
BG = (20, 17, 24, 255)
CREAM = (243, 231, 204, 255)
PAPER2 = (214, 198, 162, 255)
GREY = (138, 122, 98, 255)
CLEAR = (0, 0, 0, 0)

MODS = {
    "TaxmanContracts": ((244, 181, 44), (184, 121, 26), (255, 222, 130)),
    "CursedValuables": ((165, 100, 255), (106, 52, 184), (204, 168, 255)),
    "BlackMarket":     ((236, 74, 60), (156, 42, 34), (255, 150, 130)),
    "DevHub":          ((56, 201, 224), (31, 132, 150), (160, 236, 246)),
}
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def rgba(c):
    return tuple(c) + (255,) if len(c) == 3 else c


def mix(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)


def layer():
    im = Image.new("RGBA", (N, N), CLEAR)
    return im, ImageDraw.Draw(im)


def outlined(im):
    """Add a 1px ink outline around every opaque pixel (4-neighbours)."""
    px = im.load()
    out = im.copy()
    po = out.load()
    for y in range(N):
        for x in range(N):
            if px[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < N and 0 <= ny < N and px[nx, ny][3]:
                    po[x, y] = INK
                    break
    return out


def put(im, pts, col):
    px = im.load()
    for x, y in pts:
        px[x, y] = rgba(col)


def glyph(im, x0, y0, rows, col):
    """rows: list of strings, '#' = pixel."""
    put(im, [(x0 + x, y0 + y) for y, r in enumerate(rows) for x, ch in enumerate(r) if ch == "#"], col)


def inside_frame(x, y):
    return 2 <= x <= 29 and 2 <= y <= 29 and x + y <= 51


def base(acc):
    im = Image.new("RGBA", (N, N), BG)
    px = im.load()
    # banded light from the top, one dithered row between bands
    bands = [mix(BG, acc, 0.15), mix(BG, acc, 0.09), mix(BG, acc, 0.04)]
    for y in range(N):
        for x in range(N):
            if not inside_frame(x, y):
                continue
            i = (y - 2) // 5
            if i < len(bands):
                col = bands[i]
                if (y - 2) % 5 == 4 and (x + y) % 2 == 0:
                    col = bands[i + 1] if i + 1 < len(bands) else BG
                px[x, y] = col
    # hazard tape outside the cut
    for y in range(N):
        for x in range(N):
            if x + y >= 54:
                px[x, y] = rgba(acc) if ((x + y) // 2) % 2 == 0 else INK
    # frame: 2px, rounded corners, cut bottom-right
    for y in range(N):
        for x in range(N):
            ring = (1 <= x <= 30 and 1 <= y <= 30) and not inside_frame(x, y)
            ring = ring and x + y <= 53
            corner = (x, y) in {(1, 1), (30, 1), (1, 30)}
            if ring and not corner:
                px[x, y] = rgba(acc)
    for x, y in ((2, 2), (29, 2), (2, 29)):
        px[x, y] = rgba(acc)
    return im


def stamp(im, acc):
    """(S) badge on the cut corner, 9x9 centred on (25,25)."""
    d = ImageDraw.Draw(im)
    d.ellipse((21, 21, 29, 29), fill=rgba(acc))
    d.ellipse((22, 22, 28, 28), fill=INK)
    glyph(im, 24, 23, [".##", "#..", ".#.", "..#", "##."], CREAM)


def taxman(acc, dk, lt):
    a, d = layer()
    d.polygon([(5, 5), (15, 5), (19, 9), (19, 24), (5, 24)], fill=CREAM)
    d.polygon([(15, 5), (19, 9), (15, 9)], fill=PAPER2)
    for yy in (11, 14):
        d.line([(8, yy), (16, yy)], fill=GREY)
    d.line([(8, 17), (11, 17)], fill=GREY)
    d.rectangle((8, 19, 10, 21), outline=INK)
    put(a, [(9, 20)], dk)
    paper = outlined(a)
    b, d = layer()
    px = b.load()
    for y in range(N):
        for x in range(N):
            if (x - 17) ** 2 + (y - 17) ** 2 <= 6.3 ** 2:
                px[x, y] = rgba(acc)
    for y in range(N):
        for x in range(N):
            if px[x, y][3] and (x - 17) + (y - 17) >= 6:
                px[x, y] = rgba(dk)
    glyph(b, 15, 14, ["..#..", ".####", "#.#..", ".###.", "..#.#", "####.", "..#.."], INK)
    put(b, [(14, 12), (13, 13), (12, 14)], lt)
    coin = outlined(b)
    return Image.alpha_composite(paper, coin)


def cursed(acc, dk, lt):
    a, d = layer()
    d.ellipse((7, 5, 23, 19), fill=rgba(acc))
    d.rectangle((10, 16, 20, 23), fill=rgba(acc))
    # shade the right side
    px = a.load()
    for y in range(N):
        for x in range(N):
            if px[x, y][3] and x >= 19 - (y > 16) * 2:
                px[x, y] = rgba(dk)
    put(a, [(10, 7), (11, 6), (12, 6), (9, 8), (9, 9)], CREAM)
    put(a, [(13, 9), (14, 10), (15, 11), (17, 10), (18, 9), (12, 14)], lt)
    # sockets
    d.rectangle((10, 11, 13, 14), fill=INK)
    d.rectangle((17, 11, 20, 14), fill=INK)
    put(a, [(11, 12), (18, 12)], CREAM)
    # nose, teeth
    put(a, [(15, 15), (15, 16), (14, 16), (16, 16)], INK)
    d.line([(11, 19), (19, 19)], fill=INK)
    for x in (12, 15, 18):
        d.line([(x, 20), (x, 23)], fill=INK)
    # crack
    put(a, [(19, 6), (18, 7), (19, 8), (18, 9)], INK)
    sk = outlined(a)
    # wisps
    put(sk, [(8, 4), (7, 3), (8, 2), (22, 4), (23, 3), (22, 2)], acc)
    return sk


def blackmarket(acc, dk, lt):
    a, d = layer()
    d.polygon([(15, 3), (10, 9), (8, 17), (6, 26), (24, 26), (22, 17), (20, 9)], fill=(59, 49, 68, 255))
    px = a.load()
    for y in range(N):  # rim light on the right edge
        row = [x for x in range(N) if px[x, y][3]]
        if row:
            for x in row[-2:]:
                px[x, y] = rgba(acc) if x == row[-1] else rgba(dk)
    d.ellipse((11, 8, 19, 16), fill=INK)
    put(a, [(12, 12), (13, 12), (16, 12), (17, 12)], acc)
    put(a, [(13, 11), (17, 11)], lt)
    hood = outlined(a)
    b, d = layer()
    d.rectangle((10, 22, 20, 24), fill=PAPER2)
    d.ellipse((12, 17, 18, 23), fill=rgba(acc))
    put(b, [(14, 19), (15, 19), (16, 19), (14, 20), (16, 20), (14, 21), (15, 21), (16, 21)], dk)
    put(b, [(13, 18)], lt)
    hands = outlined(b)
    return Image.alpha_composite(hood, hands)


def devhub(acc, dk, lt):
    t, c, b = (MODS[k][0] for k in ("TaxmanContracts", "CursedValuables", "BlackMarket"))
    im, d = layer()
    for (x0, y0) in ((8, 8), (23, 8), (8, 23)):
        d.line([(15, 15), (x0, y0)], fill=rgba(acc), width=1)
    lines = outlined(im)
    n, d = layer()
    for (x0, y0), col in (((4, 4), t), ((23, 4), c), ((4, 23), b)):
        d.rectangle((x0, y0, x0 + 4, y0 + 4), fill=rgba(col))
        put(n, [(x0, y0)], CREAM)
    nodes = outlined(n)
    k, d = layer()
    d.rectangle((11, 11, 20, 20), fill=rgba(dk))
    d.rectangle((11, 11, 20, 18), fill=rgba(acc))
    d.line([(12, 12), (14, 12)], fill=rgba(lt))
    glyph(k, 12, 13, ["###", "#..", "##.", "#..", "#.."], INK)
    glyph(k, 17, 13, ["###", "#.#", "###", "..#", "###"], INK)
    key = outlined(k)
    return Image.alpha_composite(Image.alpha_composite(lines, nodes), key)


DRAW = {"TaxmanContracts": taxman, "CursedValuables": cursed,
        "BlackMarket": blackmarket, "DevHub": devhub}

if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name, (acc, dk, lt) in MODS.items():
        im = base(acc)
        im = Image.alpha_composite(im, DRAW[name](acc, dk, lt))
        stamp(im, acc)
        im.save(os.path.join(out, name + "-32.png"))
        im.resize((256, 256), Image.NEAREST).save(os.path.join(out, name + ".png"))
