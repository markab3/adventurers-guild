#!/usr/bin/env python3
"""Generates the MOCK city map: game/data/maps/old_city.json.

Reproducible: same SEED, same file. Standard library only.
Run from the repo root:   python3 docs/mockups/gen_city.py
Optional argument: output path (default game/data/maps/old_city.json).

How the map is built (all values are MOCK placeholders, not game rules):
  1. Well spread seed points (best-candidate sampling), relaxed twice (Lloyd) so cells are even.
  2. One Voronoi cell per seed, clipped to the map rectangle. Cells share their border vertices
     exactly (vertices are snapped together), so there are no gaps and no overlaps.
  3. Every interior border is bent with extra points. Both neighbours get the same points, so
     the shared border stays shared. This makes the shapes irregular (some concave) and not a grid.
  4. The 28 mock districts are matched to cells by distance to an anchor position (docks at the
     bottom, nobles at the top, and so on), a label point is put at the roomiest spot of each cell.
The validation lives in tests/AdventurersGuild.Core.Tests/CityMapDataTests.cs.
"""
import json
import math
import random
import sys

SEED = 2812
W, H = 1000, 1100
N = 28

# id: (name, shortName, type, anchor x, anchor y as fractions of the map)
DISTRICTS = {
    "noble_quarter": ("Noble Quarter", "Noble Qtr", "Noble", 0.10, 0.10),
    "gilded_row": ("Gilded Row", "Gilded Row", "Noble", 0.32, 0.07),
    "temple_district": ("Temple District", "Temple", "Temple", 0.52, 0.12),
    "cathedral_close": ("Cathedral Close", "Cathedral", "Temple", 0.70, 0.06),
    "museum_quarter": ("Museum Quarter", "Museum", "Museum", 0.90, 0.10),
    "scholars_court": ("Scholars' Court", "Scholars", "Museum", 0.88, 0.28),
    "old_wall_gate": ("Old Wall Gate", "Wall Gate", "Gatehouse", 0.06, 0.30),
    "graveyard": ("Graveyard", "Graveyard", "Graveyard", 0.16, 0.42),
    "paupers_field": ("Paupers' Field", "Paupers", "Graveyard", 0.04, 0.58),
    "gardens": ("Royal Gardens", "Gardens", "Park", 0.35, 0.26),
    "theatre_quarter": ("Theatre Quarter", "Theatres", "Entertainment", 0.60, 0.28),
    "bathhouse_row": ("Bathhouse Row", "Baths", "Entertainment", 0.75, 0.40),
    "market_square": ("Market Square", "Market", "Market", 0.50, 0.44),
    "fish_market": ("Fish Market", "Fish Mkt", "Market", 0.74, 0.58),
    "barracks": ("Barracks", "Barracks", "Barracks", 0.92, 0.50),
    "garrison_yard": ("Garrison Yard", "Garrison", "Barracks", 0.94, 0.70),
    "smithy_close": ("Smithy Close", "Smithy", "Craft", 0.34, 0.45),
    "potters_rise": ("Potters' Rise", "Potters", "Craft", 0.22, 0.30),
    "tanneries": ("Tanneries", "Tanneries", "Tanneries", 0.14, 0.62),
    "dyers_lane": ("Dyers' Lane", "Dyers", "Tanneries", 0.30, 0.64),
    "slums": ("Slums", "Slums", "Slums", 0.40, 0.72),
    "beggars_row": ("Beggars' Row", "Beggars", "Slums", 0.22, 0.82),
    "the_warrens": ("The Warrens", "Warrens", "Slums", 0.48, 0.60),
    "warehouse_row": ("Warehouse Row", "Warehouses", "Warehouses", 0.62, 0.72),
    "granary_row": ("Granary Row", "Granary", "Warehouses", 0.78, 0.80),
    "docks": ("Docks", "Docks", "Docks", 0.60, 0.95),
    "shipyards": ("Shipyards", "Shipyards", "Docks", 0.82, 0.96),
    "customs_quay": ("Customs Quay", "Customs", "Docks", 0.38, 0.95),
}
assert len(DISTRICTS) == N


def clip_half(poly, ax, ay, bx, by):
    """Keep the part of poly closer to point a than to point b."""
    mx, my = (ax + bx) / 2, (ay + by) / 2
    nx, ny = bx - ax, by - ay
    def side(p):
        return (p[0] - mx) * nx + (p[1] - my) * ny
    out = []
    for i in range(len(poly)):
        p, q = poly[i], poly[(i + 1) % len(poly)]
        sp, sq = side(p), side(q)
        if sp <= 0:
            out.append(p)
        if (sp < 0 < sq) or (sq < 0 < sp):
            t = sp / (sp - sq)
            out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out


def cells(points):
    rect = [(0.0, 0.0), (float(W), 0.0), (float(W), float(H)), (0.0, float(H))]
    res = []
    for i, (ax, ay) in enumerate(points):
        poly = rect
        for j, (bx, by) in enumerate(points):
            if i != j:
                poly = clip_half(poly, ax, ay, bx, by)
        res.append(poly)
    return res


def area(poly):
    return sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1]
               for i in range(len(poly))) / 2


def centroid(poly):
    a = area(poly)
    cx = cy = 0.0
    for i in range(len(poly)):
        p, q = poly[i], poly[(i + 1) % len(poly)]
        f = p[0] * q[1] - q[0] * p[1]
        cx += (p[0] + q[0]) * f
        cy += (p[1] + q[1]) * f
    return cx / (6 * a), cy / (6 * a)


def make_points(rnd):
    pts = [(rnd.uniform(60, W - 60), rnd.uniform(60, H - 60))]
    while len(pts) < N:
        best, best_d = None, -1
        for _ in range(40):
            c = (rnd.uniform(40, W - 40), rnd.uniform(40, H - 40))
            d = min(math.hypot(c[0] - p[0], c[1] - p[1]) for p in pts)
            if d > best_d:
                best, best_d = c, d
        pts.append(best)
    for _ in range(2):  # Lloyd relaxation
        pts = [centroid(c) for c in cells(pts)]
    return pts


def snap(cell_polys, tol=0.05):
    """Merge vertices closer than tol so neighbouring cells use identical points."""
    verts = []
    def vid(p):
        for i, v in enumerate(verts):
            if abs(v[0] - p[0]) < tol and abs(v[1] - p[1]) < tol:
                return i
        verts.append(p)
        return len(verts) - 1
    rings = []
    for poly in cell_polys:
        ids = []
        for p in poly:
            i = vid(p)
            if not ids or ids[-1] != i:
                ids.append(i)
        if len(ids) > 1 and ids[0] == ids[-1]:
            ids.pop()
        rings.append(ids)
    return verts, rings


def on_border(a, b):
    return ((abs(a[0]) < 1e-6 and abs(b[0]) < 1e-6) or (abs(a[0] - W) < 1e-6 and abs(b[0] - W) < 1e-6)
            or (abs(a[1]) < 1e-6 and abs(b[1]) < 1e-6) or (abs(a[1] - H) < 1e-6 and abs(b[1] - H) < 1e-6))


def bend(verts, rings, rnd):
    """Replace each interior border by a bent polyline, shared by both neighbours."""
    cache = {}
    def mids(a, b):
        key = (min(a, b), max(a, b))
        if key not in cache:
            p, q = verts[key[0]], verts[key[1]]
            length = math.hypot(q[0] - p[0], q[1] - p[1])
            pts = []
            if not on_border(p, q) and length > 70:
                nx, ny = -(q[1] - p[1]) / length, (q[0] - p[0]) / length
                for t in (0.33, 0.67):
                    d = rnd.uniform(-0.11, 0.11) * length
                    pts.append((p[0] + (q[0] - p[0]) * t + nx * d, p[1] + (q[1] - p[1]) * t + ny * d))
            cache[key] = pts
        pts = cache[key]
        return pts if a < b else pts[::-1]
    out = []
    for ids in rings:
        poly = []
        for k in range(len(ids)):
            a, b = ids[k], ids[(k + 1) % len(ids)]
            poly.append(verts[a])
            poly.extend(mids(a, b))
        out.append(poly)
    return out


def seg_cross(p1, p2, p3, p4):
    def o(a, b, c):
        return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    d1, d2, d3, d4 = o(p3, p4, p1), o(p3, p4, p2), o(p1, p2, p3), o(p1, p2, p4)
    return d1 * d2 < -1e-9 and d3 * d4 < -1e-9


def is_simple(poly):
    n = len(poly)
    for i in range(n):
        for j in range(i + 2, n):
            if i == 0 and j == n - 1:
                continue
            if seg_cross(poly[i], poly[(i + 1) % n], poly[j], poly[(j + 1) % n]):
                return False
    return True


def inside(poly, x, y):
    c = False
    for i in range(len(poly)):
        a, b = poly[i - 1], poly[i]
        if (a[1] > y) != (b[1] > y) and x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]:
            c = not c
    return c


def edge_dist(poly, x, y):
    best = 1e18
    for i in range(len(poly)):
        a, b = poly[i - 1], poly[i]
        dx, dy = b[0] - a[0], b[1] - a[1]
        l2 = dx * dx + dy * dy
        t = 0 if l2 == 0 else max(0, min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / l2))
        best = min(best, math.hypot(x - a[0] - t * dx, y - a[1] - t * dy))
    return best


def label_point(poly):
    xs, ys = [p[0] for p in poly], [p[1] for p in poly]
    best, best_d = None, -1
    y = min(ys)
    while y <= max(ys):
        x = min(xs)
        while x <= max(xs):
            if inside(poly, x, y):
                d = edge_dist(poly, x, y)
                if d > best_d:
                    best, best_d = (x, y), d
            x += 4
        y += 4
    return round(best[0]), round(best[1])


def assign(polys):
    """Greedy matching of districts to cells by distance to the district's anchor position."""
    cents = [centroid(p) for p in polys]
    pairs = []
    for ci, c in enumerate(cents):
        for did, d in DISTRICTS.items():
            pairs.append((math.hypot(c[0] - d[3] * W, c[1] - d[4] * H), ci, did))
    pairs.sort()
    cell_of, used = {}, set()
    for _, ci, did in pairs:
        if ci in used or did in cell_of:
            continue
        cell_of[did] = ci
        used.add(ci)
    # Improve the greedy result: swap two districts' cells while that shortens the total distance.
    def dist(did, ci):
        d = DISTRICTS[did]
        return math.hypot(cents[ci][0] - d[3] * W, cents[ci][1] - d[4] * H)
    improved = True
    while improved:
        improved = False
        ids = list(cell_of)
        for i in range(len(ids)):
            for j in range(i + 1, len(ids)):
                a, b = ids[i], ids[j]
                if dist(a, cell_of[b]) + dist(b, cell_of[a]) < dist(a, cell_of[a]) + dist(b, cell_of[b]) - 1e-9:
                    cell_of[a], cell_of[b] = cell_of[b], cell_of[a]
                    improved = True
    return cell_of


def build():
    rnd = random.Random(SEED)
    points = make_points(rnd)
    base = cells(points)
    verts, rings = snap(base)
    for attempt in range(50):
        polys = bend(verts, rings, random.Random(SEED * 100 + attempt))
        if all(is_simple(p) for p in polys):
            break
    else:
        raise SystemExit("could not build a valid map")
    cell_of = assign(polys)
    out = []
    for did, (name, short, typ, _, _) in DISTRICTS.items():
        poly = polys[cell_of[did]]
        if area(poly) < 0:
            poly = poly[::-1]            # one orientation for every district
        poly = [(round(x, 1), round(y, 1)) for x, y in poly]
        lx, ly = label_point(poly)
        out.append({"id": did, "name": name, "shortName": short, "type": typ, "label": [lx, ly],
                    "polygon": [[x, y] for x, y in poly]})
    return {
        "mock": True,
        "note": "MOCK DATA. Placeholder city geometry generated by docs/mockups/gen_city.py "
                f"(seed {SEED}). Layout only; not a real city, not a game rule.",
        "width": W, "height": H, "districts": out,
    }


def fmt(data):
    lines = ["{", f'  "mock": true,', '  "name": "Old City",', f'  "note": {json.dumps(data["note"])},',
             f'  "width": {data["width"]},', f'  "height": {data["height"]},', '  "districts": [']
    for i, d in enumerate(data["districts"]):
        poly = ", ".join(f"[{x}, {y}]" for x, y in d["polygon"])
        lines += ["    {", f'      "id": {json.dumps(d["id"])},', f'      "name": {json.dumps(d["name"])},',
                  f'      "shortName": {json.dumps(d["shortName"])},', f'      "type": {json.dumps(d["type"])},',
                  f'      "label": {json.dumps(d["label"])},', f'      "polygon": [{poly}]',
                  "    }" + ("," if i < len(data["districts"]) - 1 else "")]
    lines += ["  ]", "}", ""]
    return "\n".join(lines)


if __name__ == "__main__":
    path = sys.argv[1] if len(sys.argv) > 1 else "game/data/maps/old_city.json"
    text = fmt(build())
    with open(path, "w", newline="\n") as f:
        f.write(text)
    print(f"wrote {path}: {N} districts, {len(text)} bytes")
