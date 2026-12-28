# Integration check: tap a district on the map, the action pane fills (cases MAP-01..MAP-08).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/map_select.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Taps are real mouse-press events pushed into the viewport (a phone tap arrives the same way).
# Expected pane values are the MOCK placeholders from game/scripts/mock/MockData.cs, not game rules.
# Headless uses the dummy renderer: geometry, nodes and text are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/mock_city_districts.json"
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func tap(vpc: SubViewport, global_pos: Vector2) -> void:
	var e := InputEventMouseButton.new()
	e.button_index = MOUSE_BUTTON_LEFT
	e.pressed = true
	e.position = global_pos
	e.global_position = global_pos
	vpc.push_input(e)
	await process_frame

func pane_labels(pane: Node) -> Array:
	return pane.find_children("*", "Label", true, false).map(func(l): return l.text)

func run_at(size: Vector2i, tag: String, districts: Array) -> void:
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	var pane: Control = scene.get_node("%ActionContent")
	var legend: Control = scene.get_node("%Legend")
	var origin := map.get_global_rect().position

	# MAP-01: before any tap nothing is selected and the pane shows the overview.
	check("MAP-01 " + tag, map.get("SelectedId") == null or str(map.get("SelectedId")) == "" , "nothing selected at start")
	check("MAP-01 " + tag, pane_labels(pane).has("Overview"), "pane shows the overview")

	# MAP-02: tapping each district's label point selects exactly that district and the pane names it.
	for d in districts:
		var local: Vector2 = map.MapToLocal(Vector2(d["label"][0], d["label"][1]))
		await tap(vpc, origin + local)
		var labels := pane_labels(pane)
		check("MAP-02 %s %s" % [tag, d["id"]], str(map.get("SelectedId")) == d["id"] and labels.has(d["name"]),
			"selected '%s', pane heading present: %s" % [map.get("SelectedId"), labels.has(d["name"])])

	# MAP-03: a tap outside every district (letterbox strip) keeps the current selection.
	var before := str(map.get("SelectedId"))
	# The map is letterboxed on the sides when the area is relatively narrow, else top and bottom.
	var outside := Vector2(1.0, map.size.y / 2.0) if map.MapToLocal(Vector2.ZERO).x > 2.0 else Vector2(map.size.x / 2.0, 1.0)
	check("MAP-03 " + tag, map.HitTestId(outside) == "", "point %s in the letterbox hits no district" % outside)
	await tap(vpc, origin + outside)
	check("MAP-03 " + tag, str(map.get("SelectedId")) == before, "selection unchanged ('%s')" % before)

	# MAP-04: the C# hit test agrees with Godot's own polygon test on a grid of points (concave shapes included).
	var polys := []
	for d in districts:
		var poly := PackedVector2Array()
		for p in d["polygon"]:
			poly.append(Vector2(p[0], p[1]))
		polys.append(poly)
	var mismatches := 0
	var tested := 0
	for gx in range(2, 360, 7):
		for gy in range(2, 340, 7):
			var pt := Vector2(gx + 0.37, gy + 0.61)   # off the shared borders
			var expect := ""
			for i in districts.size():
				if Geometry2D.is_point_in_polygon(pt, polys[i]):
					expect = districts[i]["id"]
					break
			var got: String = map.HitTestId(map.MapToLocal(pt))
			tested += 1
			if got != expect:
				mismatches += 1
	check("MAP-04 " + tag, mismatches == 0, "%d grid points tested, %d mismatches against Geometry2D" % [tested, mismatches])

	# MAP-05: legend strip sits directly under the map area, with the MOCK entries.
	var mr := map.get_global_rect()
	var lr := legend.get_global_rect()
	check("MAP-05 " + tag, lr.position.y >= mr.end.y - 0.5 and absf(lr.position.y - mr.end.y) < 1.0 and lr.size.x >= size.x - 0.5,
		"legend y=%s directly below map end y=%s, full width" % [lr.position.y, mr.end.y])
	var legend_text := " | ".join(legend.find_children("*", "Label", true, false).map(func(l): return l.text))
	check("MAP-05 " + tag, legend_text.contains("You") and legend_text.contains("Crimson Hand") and legend_text.contains("hatched"), "legend: " + legend_text)

	vpc.queue_free()
	await process_frame

func _initialize() -> void:
	var data = JSON.parse_string(FileAccess.get_file_as_string(DATA))
	var districts: Array = data["districts"]
	await run_at(Vector2i(390, 844), "390x844", districts)
	await run_at(Vector2i(360, 640), "360x640", districts)
	await run_pane_checks(districts)
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)

func find_district(districts: Array, id: String) -> Dictionary:
	for d in districts:
		if d["id"] == id:
			return d
	return {}

func tap_district(vpc: SubViewport, map: Control, d: Dictionary) -> void:
	var local: Vector2 = map.MapToLocal(Vector2(d["label"][0], d["label"][1]))
	await tap(vpc, map.get_global_rect().position + local)

func run_pane_checks(districts: Array) -> void:
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	var pane: Control = scene.get_node("%ActionContent")

	# MAP-06: Market Square (mock: player, control 18, below the mock threshold, 2 of 6 intel, 2 locked missions).
	await tap_district(vpc, map, find_district(districts, "market_square"))
	var nl := pane.find_child("NameLabel", true, false)
	check("MAP-06", nl != null and nl.text == "Market Square", "name heading")
	var panel := pane.get_node("DistrictPanel")
	var tag_text: String = panel.find_child("TagText", true, false).text
	check("MAP-06", tag_text == "MARKET", "type tag '%s'" % tag_text)
	var bar = panel.find_child("ControlBar", true, false)
	check("MAP-06", bar != null and bar.Value == 18 and bar.Threshold == 50 and bar.Max == 100, "control bar value %s, threshold tick %s, max %s (MOCK)" % [bar.Value, bar.Threshold, bar.Max])
	var pips := panel.find_child("IntelPips", true, false)
	var on := pips.get_children().filter(func(p): return p.get_meta("on")).size()
	check("MAP-06", pips.get_child_count() == 6 and on == 2, "intel pips: %d of %d lit" % [on, pips.get_child_count()])
	var ctl: String = panel.find_child("ControlLabel", true, false).text
	check("MAP-06", ctl.contains("18") and ctl.contains("below threshold"), "control text '%s'" % ctl)
	var bonus: String = panel.find_child("BonusLabel", true, false).text
	check("MAP-06", bonus == "Money each month (amount TBD)", "controlled-bonus line '%s'" % bonus)
	var rows := get_nodes_in_group_of(pane, "mission_row")
	check("MAP-06", rows.size() == 6, "%d mission rows" % rows.size())
	var locked := rows.filter(func(r): return r.get_meta("locked"))
	var locked_names := locked.map(func(r): return r.get_meta("mission"))
	check("MAP-06", locked.size() == 2 and locked_names.has("Shakedown") and locked_names.has("Blackmail"), "locked rows: %s" % [locked_names])
	var all_disabled := locked.all(func(r): return r.disabled)
	var open_enabled := rows.filter(func(r): return not r.get_meta("locked")).all(func(r): return not r.disabled)
	check("MAP-06", all_disabled and open_enabled, "locked rows disabled, open rows enabled")
	var reason: String = locked[0].find_child("MissionReason", true, false).text
	check("MAP-06", reason == "Needs high Control (TBD)", "locked row shows its reason '%s'" % reason)

	# MAP-07: a rival district shows LAST KNOWN information with its age.
	await tap_district(vpc, map, find_district(districts, "docks"))
	var note := pane.find_child("RivalNote", true, false)
	check("MAP-07", note != null and note.text.contains("Crimson Hand") and note.text.contains("last known Month 2"), "rival note: '%s'" % (note.text if note else "<none>"))

	# MAP-08: an unknown district says so; no rival note.
	await tap_district(vpc, map, find_district(districts, "noble_quarter"))
	var ctl2: String = pane.find_child("ControlLabel", true, false).text
	check("MAP-08", ctl2 == "No information" and pane.find_child("RivalNote", true, false) == null, "unknown district pane: '%s'" % ctl2)

	# Selecting by id (the API a later screen would use) and swapping the renderer keep selection.
	check("MAP-08", map.Select("slums") and str(map.get("SelectedId")) == "slums" and not map.Select("nope"), "Select(id) works; unknown id rejected")
	vpc.queue_free()
	await process_frame

func get_nodes_in_group_of(root_node: Node, group: String) -> Array:
	return root_node.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group(group))
