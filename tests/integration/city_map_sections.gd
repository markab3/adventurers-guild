# Integration check for docs/integration-tests/city-map.md (cases CMP-01..CMP-06).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/city_map_sections.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# The map is now DATA: the districts are read from the same MOCK file the scene loads
# (res://data/mock_city_districts.json, format in docs/design/data-model.md). The scene's map area
# (%MapArea) must exist and be the MapView that draws them.
extends SceneTree

const DATA := "res://data/mock_city_districts.json"

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func is_axis_aligned_rect(poly: PackedVector2Array) -> bool:
	if poly.size() != 4:
		return false
	for i in poly.size():
		var a := poly[i]
		var b := poly[(i + 1) % poly.size()]
		if not (is_equal_approx(a.x, b.x) or is_equal_approx(a.y, b.y)):
			return false
	return true

func _initialize() -> void:
	var data = JSON.parse_string(FileAccess.get_file_as_string(DATA))
	check("CMP-01", data is Dictionary and data.get("districts") is Array, "district data file parses")
	if not (data is Dictionary):
		quit(1)
		return
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node_or_null("%MapArea")
	check("CMP-01", map != null and map.has_method("HitTestId"), "map area exists and is the MapView")

	var ids := []
	var names := []
	var polys := []
	for d in data["districts"]:
		ids.append(d["id"])
		names.append(d["name"])
		var poly := PackedVector2Array()
		for p in d["polygon"]:
			poly.append(Vector2(p[0], p[1]))
		polys.append(poly)
	check("CMP-01", ids.size() >= 2, "map is divided into several sections; found %d: %s" % [ids.size(), ids])
	# CMP-11: the owner asked for a much larger city, at least 20 zones (2026-12-28), bigger than the view at zoom 1.
	check("CMP-11", ids.size() >= 20, "%d districts (at least 20 wanted)" % ids.size())
	check("CMP-11", float(data["width"]) > map.size.x * 2.0 and float(data["height"]) > map.size.y * 2.0, "map %sx%s vs view %s" % [data["width"], data["height"], map.size])
	# CMP-02: the owner's named section types are present (market, docks, slums, temple district).
	for want in ["market_square", "docks", "slums", "temple_district"]:
		check("CMP-02 " + want, ids.has(want), "section '%s' is in the district data" % want)
	# CMP-03: sections are valid areas and follow shapes, not a grid.
	var w: float = data["width"]
	var h: float = data["height"]
	for i in ids.size():
		var poly: PackedVector2Array = polys[i]
		check("CMP-03 " + ids[i] + " valid", poly.size() >= 3 and abs(_area(poly)) > 1.0, "%d vertices, area %.0f" % [poly.size(), abs(_area(poly))])
		check("CMP-03 " + ids[i] + " not-grid", not is_axis_aligned_rect(poly), "polygon is not an axis-aligned rectangle (grid cell)")
		check("CMP-03 " + ids[i] + " fillable", not Geometry2D.triangulate_polygon(poly).is_empty(), "polygon triangulates, so it can be filled")
	# CMP-04: sections do not overlap one another (derived: a map 'divided into sections').
	for i in ids.size():
		for j in range(i + 1, ids.size()):
			var inter := Geometry2D.intersect_polygons(polys[i], polys[j])
			var big := inter.filter(func(q): return abs(_area(q)) > 0.5)
			check("CMP-04 %s/%s" % [ids[i], ids[j]], big.is_empty(), "no overlap (%d intersection polygon(s) with area > 0.5)" % big.size())
	# CMP-05: every section lies inside the map's coordinate space.
	var area := Rect2(Vector2.ZERO, Vector2(w, h))
	for i in ids.size():
		var ok := true
		for p in polys[i]:
			if not area.grow(0.01).has_point(p):
				ok = false
		check("CMP-05 " + ids[i], ok, "all vertices inside map space %s" % area)
	# CMP-06: sections are distinct (own id and display name). Fill colour now depends on owner state, not on the section.
	var uniq_ids := {}
	var uniq_names := {}
	for i in ids.size():
		uniq_ids[ids[i]] = true
		uniq_names[names[i]] = true
	check("CMP-06", uniq_ids.size() == ids.size() and uniq_names.size() == names.size(), "%d distinct ids and %d distinct names for %d sections" % [uniq_ids.size(), uniq_names.size(), ids.size()])
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)

func _area(poly: PackedVector2Array) -> float:
	var a := 0.0
	for i in poly.size():
		var p := poly[i]
		var q := poly[(i + 1) % poly.size()]
		a += p.x * q.y - q.x * p.y
	return a / 2.0
