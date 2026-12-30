#!/usr/bin/env python3
"""Renders a city file (docs/city-files.md) to an SVG picture you can open in a browser.

Standard library only. It does not check the file (use `dotnet run --project tools/CityFile -- validate <file>` for that);
it draws what is there: sea (the coast is the sea's edge), districts coloured by type with their short names at the label
point, cliffs, the river, walls, gates and markers, and a legend of the types in use.

Run from anywhere:
    python3 docs/mockups/city_preview.py <city.json> [out.svg]
The default output is the input name with ".svg" instead of ".json", next to it. Then open the .svg in a browser
(for example: xdg-open out.svg).

Options:  --no-labels   leave the district names out
"""
import html
import json
import os
import sys

# One colour per district type (game/data/district_types.json). A type not listed gets grey.
COLORS = {
    "Academy": "#a0c0e0", "Civic": "#c0c0d0", "Coast": "#b9c9c0", "Craft": "#c8a98a", "Docks": "#9fb4c4",
    "Gate": "#c9b27c", "Inns": "#d0b090", "BlackMarket": "#b89868", "Market": "#e0c070", "Military": "#b89aa0", "Museum": "#d8b0b0",
    "Noble": "#c8a8d8", "Park": "#a8c890", "Residential": "#d8cfb8", "Slums": "#9c8f86", "Temple": "#e8e0a0",
    "Warehouses": "#b0a58f",
}
UNKNOWN = "#dddddd"
SEA = "#6f9bb8"
GROUND = "#c9d1a0"       # open ground: land outside the districts (outside the wall), where there is no sea


def pts(points):
    return " ".join(f"{x:g},{y:g}" for x, y in points)


def render(city, labels=True):
    w, h = float(city["width"]), float(city["height"])
    unit = max(w, h) / 1000.0          # stroke and text sizes scale with the map so small and large maps both look right
    legend_w = 190 * unit
    out = [
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w + legend_w:g} {h:g}" width="{(w + legend_w) / unit * 0.9:g}" '
        f'height="{h / unit * 0.9:g}" font-family="sans-serif">',
        f"<title>{html.escape(str(city.get('name', 'City')))}</title>",
        f'<rect x="0" y="0" width="{w:g}" height="{h:g}" fill="{GROUND}"/>',   # open ground shows wherever no district or sea is drawn
        f'<rect x="{w:g}" y="0" width="{legend_w:g}" height="{h:g}" fill="#f4efe4"/>',
    ]
    for ring in city.get("sea", []):
        out.append(f'<polygon points="{pts(ring)}" fill="{SEA}" stroke="#35607f" stroke-width="{2 * unit:g}"/>')
    types = []
    for d in city.get("districts", []):
        t = d.get("type", "?")
        if t not in types:
            types.append(t)
        out.append(f'<polygon points="{pts(d["polygon"])}" fill="{COLORS.get(t, UNKNOWN)}" stroke="#333" '
                   f'stroke-width="{1.5 * unit:g}" stroke-linejoin="round"><title>{html.escape(d.get("name", d.get("id", "")))} '
                   f'({html.escape(t)})</title></polygon>')
    for c in city.get("cliffs", []):
        out.append(f'<polyline points="{pts(c)}" fill="none" stroke="#552" stroke-width="{4 * unit:g}" stroke-linecap="round"/>')
    river = city.get("river")
    if river and river.get("points"):
        out.append(f'<polyline points="{pts(river["points"])}" fill="none" stroke="#2a6fd0" stroke-opacity=".8" '
                   f'stroke-width="{float(river.get("width", 8)):g}" stroke-linecap="round" stroke-linejoin="round"/>')
    for wall in city.get("walls", []):
        out.append(f'<polyline points="{pts(wall["points"])}" fill="none" stroke="#222" stroke-width="{5 * unit:g}" stroke-linejoin="round"/>')
    for g in city.get("gates", []):
        x, y = g["point"]
        out.append(f'<circle cx="{x:g}" cy="{y:g}" r="{9 * unit:g}" fill="#c22" stroke="#000" stroke-width="{unit:g}"><title>Gate: '
                   f'{html.escape(g.get("name", ""))}</title></circle>')
    for m in city.get("markers", []):
        x, y = m["point"]
        out.append(f'<circle cx="{x:g}" cy="{y:g}" r="{8 * unit:g}" fill="#fa0" stroke="#000" stroke-width="{unit:g}"><title>'
                   f'{html.escape(m.get("kind", ""))}: {html.escape(m.get("name", ""))}</title></circle>')
    if labels:
        size = 13 * unit
        for d in city.get("districts", []):
            x, y = d["label"]
            text = html.escape(d.get("shortName") or d.get("name", ""))
            out.append(f'<text x="{x:g}" y="{y:g}" font-size="{size:g}" text-anchor="middle" dominant-baseline="middle" '
                       f'fill="#111" stroke="#fff" stroke-width="{3 * unit:g}" paint-order="stroke">{text}</text>')
    # Legend: the types in use, then the decoration symbols.
    lx, ly, row = w + 14 * unit, 24 * unit, 20 * unit
    out.append(f'<text x="{lx:g}" y="{ly:g}" font-size="{15 * unit:g}" font-weight="bold">{html.escape(str(city.get("name", "")))}</text>')
    ly += row * 1.4
    for t in sorted(types):
        out.append(f'<rect x="{lx:g}" y="{ly - 12 * unit:g}" width="{16 * unit:g}" height="{14 * unit:g}" fill="{COLORS.get(t, UNKNOWN)}" stroke="#333"/>')
        out.append(f'<text x="{lx + 22 * unit:g}" y="{ly:g}" font-size="{12 * unit:g}">{html.escape(t)}</text>')
        ly += row
    ly += row * 0.5
    for fill, label in (("#c22", "gate"), ("#fa0", "marker (bridge...)")):
        out.append(f'<circle cx="{lx + 8 * unit:g}" cy="{ly - 4 * unit:g}" r="{6 * unit:g}" fill="{fill}" stroke="#000"/>')
        out.append(f'<text x="{lx + 22 * unit:g}" y="{ly:g}" font-size="{12 * unit:g}">{label}</text>')
        ly += row
    out.append(f'<text x="{lx:g}" y="{ly + row * 0.5:g}" font-size="{11 * unit:g}" fill="#555">{len(city.get("districts", []))} districts</text>')
    out.append("</svg>")
    return "\n".join(out) + "\n"


def main(argv):
    args = [a for a in argv[1:] if not a.startswith("--")]
    flags = [a for a in argv[1:] if a.startswith("--")]
    if not args or len(args) > 2 or set(flags) - {"--no-labels"}:
        print(__doc__)
        return 2
    src = args[0]
    dst = args[1] if len(args) > 1 else os.path.splitext(src)[0] + ".svg"
    try:
        with open(src, encoding="utf-8") as f:
            city = json.load(f)
        svg = render(city, labels="--no-labels" not in flags)
    except (OSError, ValueError, KeyError, TypeError) as e:
        print(f"Cannot draw {src}: {type(e).__name__}: {e}", file=sys.stderr)
        return 1
    with open(dst, "w", encoding="utf-8") as f:
        f.write(svg)
    print(f"Wrote {dst} ({len(city.get('districts', []))} districts)")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
