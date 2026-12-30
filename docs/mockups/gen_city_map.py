#!/usr/bin/env python3
"""Generates the MOCK city map: game/data/maps/tor_caelis.json (35 districts, sea, river, walls, gates).

Reproducible: same SEED, same file. Standard library only.
Run from the repo root:   python3 docs/mockups/gen_city_map.py
Options:  --out PATH   output file (default game/data/maps/tor_caelis.json)
          --svg PATH   also write a quick preview picture (not used by the game)
          --check      build and compare with the committed file; exit 1 when they differ

How the map is built (geometry is MOCK placeholder data, not a game rule; format: docs/design/data-model.md):
  1. SITES: one hand-authored point per district, read off the owner's sketch (docs/mockups/city-map-sketch.jpg,
     point positions in sketch pixels, converted to map units by sketch()) and kept consistent with the owner's
     layout statements (docs/features/city-map.md). The adjacency the owner stated is asserted at the end of
     this script and again by the unit tests (tests/AdventurersGuild.Core.Tests/CityMapLayoutTests.cs).
  2. LAND: a hand-authored coast outline (sketch pixels), made rougher with seeded midpoint jitter. On the west and
     south-west the sea lies beyond the coast. On the north, east, south-east and south the land is bounded by the
     CITY WALL (the wall is the district boundary there; no district goes beyond it). There is no sea in the
     south-east (owner statement 2026-12-30, docs/features/city-map.md); the old south-east coast line is now the wall.
  3. CELLS: each district is the land polygon clipped by the half-plane closer to its own site than to every
     other site (so the cells are the Voronoi cells of the sites, restricted to the land). The same bisector
     lines are used on both sides of a border, vertices are snapped together: no gaps, no overlaps.
  4. IRREGULAR BORDERS: every interior border longer than a threshold gets extra points bent sideways, the same
     points for both neighbours, so cells are not straight-edged and some are concave.
  5. RIVER: the centre line is built from the actual shared borders Washer District | South Shore,
     Bridge | South Shore and Bridge | Warehouse, from the north edge to the sea. The river is decoration drawn
     on top of those borders; no district is cut by it.
  6. DECORATION: the sea polygon, the city wall and gates, bridge and lighthouse markers, cliff polylines (coast edges
     of the cliff districts). None of it has any gameplay effect.
  7. LAND MARGIN: everything above is built in a local frame (W x H, the old canvas) in which the wall lies on the
     frame. At the end the whole city is moved down by LAND_MARGIN and the canvas is enlarged (north, east and south
     by LAND_MARGIN), so the wall is LAND_MARGIN map units from the north, east and south map edges. The land between
     the wall and the edge is not a district (open ground, nothing can be selected there). The sea stays on the west
     and south-west at the edge of the map.
District flavor text is read from docs/features/districts.md (the owner's words), never written here.
"""
import json
import math
import os
import random
import re
import sys

SEED = 2935
W, H = 1400, 1000          # local frame: the city inside the wall (the wall is on this frame's north, east and south edges)
LAND_MARGIN = 90           # chosen, owner may change: open ground between the wall and the map edge (north, east, south); at least 80
MAP_W, MAP_H = W + LAND_MARGIN, H + 2 * LAND_MARGIN
BEND_MIN_LENGTH = 55
SNAP = 0.05
RIVER_WIDTH = 16
PREVIEW = "--svg" in sys.argv


def sketch(x, y):
    """Sketch pixel (the 1000 x 750 upright copy of the owner's drawing) to map units."""
    return ((x - 60) * 2.5, (y - 115) * 2.4)


# id: (name, shortName, type, elevation hint or None, site in sketch pixels)
# Types are MOCK and chosen (see docs/design/data-model.md): Noble districts (Pearl, Old Guard, Moonstone) are what the
# mission catalogue's Burglary, Heist and Assassinate Official use; there is no Museum district.
# Elevation hint: relative height 0..100, only where the owner described it (not used by any rule).
SITES = [
    ("North Gate", "N Gate", "Gate", None, (322, 150)),
    ("Northreach", "Northreach", "Residential", None, (332, 192)),
    ("Washer District", "Washer", "Craft", None, (378, 170)),
    ("North Lighthouse", "N Lighthouse", "Coast", 55, (246, 200)),
    ("Mist View", "Mist View", "Residential", None, (296, 232)),
    ("Bridge", "Bridge", "Residential", None, (342, 240)),
    ("Watch Cliffs", "Watch Cliffs", "Military", 55, (298, 282)),
    ("South Shore", "South Shore", "Residential", None, (470, 190)),
    ("Warehouse", "Warehouse", "Warehouses", None, (404, 268)),
    ("Potters' Rise", "Potters Rise", "Craft", None, (364, 290)),
    ("Docks", "Docks", "Docks", None, (372, 328)),
    ("Artisans District", "Artisans", "Craft", None, (432, 312)),
    ("Smiths", "Smiths", "Craft", None, (440, 372)),
    ("Big Hill", "Big Hill", "Residential", 70, (462, 258)),
    ("The Heights", "Heights", "Residential", 90, (548, 262)),
    ("Main Gate", "Main Gate", "Gate", 10, (596, 312)),
    ("Market", "Market", "Market", None, (478, 330)),
    ("Off Market", "Off Market", "BlackMarket", None, (530, 398)),
    ("Commons", "Commons", "Park", None, (588, 372)),
    ("Traveller's Hearth", "Hearth", "Inns", None, (545, 338)),
    ("Basin", "Basin", "Residential", 5, (385, 357)),
    ("Pearl", "Pearl", "Noble", None, (300, 382)),
    ("Citadel", "Citadel", "Civic", 60, (368, 402)),
    ("Old Guard", "Old Guard", "Noble", None, (420, 412)),
    ("Oerwall", "Oerwall", "Residential", None, (470, 436)),
    ("The Stretch", "Stretch", "Residential", None, (572, 436)),
    ("Slums", "Slums", "Slums", None, (500, 482)),
    ("Temple", "Temple", "Temple", None, (350, 440)),
    ("Moonstone", "Moonstone", "Noble", None, (305, 470)),
    ("Academy", "Academy", "Academy", None, (250, 372)),
    ("Marina", "Marina", "Coast", None, (242, 436)),
    ("Ironhold", "Ironhold", "Military", None, (396, 474)),
    ("South Gate", "S Gate", "Gate", None, (385, 516)),
    ("Smugglers' Shore", "Smugglers", "Coast", None, (186, 506)),
    ("The Brambles", "Brambles", "Residential", 8, (270, 500)),
]
N = 35
assert len(SITES) == N


def did(name):
    return re.sub(r"[^a-z0-9]+", "_", name.replace("'", "").lower()).strip("_")


IDS = [did(s[0]) for s in SITES]
IDX = {i: k for k, i in enumerate(IDS)}

# Coast outline in sketch pixels. Chain A: from the north edge down the west coast (North Lighthouse, Watch Cliffs,
# Docks, Pearl, Academy, Marina) to the south edge. Chain B: from the south edge up the south-east coast to the east edge.
# The land touches the north edge, the east edge and the south edge; everything west of chain A and south-east of
# chain B is sea. (Y is later forced to H on the south edge.)
COAST_A = [
    (262, 115), (250, 135), (238, 160), (226, 186), (224, 206), (232, 224), (246, 234), (240, 247), (233, 264),
    (238, 283), (257, 296), (290, 301), (316, 299), (326, 292), (338, 294), (342, 312), (344, 332),
    (346, 352), (322, 356), (290, 354), (260, 357), (238, 350), (224, 356), (222, 376), (232, 392), (244, 400),
    (226, 408), (212, 420), (203, 436), (192, 456), (176, 478), (154, 503), (136, 520), (128, 531.67),
]
COAST_B = [
    (450, 531.67), (500, 522), (545, 505), (585, 474), (608, 430), (618, 398), (620, 372),
]
SOUTH_EDGE_Y = 531.67
EAST_X = 620


def mapxy(p):
    return sketch(*p)


# ---------------------------------------------------------------- geometry helpers

def clip_half(poly, ax, ay, bx, by):
    """Keep the part of poly closer to point a than to point b (poly may be concave)."""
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


def seg_cross(p1, p2, p3, p4):
    def o(a, b, c):
        return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    d1, d2, d3, d4 = o(p3, p4, p1), o(p3, p4, p2), o(p1, p2, p3), o(p1, p2, p4)
    return d1 * d2 < -1e-9 and d3 * d4 < -1e-9


def is_simple(poly):
    n = len(poly)
    for i in range(n):
        if poly[i] == poly[(i + 1) % n]:
            return False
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


def seg_dist(a, b, x, y):
    dx, dy = b[0] - a[0], b[1] - a[1]
    l2 = dx * dx + dy * dy
    t = 0 if l2 == 0 else max(0, min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / l2))
    return math.hypot(x - a[0] - t * dx, y - a[1] - t * dy)


def edge_dist(poly, x, y):
    return min(seg_dist(poly[i - 1], poly[i], x, y) for i in range(len(poly)))


def polyline_dist(line, x, y):
    return min(seg_dist(line[i], line[i + 1], x, y) for i in range(len(line) - 1))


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


# ---------------------------------------------------------------- land and cells

def jitter_line(pts, rnd, min_len=45, amount=0.09):
    """Subdivide long segments with a sideways-jittered midpoint (seeded)."""
    out = []
    for i in range(len(pts) - 1):
        p, q = pts[i], pts[i + 1]
        out.append(p)
        length = math.hypot(q[0] - p[0], q[1] - p[1])
        if length > min_len:
            nx, ny = -(q[1] - p[1]) / length, (q[0] - p[0]) / length
            d = rnd.uniform(-amount, amount) * length
            out.append((min(max((p[0] + q[0]) / 2 + nx * d, 0.0), float(W)), min(max((p[1] + q[1]) / 2 + ny * d, 0.0), float(H))))
    out.append(pts[-1])
    return out


def build_land(rnd):
    a = [mapxy(p) for p in COAST_A]
    b = [mapxy(p) for p in COAST_B]
    a[0] = (round(a[0][0], 1), 0.0)           # on the north edge
    a[-1] = (a[-1][0], float(H))              # on the south edge
    b[0] = (b[0][0], float(H))
    b[-1] = (float(W), b[-1][1])              # on the east edge
    a = jitter_line(a, rnd)
    b = jitter_line(b, rnd, amount=0.02)      # the south-east line is a WALL now: nearly straight (same random draws)
    coast_a = [(round(x, 1), round(y, 1)) for x, y in a]
    coast_b = [(round(x, 1), round(y, 1)) for x, y in b]
    land = coast_a + coast_b + [(float(W), 0.0)]
    return coast_a, coast_b, land


def triangulate(poly):
    # Ear clipping of a simple polygon (any orientation) into triangles.
    pts = list(poly) if area(poly) > 0 else list(poly)[::-1]

    def cross(a, b, c):
        return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])

    def in_tri(p, a, b, c):
        return cross(a, b, p) >= -1e-9 and cross(b, c, p) >= -1e-9 and cross(c, a, p) >= -1e-9
    tris = []
    guard = 0
    while len(pts) > 3 and guard < 100000:
        guard += 1
        n = len(pts)
        for i in range(n):
            a, b, c = pts[i - 1], pts[i], pts[(i + 1) % n]
            if cross(a, b, c) <= 1e-9:
                continue
            if any(in_tri(p, a, b, c) for p in pts if p not in (a, b, c)):
                continue
            tris.append((a, b, c))
            del pts[i]
            break
        else:
            raise SystemExit("could not triangulate the land polygon")
    tris.append(tuple(pts))
    return tris


def cells(points, land):
    # Cell i = land clipped by the half-plane closer to site i than to each other site.
    # The land is concave (bays), and clipping a concave polygon by a half-plane can leave zero-width bridges when
    # the result is in several pieces. So the land is cut into triangles; every triangle (convex) is clipped to the
    # Voronoi cell (convex, connected), and the pieces of one cell are merged again by cancelling shared edges.
    tris = triangulate(land)
    res = []
    for i, (ax, ay) in enumerate(points):
        edges = {}
        for tri in tris:
            poly = list(tri)
            for j, (bx, by) in enumerate(points):
                if i != j and poly:
                    poly = clip_half(poly, ax, ay, bx, by)
            if len(poly) < 3 or abs(area(poly)) < 1e-6:
                continue
            if area(poly) < 0:
                poly = poly[::-1]
            for k in range(len(poly)):
                p, q = poly[k], poly[(k + 1) % len(poly)]
                kp = (round(p[0], 4), round(p[1], 4))
                kq = (round(q[0], 4), round(q[1], 4))
                if kp == kq:
                    continue
                if (kq, kp) in edges:
                    del edges[(kq, kp)]
                else:
                    edges[(kp, kq)] = None
        nxt = {}
        for (p, q) in edges:
            nxt.setdefault(p, []).append(q)
        rings = []
        used = set()
        for start in sorted(nxt):
            if start in used:
                continue
            ring, cur = [start], start
            used.add(start)
            while True:
                cands = [q for q in nxt.get(cur, []) if q not in used or q == start]
                if not cands:
                    break
                cur = cands[0]
                if cur == start:
                    break
                used.add(cur)
                ring.append(cur)
            if len(ring) >= 3:
                rings.append(ring)
        assert rings, "empty cell %d" % i
        rings.sort(key=lambda r: -abs(area(r)))
        if len(rings) > 1 and abs(area(rings[1])) > 1:
            raise SystemExit("district %s would be in two pieces" % IDS[i])
        res.append(rings[0])
    return res


def snap(cell_polys, tol=SNAP):
    verts = []

    def vid(p):
        for i, v in enumerate(verts):
            if abs(v[0] - p[0]) < tol and abs(v[1] - p[1]) < tol:
                return i
        verts.append(p)
        return len(verts) - 1
    rings = []
    for poly in cell_polys:
        # Clipping a concave land polygon can leave zero-width spikes (a, b, c, b, a): cancel them with a stack.
        ids = []
        for i in [vid(p) for p in poly]:
            if ids and ids[-1] == i:
                continue
            if len(ids) >= 2 and ids[-2] == i:
                ids.pop()
                continue
            ids.append(i)
        changed = True
        while changed and len(ids) > 3:       # the ring is circular: also cancel across the start
            changed = False
            if ids[0] == ids[-1]:
                ids.pop()
                changed = True
            elif ids[-2] == ids[0]:
                ids.pop()
                ids.pop(0)
                changed = True
            elif ids[1] == ids[-1]:
                ids.pop(0)
                ids.pop()
                changed = True
        rings.append(ids)
    return verts, rings


def on_boundary(land, p, q, tol=0.2):
    """True when segment p-q lies along the land boundary (frame or coast)."""
    mid = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2)
    return min(edge_dist(land, *p), edge_dist(land, *mid), edge_dist(land, *q)) < tol


def bend(verts, rings, land, rnd):
    cache = {}

    def mids(a, b):
        key = (min(a, b), max(a, b))
        if key not in cache:
            p, q = verts[key[0]], verts[key[1]]
            length = math.hypot(q[0] - p[0], q[1] - p[1])
            pts = []
            if length > BEND_MIN_LENGTH and not on_boundary(land, p, q):
                nx, ny = -(q[1] - p[1]) / length, (q[0] - p[0]) / length
                for t in (0.33, 0.67):
                    d = rnd.uniform(-0.12, 0.12) * length
                    bx_ = min(max(p[0] + (q[0] - p[0]) * t + nx * d, 1.0), W - 1.0)
                    by_ = min(max(p[1] + (q[1] - p[1]) * t + ny * d, 1.0), H - 1.0)
                    pts.append((bx_, by_))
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


def rnd1(poly):
    return [(round(x, 1), round(y, 1)) for x, y in poly]


# ---------------------------------------------------------------- flavor text

def read_flavor(path):
    """Name of district -> the owner's flavor text from docs/features/districts.md ('' when there is none)."""
    text = open(path, encoding="utf-8").read()
    out = {}
    for m in re.finditer(r"^## \d+\. (.+?)\n(.*?)(?=^## |\Z)", text, re.S | re.M):
        name, body = m.group(1).strip(), m.group(2)
        f = re.search(r"^\*\*Flavor text:\*\* (.*)$", body, re.M)
        flavor = f.group(1).strip() if f else ""
        if flavor.startswith("No owner description yet"):
            flavor = ""
        out[name] = flavor
    return out


# ---------------------------------------------------------------- river, walls, markers, cliffs

def edge_set(poly):
    return {(poly[i], poly[(i + 1) % len(poly)]) for i in range(len(poly))}


def shared_edges(pa, pb):
    """Undirected edges walked in opposite directions by both polygons."""
    ea, eb = edge_set(pa), edge_set(pb)
    return [(a, b) for (a, b) in ea if (b, a) in eb]


def chain(edges, start):
    """Order undirected edges into one path beginning at the point `start`."""
    adj = {}
    for a, b in edges:
        adj.setdefault(a, []).append(b)
        adj.setdefault(b, []).append(a)
    path, prev, cur = [start], None, start
    while True:
        nxt = [n for n in adj.get(cur, []) if n != prev and n not in path]
        if not nxt:
            break
        prev, cur = cur, nxt[0]
        path.append(cur)
    assert len(path) == len(edges) + 1, "river borders do not form one path"
    return path


def build_river(polys):
    # The river separates the north-west bank from the south-east bank: its path is made of the borders between a
    # district of one bank and a district of the other, followed from the north edge until no such border continues.
    west = ["washer_district", "bridge", "watch_cliffs", "mist_view", "northreach"]
    east = ["south_shore", "warehouse", "potters_rise", "docks", "big_hill"]
    edges = []
    for a in west:
        for b in east:
            edges += shared_edges(polys[a], polys[b])
    tops = [p for e in edges for p in e if p[1] == 0.0]
    assert tops, "the river borders do not reach the north edge"
    adj = {}
    for a, b in edges:
        adj.setdefault(a, set()).add(b)
        adj.setdefault(b, set()).add(a)
    path, cur = [tops[0]], tops[0]
    while True:
        nxt = [n for n in sorted(adj.get(cur, ())) if n not in path]
        if not nxt:
            break
        assert len(nxt) == 1, "the river forks at %s" % (cur,)
        cur = nxt[0]
        path.append(cur)
    return path


def coast_edges_of(poly, sea):
    """Edges of a district polygon that lie on the sea polygons' boundary (excluding the map frame)."""
    out = []
    for i in range(len(poly)):
        a, b = poly[i], poly[(i + 1) % len(poly)]
        if (a[0] in (0.0, float(W)) and b[0] == a[0]) or (a[1] in (0.0, float(H)) and b[1] == a[1]):
            continue
        for s in sea:
            mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
            if all(min(seg_dist(s[k - 1], s[k], *p) for k in range(len(s))) < 0.25 for p in (a, b, mid)):
                out.append((a, b))
                break
    return out


def chain_edges(edges):
    """Join directed edges (a, b) head to tail into polylines."""
    nxt = {a: b for a, b in edges}
    heads = [a for a in nxt if a not in set(nxt.values())]
    lines = []
    seen = set()
    for h in heads or list(nxt)[:1]:
        line = [h]
        cur = h
        while cur in nxt and nxt[cur] not in seen and nxt[cur] != h:
            seen.add(cur)
            cur = nxt[cur]
            line.append(cur)
        lines.append(line)
    return lines


def inset_line(points, dx, dy):
    return [(round(x + dx, 1), round(y + dy, 1)) for x, y in points]


def build(root):
    rnd = random.Random(SEED)
    coast_a, coast_b, land = build_land(rnd)
    points = [mapxy(s[4]) for s in SITES]
    base = cells(points, land)
    verts, rings = snap(base)
    polys = None
    for attempt in range(80):
        cand = [rnd1(p) for p in bend(verts, rings, land, random.Random(SEED * 100 + attempt))]
        if all(is_simple(p) and abs(area(p)) > 100 for p in cand):
            polys = cand
            break
    if polys is None and PREVIEW:
        polys = [rnd1(p) for p in bend(verts, rings, land, random.Random(SEED * 100))]
    if polys is None:
        bad = [i for i, p in zip(IDS, cand) if not (is_simple(p) and abs(area(p)) > 100)]
        raise SystemExit("could not build a valid map; not simple: " + ", ".join(bad))
    polys = [p if area(p) > 0 else p[::-1] for p in polys]      # one orientation for every district
    by_id = dict(zip(IDS, polys))
    flavor = read_flavor(os.path.join(root, "docs/features/districts.md"))

    # The sea: the west and south-west coast only (closed over the south-west and north-west map corners). There is no
    # sea in the south-east: the old south-east coast line (coast_b) is the city wall now.
    sea = [rnd1(coast_a + [(0.0, float(H)), (0.0, 0.0)])]

    districts = []
    for (name, short, typ, elev, _), i in zip(SITES, IDS):
        poly = by_id[i]
        lx, ly = label_point(poly)
        d = {"id": i, "name": name, "shortName": short, "type": typ, "label": [lx, ly],
             "flavor": flavor.get(name, ""), "polygon": [[x, y] for x, y in poly]}
        if elev is not None:
            d["elevation"] = elev
        districts.append(d)

    try:
        river = build_river(by_id)
    except AssertionError as e:
        if not PREVIEW:
            raise
        print("PREVIEW: river failed:", e, file=sys.stderr)
        river = [(0.0, 0.0), (1.0, 1.0)]
    # The last shared border ends at a junction near the coast; the mouth is the nearest coast point (a short
    # decoration segment, so the centre line runs from the north edge all the way to the sea).
    best = None
    for s in sea:
        for k in range(len(s)):
            a, b = s[k - 1], s[k]
            if (a[0] in (0.0, float(W)) and b[0] == a[0]) or (a[1] in (0.0, float(H)) and b[1] == a[1]):
                continue
            ex, ey = river[-1]
            dx, dy = b[0] - a[0], b[1] - a[1]
            l2 = dx * dx + dy * dy
            t = max(0, min(1, ((ex - a[0]) * dx + (ey - a[1]) * dy) / l2))
            q = (a[0] + t * dx, a[1] + t * dy)
            d = math.hypot(ex - q[0], ey - q[1])
            if best is None or d < best[0]:
                best = (d, q)
    assert PREVIEW or best[0] < 150, "the river ends too far from the sea"
    if best[0] > 0.3:
        river.append((round(best[1][0], 1), round(best[1][1], 1)))

    # City wall: ONE continuous line from the coast in the north (start of the west coast) along the north edge of the
    # local frame, down the east edge, along the old south-east coast line (back towards the south edge) and along the
    # south edge to the coast in the south (end of the west coast). It is the outer boundary of the districts on those
    # sides, so every district that borders the wall stops exactly at it. Gates are points on the wall.
    nx_, ny_ = mapxy(SITES[IDX["north_gate"]][4])
    sx, sy = mapxy(SITES[IDX["south_gate"]][4])
    mx_, my_ = mapxy(SITES[IDX["main_gate"]][4])
    gates = [
        {"id": "north_gate", "name": "North Gate", "districtId": "north_gate", "point": [float(round(nx_)), 0.0]},
        {"id": "main_gate", "name": "Main Gate", "districtId": "main_gate", "point": [float(W), float(round(my_))]},
        {"id": "south_gate", "name": "South Gate", "districtId": "south_gate", "point": [float(round(sx)), float(H)]},
    ]
    gx_n, gy_m, gx_s = float(round(nx_)), float(round(my_)), float(round(sx))
    wall_raw = ([coast_a[0], (round((coast_a[0][0] + gx_n) / 2, 1), 0.0), (gx_n, 0.0),
                 (round((gx_n + W) / 2, 1), 0.0), (round(W * 0.85, 1), 0.0), (float(W), 0.0)]
                + [(float(W), round(coast_b[-1][1] * t, 1)) for t in (0.25, 0.5)] + [(float(W), gy_m)]
                + [(float(W), round(coast_b[-1][1] * 0.9, 1))]
                + list(reversed(coast_b))
                + [(round((coast_b[0][0] + gx_s) / 2 + 40, 1), float(H)), (gx_s, float(H)),
                   (round((gx_s + coast_a[-1][0]) / 2, 1), float(H)), coast_a[-1]])
    wall_raw = [(float(x), float(y)) for x, y in wall_raw]
    # Drop repeated points (the list is already in order along the line).
    wall_pts = []
    for q in wall_raw:
        if not wall_pts or wall_pts[-1] != q:
            wall_pts.append(q)
    walls = [{"id": "city_wall", "points": [list(q) for q in wall_pts]}]

    # Markers.
    br = by_id["bridge"]
    on_river = min(river, key=lambda p: math.hypot(p[0] - centroid(br)[0], p[1] - centroid(br)[1]))
    nl = by_id["north_lighthouse"]
    nlc = centroid(nl)
    tip = min((p for e in coast_edges_of(nl, sea) for p in e), key=lambda p: p[0])
    lighthouse = [round(tip[0] + (nlc[0] - tip[0]) * 0.12, 1), round(tip[1] + (nlc[1] - tip[1]) * 0.12, 1)]
    markers = [
        {"kind": "bridge", "name": "Bridge", "districtId": "bridge", "point": [on_river[0], on_river[1]]},
        {"kind": "lighthouse", "name": "North Lighthouse", "districtId": "north_lighthouse", "point": lighthouse},
    ]

    # Cliffs: coast edges of the west-coast cliff districts and of the south-west coast.
    cliffs = []
    for group in (["north_lighthouse", "mist_view", "watch_cliffs"], ["smugglers_shore", "the_brambles"]):
        edges = [e for g in group for e in coast_edges_of(by_id[g], sea)]
        for line in chain_edges(edges):
            if len(line) >= 2:
                cliffs.append([list(p) for p in line])

    data = {
        "formatVersion": 1, "id": "tor_caelis", "mock": True, "name": "Tor-Caelis",
        "notes": "MOCK DATA. Placeholder city geometry generated by docs/mockups/gen_city_map.py "
                f"(seed {SEED}) from the owner's sketch and layout statements; district flavor text is the owner's "
                "text from docs/features/districts.md. Layout only; not a real city, not a game rule. "
                "Sea, river, walls, gates, markers and cliffs are decoration with no gameplay effect.",
        "width": W, "height": H,
        "sea": [[list(p) for p in s] for s in sea],
        "river": {"width": RIVER_WIDTH, "points": [list(p) for p in river]},
        "walls": walls, "gates": gates, "markers": markers, "cliffs": cliffs,
        "districts": districts,
    }
    check_layout(by_id, river, sea)
    return add_land_margin(data)


def add_land_margin(data):
    """Move the city (built inside its wall in the local frame) down by LAND_MARGIN and enlarge the canvas: the wall
    is then LAND_MARGIN from the north, east and south map edges. The sea and the river run on to the map edge."""
    m = LAND_MARGIN

    def mv(p):
        return [p[0], round(p[1] + m, 1)]

    def mvs(ps):
        return [mv(p) for p in ps]
    out = dict(data)
    out["width"], out["height"] = MAP_W, MAP_H
    sea = mvs(data["sea"][0])
    # The shifted sea polygon is [coast..., (0, H+m), (0, m)]: run it on to the map edge in the north and the south.
    coast = sea[:-2]
    out["sea"] = [[[coast[0][0], 0.0]] + coast + [[coast[-1][0], float(MAP_H)], [0.0, float(MAP_H)], [0.0, 0.0]]]
    river = mvs(data["river"]["points"])
    river.insert(0, [river[0][0], 0.0])                       # the river comes in from the map edge, through the margin
    out["river"] = {"width": data["river"]["width"], "points": river}
    out["walls"] = [{"id": w["id"], "points": mvs(w["points"])} for w in data["walls"]]
    out["gates"] = [dict(g, point=mv(g["point"])) for g in data["gates"]]
    out["markers"] = [dict(k, point=mv(k["point"])) for k in data["markers"]]
    out["cliffs"] = [mvs(c) for c in data["cliffs"]]
    out["districts"] = [dict(d, label=[d["label"][0], d["label"][1] + m], polygon=mvs(d["polygon"]))
                        for d in data["districts"]]
    out["notes"] = data["notes"] + (f" The city lies inside one continuous wall; between the wall and the map edge on the "
                                   f"north, east and south there are {LAND_MARGIN} map units of open ground (not a district, "
                                   "cannot be selected). There is no sea in the south-east.")
    return out


# ---------------------------------------------------------------- layout assertions (also unit tested in C#)

def shares_border(pa, pb):
    return len(shared_edges(pa, pb)) > 0


def check_layout(P, river, sea):
    problems = []

    def need(cond, msg):
        if not cond:
            problems.append(msg)
    for a, b in [("warehouse", "docks"), ("potters_rise", "warehouse"), ("potters_rise", "docks"),
                 ("basin", "smiths"), ("temple", "moonstone"), ("the_stretch", "off_market"),
                 ("the_stretch", "slums"), ("the_heights", "big_hill"), ("main_gate", "travellers_hearth"),
                 ("smugglers_shore", "the_brambles"), ("bridge", "mist_view"),
                 ("marina", "moonstone"), ("marina", "pearl"), ("bridge", "warehouse"),
                 ("washer_district", "south_shore")]:
        need(shares_border(P[a], P[b]), f"{a} should border {b}")
    cy = {k: centroid(v) for k, v in P.items()}
    need(cy["off_market"][1] > cy["market"][1], "Off Market south of Market")
    need(cy["main_gate"][0] > cy["market"][0], "Main Gate east of Market")
    need(cy["mist_view"][0] < cy["bridge"][0], "Mist View west of Bridge")
    for k in problems:
        print("LAYOUT PROBLEM:", k, file=sys.stderr)
    if problems and not PREVIEW:
        raise SystemExit(1)


# ---------------------------------------------------------------- output

def num(v):
    return json.dumps(v)


def pts(points):
    return "[" + ", ".join(f"[{num(x)}, {num(y)}]" for x, y in points) + "]"


def fmt(data):
    L = ["{", f'  "formatVersion": {data["formatVersion"]},', f'  "id": {json.dumps(data["id"])},',
         f'  "name": {json.dumps(data["name"])},', f'  "notes": {json.dumps(data["notes"])},', '  "mock": true,',
         f'  "width": {data["width"]},', f'  "height": {data["height"]},']
    L.append('  "sea": [')
    L.append(",\n".join("    " + pts(s) for s in data["sea"]))
    L.append("  ],")
    L.append(f'  "river": {{ "width": {data["river"]["width"]}, "points": {pts(data["river"]["points"])} }},')
    L.append('  "walls": [')
    L.append(",\n".join(f'    {{ "id": {json.dumps(w["id"])}, "points": {pts(w["points"])} }}' for w in data["walls"]))
    L.append("  ],")
    L.append('  "gates": [')
    L.append(",\n".join(f'    {{ "id": {json.dumps(g["id"])}, "name": {json.dumps(g["name"])}, '
                        f'"districtId": {json.dumps(g["districtId"])}, "point": {pts([g["point"]])[1:-1]} }}'
                        for g in data["gates"]))
    L.append("  ],")
    L.append('  "markers": [')
    L.append(",\n".join(f'    {{ "kind": {json.dumps(m["kind"])}, "name": {json.dumps(m["name"])}, '
                        f'"districtId": {json.dumps(m["districtId"])}, "point": {pts([m["point"]])[1:-1]} }}'
                        for m in data["markers"]))
    L.append("  ],")
    L.append('  "cliffs": [')
    L.append(",\n".join("    " + pts(c) for c in data["cliffs"]))
    L.append("  ],")
    L.append('  "districts": [')
    for i, d in enumerate(data["districts"]):
        L.append("    {")
        L.append(f'      "id": {json.dumps(d["id"])},')
        L.append(f'      "name": {json.dumps(d["name"], ensure_ascii=False)},')
        L.append(f'      "shortName": {json.dumps(d["shortName"], ensure_ascii=False)},')
        L.append(f'      "type": {json.dumps(d["type"])},')
        if "elevation" in d:
            L.append(f'      "elevation": {d["elevation"]},')
        L.append(f'      "label": {json.dumps(d["label"])},')
        L.append(f'      "flavor": {json.dumps(d["flavor"], ensure_ascii=False)},')
        L.append(f'      "polygon": {pts(d["polygon"])}')
        L.append("    }" + ("," if i < len(data["districts"]) - 1 else ""))
    L += ["  ]", "}", ""]
    return "\n".join(L)


def svg(data):
    colors = {"Gate": "#c9b27c", "Residential": "#d8cfb8", "Craft": "#c8a98a", "Coast": "#b9c9c0", "Military": "#b89aa0",
              "Warehouses": "#b0a58f", "Docks": "#9fb4c4", "BlackMarket": "#b89868", "Market": "#e0c070", "Park": "#a8c890", "Inns": "#d0b090",
              "Noble": "#c8a8d8", "Civic": "#c0c0d0", "Slums": "#9c8f86", "Temple": "#e8e0a0", "Academy": "#a0c0e0"}
    o = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {data["width"]} {data["height"]}" width="{data["width"]}" height="{data["height"]}">',
         '<rect width="100%" height="100%" fill="#c9d1a0"/>']
    for ring in data["sea"]:
        o.append('<polygon fill="#6f9bb8" points="%s"/>' % " ".join(f"{x},{y}" for x, y in ring))
    for d in data["districts"]:
        p = " ".join(f"{x},{y}" for x, y in d["polygon"])
        o.append(f'<polygon points="{p}" fill="{colors.get(d["type"], "#ddd")}" stroke="#333" stroke-width="1.5"/>')
    for c in data["cliffs"]:
        o.append('<polyline fill="none" stroke="#552" stroke-width="4" points="%s"/>' % " ".join(f"{x},{y}" for x, y in c))
    o.append('<polyline fill="none" stroke="#2a6fd0" stroke-opacity=".8" stroke-width="%s" points="%s"/>' % (
        data["river"]["width"], " ".join(f"{x},{y}" for x, y in data["river"]["points"])))
    for w in data["walls"]:
        o.append('<polyline fill="none" stroke="#222" stroke-width="5" points="%s"/>' % " ".join(f"{x},{y}" for x, y in w["points"]))
    for g in data["gates"]:
        o.append(f'<circle cx="{g["point"][0]}" cy="{g["point"][1]}" r="9" fill="#c22"/>')
    for m in data["markers"]:
        o.append(f'<circle cx="{m["point"][0]}" cy="{m["point"][1]}" r="8" fill="#fa0" stroke="#000"/>')
    for d in data["districts"]:
        o.append(f'<text x="{d["label"][0]}" y="{d["label"][1]}" font-size="14" text-anchor="middle" font-family="sans-serif">{d["shortName"]}</text>')
    o.append("</svg>")
    return "\n".join(o)


if __name__ == "__main__":
    args = sys.argv[1:]
    root = os.getcwd()
    out_path = os.path.join(root, "game/data/maps/tor_caelis.json")
    svg_path = None
    check = False
    i = 0
    while i < len(args):
        if args[i] == "--out":
            out_path = args[i + 1]
            i += 1
        elif args[i] == "--svg":
            svg_path = args[i + 1]
            i += 1
        elif args[i] == "--check":
            check = True
        i += 1
    data = build(root)
    text = fmt(data)
    if svg_path:
        with open(svg_path, "w", newline="\n") as f:
            f.write(svg(data))
    if check:
        same = os.path.exists(out_path) and open(out_path, encoding="utf-8").read() == text
        print("up to date" if same else "DIFFERENT from " + out_path)
        sys.exit(0 if same else 1)
    with open(out_path, "w", newline="\n", encoding="utf-8") as f:
        f.write(text)
    print(f"wrote {out_path}: {len(data['districts'])} districts, {len(text)} bytes")
