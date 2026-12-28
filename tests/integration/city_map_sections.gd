# Integration check for docs/integration-tests/city-map.md (cases CMP-01..CMP-06).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/city_map_sections.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Reads the section polygons the main scene actually draws (Polygon2D children of the MapArea node, %MapArea).
extends SceneTree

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
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node_or_null("%MapArea")
	check("CMP-01", map != null, "map area exists")
	if map == null:
		quit(1)
		return
	var sections: Array[Polygon2D] = []
	for c in map.get_children():
		if c is Polygon2D:
			sections.append(c)
	var names: Array = sections.map(func(p): return p.name)
	check("CMP-01", sections.size() >= 2, "map is divided into several sections; found %d: %s" % [sections.size(), names])
	# CMP-02: the owner's named section types are present (market, docks, slums).
	for want in ["Market", "Docks", "Slums"]:
		check("CMP-02 " + want, map.get_node_or_null(want) is Polygon2D, "section '%s' is drawn on the map" % want)
	# CMP-03: sections are valid areas and follow shapes, not a grid.
	for s in sections:
		var poly := s.polygon
		check("CMP-03 " + s.name + " valid", poly.size() >= 3 and abs(_area(poly)) > 1.0, "%d vertices, area %.0f" % [poly.size(), abs(_area(poly))])
		check("CMP-03 " + s.name + " not-grid", not is_axis_aligned_rect(poly), "polygon is not an axis-aligned rectangle (grid cell)")
	# CMP-04: sections do not overlap one another (derived: a map 'divided into sections').
	for i in sections.size():
		for j in range(i + 1, sections.size()):
			var inter := Geometry2D.intersect_polygons(sections[i].polygon, sections[j].polygon)
			check("CMP-04 %s/%s" % [sections[i].name, sections[j].name], inter.is_empty(), "no overlap (%d intersection polygon(s))" % inter.size())
	# CMP-05: every section lies inside the map area at the project design size.
	var area := Rect2(Vector2.ZERO, map.size)
	for s in sections:
		var ok := true
		for p in s.polygon:
			if not area.has_point(p + s.position):
				ok = false
		check("CMP-05 " + s.name, ok, "all vertices inside map area %s" % area)
	# CMP-06: sections are visually distinct (each has its own colour).
	var colours := {}
	for s in sections:
		colours[s.color.to_html()] = true
	check("CMP-06", colours.size() == sections.size(), "%d distinct colours for %d sections" % [colours.size(), sections.size()])
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)

func _area(poly: PackedVector2Array) -> float:
	var a := 0.0
	for i in poly.size():
		var p := poly[i]
		var q := poly[(i + 1) % poly.size()]
		a += p.x * q.y - q.x * p.y
	return a / 2.0
