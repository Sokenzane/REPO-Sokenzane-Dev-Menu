"""Sokenzane mod icons: one shared art direction.

Shared system (every icon):
  - 256x256, warm near-black ground (#141118) lit from above by the mod's accent.
  - Thick accent frame (rounded square) with its bottom-right corner cut off and
    hazard tape behind the cut: the family mark, a nod to R.E.P.O. extraction zones.
  - An (S) stamp on the cut corner: Sokenzane's mark.
  - One chunky pictogram, sticker style: dark ink outline, flat accent fill,
    one darker shade, cream highlights. Same stroke weight everywhere.
Per mod: only the accent colour and the pictogram change.
Run: python3 icons.py <outdir>
"""
import sys, os
import cairosvg

INK = "#120f15"
CREAM = "#f3e7cc"
BG = "#141118"
OUT = 9  # outline width

MODS = {
    "TaxmanContracts": ("#f4b52c", "#b8791a"),
    "CursedValuables": ("#a564ff", "#6a34b8"),
    "BlackMarket":     ("#ec4a3c", "#9c2a22"),
    "DevHub":          ("#38c9e0", "#1f8496"),
}


def badge(acc, cx=218, cy=218):
    """The (S) stamp: Sokenzane's mark, sitting on the cut corner."""
    S = "M9 -12 H-5 L-9 -8 V-4 L-5 0 H5 L9 4 V8 L5 12 H-9"
    return f'''<g transform="translate({cx} {cy})">
  <circle r="25" fill="{INK}" stroke="{acc}" stroke-width="5"/>
  <path d="{S}" fill="none" stroke="{CREAM}" stroke-width="6.5" stroke-linejoin="miter" stroke-linecap="square"/>
</g>'''


def frame(acc, dark, body):
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">
<defs>
  <radialGradient id="lit" cx="128" cy="40" r="210" gradientUnits="userSpaceOnUse">
    <stop offset="0" stop-color="{acc}" stop-opacity="0.30"/>
    <stop offset="0.55" stop-color="{acc}" stop-opacity="0.06"/>
    <stop offset="1" stop-color="{acc}" stop-opacity="0"/>
  </radialGradient>
  <pattern id="tape" width="16" height="16" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
    <rect width="16" height="16" fill="{acc}"/><rect width="8" height="16" fill="{INK}"/>
  </pattern>
  </defs>
<rect width="256" height="256" fill="{BG}"/>
<rect width="256" height="256" fill="url(#lit)"/>
<polygon points="256,188 256,256 188,256" fill="url(#tape)"/>
<g stroke-linejoin="round" stroke-linecap="round">{body}</g>
<path d="M38 12 H218 Q244 12 244 38 V190 L190 244 H38 Q12 244 12 218 V38 Q12 12 38 12 Z" fill="none" stroke="{acc}" stroke-width="10" stroke-linejoin="round"/>
{badge(acc)}
</svg>'''


def taxman(a, d):
    # Contract sheet, slightly tilted, with a big gold coin seal.
    return f'''
<g transform="rotate(-7 118 120)">
  <path d="M62 46 H150 L182 78 V200 H62 Z" fill="{CREAM}" stroke="{INK}" stroke-width="{OUT}"/>
  <path d="M150 46 V78 H182" fill="#d6c6a2" stroke="{INK}" stroke-width="{OUT}"/>
  <g stroke="#8a7a62" stroke-width="9">
    <line x1="82" y1="96" x2="160" y2="96"/>
    <line x1="82" y1="120" x2="160" y2="120"/>
    <line x1="82" y1="144" x2="128" y2="144"/>
  </g>
  <rect x="80" y="160" width="24" height="24" rx="4" fill="{CREAM}" stroke="{INK}" stroke-width="6"/>
  <path d="M85 171 L91 178 L102 162" fill="none" stroke="{d}" stroke-width="7"/>
</g>
<g transform="translate(-6 -6)">
<circle cx="168" cy="166" r="46" fill="{a}" stroke="{INK}" stroke-width="{OUT}"/>
<circle cx="168" cy="166" r="33" fill="none" stroke="{d}" stroke-width="6"/>
<path d="M181 149 Q168 140 157 148 Q149 156 160 163 L176 169 Q188 175 179 184 Q168 192 154 183"
      fill="none" stroke="{INK}" stroke-width="9"/>
<line x1="168" y1="136" x2="168" y2="196" stroke="{INK}" stroke-width="8"/>
<path d="M140 140 Q146 132 156 130" fill="none" stroke="{CREAM}" stroke-width="6" opacity="0.8"/>
</g>
'''


def cursed(a, d):
    # A faceted crystal skull (a valuable) with glowing sockets, a crack and cursed wisps.
    return f'''
<g fill="none" stroke="{a}" stroke-width="6" opacity="0.7">
  <path d="M86 64 Q76 54 84 46 Q92 38 84 30"/>
  <path d="M170 64 Q180 54 172 46 Q164 38 172 30"/>
</g>
<path d="M128 46 Q182 46 192 98 Q198 132 176 150 L170 176 Q168 190 154 192 H102 Q88 190 86 176 L80 150 Q58 132 64 98 Q74 46 128 46 Z"
      fill="{a}" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M128 46 Q182 46 192 98 Q198 132 176 150 L170 176 Q168 190 154 192 H132 L150 150 L170 110 Z" fill="{d}"/>
<path d="M128 46 L104 86 L70 96 M104 86 L128 110 L150 82 L128 46 M150 82 L190 96 M128 110 L128 132"
      fill="none" stroke="#c9a2ff" stroke-width="3" opacity="0.8"/>
<path d="M90 70 Q100 58 114 54" fill="none" stroke="{CREAM}" stroke-width="6" opacity="0.85"/>
<path d="M128 46 Q182 46 192 98 Q198 132 176 150 L170 176 Q168 190 154 192 H102 Q88 190 86 176 L80 150 Q58 132 64 98 Q74 46 128 46 Z"
      fill="none" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M84 118 Q88 102 104 102 Q120 104 120 120 Q118 136 102 136 Q86 134 84 118 Z" fill="{INK}"/>
<path d="M172 118 Q168 102 152 102 Q136 104 136 120 Q138 136 154 136 Q170 134 172 118 Z" fill="{INK}"/>
<circle cx="103" cy="119" r="6" fill="{CREAM}"/>
<circle cx="153" cy="119" r="6" fill="{CREAM}"/>
<path d="M128 138 L120 156 H136 Z" fill="{INK}"/>
<g stroke="{INK}" stroke-width="5">
  <line x1="100" y1="168" x2="156" y2="168"/>
  <line x1="110" y1="160" x2="110" y2="190"/>
  <line x1="128" y1="160" x2="128" y2="190"/>
  <line x1="146" y1="160" x2="146" y2="190"/>
</g>
<path d="M160 52 L150 70 L162 78 L148 96" fill="none" stroke="{INK}" stroke-width="5"/>
'''


def blackmarket(a, d):
    # Hooded vendor, two glowing eyes, holding out a coin.
    return f'''
<path d="M128 32 Q94 58 84 104 Q76 150 60 216 H190 Q176 150 172 104 Q162 58 128 32 Z"
      fill="#3b3144" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M128 32 Q162 58 172 104 Q176 150 190 216 H168 Q160 150 156 108 Q148 66 128 32 Z" fill="{a}" opacity="0.75"/>
<path d="M128 32 Q94 58 84 104 Q76 150 60 216" fill="none" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M128 32 Q162 58 172 104 Q176 150 190 216" fill="none" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M128 68 Q102 76 98 110 Q100 140 128 146 Q156 140 158 110 Q154 76 128 68 Z" fill="{INK}"/>
<g fill="{a}">
  <ellipse cx="114" cy="110" rx="10" ry="6.5"/>
  <ellipse cx="142" cy="110" rx="10" ry="6.5"/>
</g>
<g fill="{CREAM}">
  <ellipse cx="115" cy="109" rx="4" ry="2.6"/>
  <ellipse cx="143" cy="109" rx="4" ry="2.6"/>
</g>
<path d="M92 204 Q96 176 128 172 Q160 176 164 204" fill="#cdb894" stroke="{INK}" stroke-width="7"/>
<circle cx="128" cy="176" r="24" fill="{a}" stroke="{INK}" stroke-width="7"/>
<circle cx="128" cy="176" r="13" fill="none" stroke="{d}" stroke-width="5"/>
<path d="M112 164 Q116 157 124 155" fill="none" stroke="{CREAM}" stroke-width="4" opacity="0.85"/>
'''


def devhub(a, d):
    # A chunky F9 keycap wired to three nodes in the other mods' colours.
    t, c, b = MODS["TaxmanContracts"][0], MODS["CursedValuables"][0], MODS["BlackMarket"][0]
    return f'''
<g stroke="{INK}" stroke-width="9">
  <line x1="128" y1="128" x2="62" y2="62"/>
  <line x1="128" y1="128" x2="194" y2="62"/>
  <line x1="128" y1="128" x2="62" y2="194"/>
</g>
<g stroke="{a}" stroke-width="4">
  <line x1="128" y1="128" x2="62" y2="62"/>
  <line x1="128" y1="128" x2="194" y2="62"/>
  <line x1="128" y1="128" x2="62" y2="194"/>
</g>
<rect x="44" y="44" width="36" height="36" rx="8" fill="{t}" stroke="{INK}" stroke-width="7"/>
<rect x="176" y="44" width="36" height="36" rx="8" fill="{c}" stroke="{INK}" stroke-width="7"/>
<rect x="44" y="176" width="36" height="36" rx="8" fill="{b}" stroke="{INK}" stroke-width="7"/>
<rect x="84" y="90" width="92" height="92" rx="16" fill="{d}" stroke="{INK}" stroke-width="{OUT}"/>
<rect x="92" y="94" width="76" height="70" rx="11" fill="{a}"/>
<path d="M100 104 Q100 100 104 100 H132" fill="none" stroke="{CREAM}" stroke-width="5" opacity="0.8"/>
<text x="130" y="146" text-anchor="middle" font-family="DejaVu Sans" font-weight="bold"
      font-size="40" fill="{INK}" stroke="none" letter-spacing="-1">F9</text>
'''


DRAW = {"TaxmanContracts": taxman, "CursedValuables": cursed,
        "BlackMarket": blackmarket, "DevHub": devhub}

if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name, (a, d) in MODS.items():
        svg = frame(a, d, DRAW[name](a, d))
        open(os.path.join(out, name + ".svg"), "w").write(svg)
        cairosvg.svg2png(bytestring=svg.encode(), write_to=os.path.join(out, name + ".png"),
                         output_width=256, output_height=256)
