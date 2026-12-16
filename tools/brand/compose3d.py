"""Downscale 3D renders to 256 and add the (S) stamp. Usage: compose3d.py <icons_dir> <render_dir> <outdir>"""
import sys, os, io
sys.path.insert(0, sys.argv[1])
import cairosvg
from PIL import Image
from icons import badge, MODS
rd, out = sys.argv[2], sys.argv[3]
os.makedirs(out, exist_ok=True)
for name, (acc, _) in MODS.items():
    im = Image.open(os.path.join(rd, name + "-raw.png")).convert("RGBA").resize((256, 256), Image.LANCZOS)
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256">{badge(acc, 226, 226)}</svg>'
    st = Image.open(io.BytesIO(cairosvg.svg2png(bytestring=svg.encode()))).convert("RGBA")
    Image.alpha_composite(im, st).convert("RGB").save(os.path.join(out, name + ".png"))
