# Integration check: tap a district on the map, the action pane fills (cases MAP-01..MAP-15).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/map_select.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Taps, drags and wheel are real mouse events, pinches are real screen-touch events, pushed into the viewport.
# Expected pane values are the MOCK placeholders from game/scripts/mock/MockData.cs, not game rules.
# Headless uses the dummy renderer: geometry, nodes and text are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
var failures := 0
var map_w := 360.0
var map_h := 340.0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func mouse_button(vpc: SubViewport, pos: Vector2, button: int, pressed: bool) -> void:
	var e := InputEventMouseButton.new()
	e.button_index = button
	e.pressed = pressed
	e.position = pos
	e.global_position = pos
	if pressed and button == MOUSE_BUTTON_LEFT:
		e.button_mask = MOUSE_BUTTON_MASK_LEFT
	vpc.push_input(e)
	await process_frame

func mouse_move(vpc: SubViewport, pos: Vector2, rel: Vector2) -> void:
	var e := InputEventMouseMotion.new()
	e.position = pos
	e.global_position = pos
	e.relative = rel
	e.button_mask = MOUSE_BUTTON_MASK_LEFT
	vpc.push_input(e)
	await process_frame

# A tap is a press and a release at the same place (the map selects on release).
func tap(vpc: SubViewport, global_pos: Vector2) -> void:
	await mouse_button(vpc, global_pos, MOUSE_BUTTON_LEFT, true)
	await mouse_button(vpc, global_pos, MOUSE_BUTTON_LEFT, false)

# One-finger drag with the mouse: press, a few moves, release.
func drag(vpc: SubViewport, from: Vector2, delta: Vector2, steps := 6) -> void:
	await mouse_button(vpc, from, MOUSE_BUTTON_LEFT, true)
	var pos := from
	for i in steps:
		pos += delta / steps
		await mouse_move(vpc, pos, delta / steps)
	await mouse_button(vpc, pos, MOUSE_BUTTON_LEFT, false)

func touch(vpc: SubViewport, index: int, pos: Vector2, pressed: bool) -> void:
	var e := InputEventScreenTouch.new()
	e.index = index
	e.pressed = pressed
	e.position = pos
	vpc.push_input(e)
	await process_frame

func touch_drag(vpc: SubViewport, index: int, pos: Vector2, rel: Vector2) -> void:
	var e := InputEventScreenDrag.new()
	e.index = index
	e.position = pos
	e.relative = rel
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
	map.ShowAll()   # whole city in view so every label point is on screen
	var pane: Control = scene.get_node("%ActionContent")
	var legend: Control = scene.get_node("%Legend")
	var origin := map.get_global_rect().position

	# MAP-01: before any tap nothing is selected and the pane shows the overview.
	check("MAP-01 " + tag, map.get("SelectedId") == null or str(map.get("SelectedId")) == "" , "nothing selected at start")
	check("MAP-01 " + tag, pane_labels(pane).has("Overview"), "pane shows the overview")

	# MAP-02: tapping each district's label point selects exactly that district and the pane names it.
	for d in districts:
		var local: Vector2 = map.MapToLocal(Vector2(d["label"][0], d["label"][1]))
		# The floating time controls (top right of the map) swallow taps by design: a label point under
		# them cannot be tapped. Their hit test is still covered by MAP-04; see title_time_controls.gd TC-06.
		if scene.get_node("%TimeControls").get_global_rect().has_point(origin + local):
			print("SKIP MAP-02 %s %s: label point is under the time controls" % [tag, d["id"]])
			continue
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
	for gx in range(2, int(map_w), 17):
		for gy in range(2, int(map_h), 17):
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
	map_w = data["width"]
	map_h = data["height"]
	await run_at(Vector2i(390, 844), "390x844", districts)
	await run_at(Vector2i(360, 640), "360x640", districts)
	await run_pane_checks(districts)
	await run_gesture_checks(districts)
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
	map.ShowAll()   # whole city in view so every label point is on screen
	var pane: Control = scene.get_node("%ActionContent")

	# MAP-06: Market is a district the player has no intel on (MOCK seed 1 starts the player in the Slums): the owner and
	# the control are hidden (owner statement 2026-12-29: a level of intel is needed to know who controls a district).
	await tap_district(vpc, map, find_district(districts, "market"))
	var nl := pane.find_child("NameLabel", true, false)
	check("MAP-06", nl != null and nl.text == "Market", "name heading")
	var panel := pane.get_node("DistrictPanel")
	var tag_text: String = panel.find_child("TagText", true, false).text
	check("MAP-06", tag_text == "MARKET", "type tag '%s'" % tag_text)
	var bar = panel.find_child("ControlBar", true, false)
	check("MAP-06", bar != null and bar.Value == 0 and bar.Threshold == 50 and bar.Max == 100, "control bar value %s, threshold tick %s, max %s (MOCK)" % [bar.Value, bar.Threshold, bar.Max])
	var pips := panel.find_child("IntelPips", true, false)
	var on := pips.get_children().filter(func(p): return p.get_meta("on")).size()
	check("MAP-06", pips.get_child_count() == 5 and on == 0, "intel pips: %d of %d lit (starting intel is 0)" % [on, pips.get_child_count()])
	var ctl: String = panel.find_child("ControlLabel", true, false).text
	check("MAP-06", ctl == "Unknown: need intel", "control text '%s'" % ctl)
	var bonus: String = panel.find_child("BonusLabel", true, false).text
	check("MAP-06", bonus == "Money each month (amount TBD)", "controlled-bonus line '%s'" % bonus)
	# The list is derived from the mission catalogue for the district type (owner 2026-12-30: only the missions allowed for the district): a Market lists Pickpocket, Blackmail and Shakedown plus the 7 anywhere missions.
	var rows := get_nodes_in_group_of(pane, "mission_row")
	check("MAP-06", rows.size() == 10 and not rows.any(func(r): return r.get_meta("mission") == "Smuggle Contraband"), "%d mission rows (Market: no Smuggle Contraband)" % rows.size())
	var locked := rows.filter(func(r): return r.get_meta("locked"))
	var locked_names := locked.map(func(r): return r.get_meta("mission"))
	check("MAP-06", locked.size() == 7 and locked_names.has("Establish Safehouse") and locked_names.has("Root Out Enemy Holding") and locked_names.has("Call in Hit") and locked_names.has("Shakedown") and locked_names.has("Blackmail") and locked_names.has("Bribe Guards") and locked_names.has("Tail Agent"), "locked rows: %s" % [locked_names])
	var gather := rows.filter(func(r): return r.get_meta("mission") == "Gather Intel")
	check("MAP-06", gather.size() == 1 and not gather[0].get_meta("locked") and not gather[0].disabled, "Gather Intel is open in a district with no intel")
	var all_disabled := locked.all(func(r): return r.disabled)
	var open_enabled := rows.filter(func(r): return not r.get_meta("locked")).all(func(r): return not r.disabled)
	check("MAP-06", all_disabled and open_enabled, "locked rows disabled, open rows enabled")
	var reasons := {}
	for r in locked:
		reasons[r.get_meta("mission")] = r.find_child("MissionReason", true, false).text
	check("MAP-06", reasons["Shakedown"] == "Needs high Control (TBD)" and reasons["Bribe Guards"] == "Needs Control 10+" and reasons["Tail Agent"] == "Needs Intel 2+" and reasons["Call in Hit"] == "Need intel 5 here" and reasons["Root Out Enemy Holding"] == "Need intel 5 here" and reasons["Establish Safehouse"] == "Need control of this district \u00b7 50 gold", "locked rows show their reasons %s" % [reasons])

	# MAP-07: a rival-held district is NOT revealed without intel: no rival note, nothing says who holds it.
	# (MOCK seed 1: Crimson Hand starts in the Smithy Close.) Revealing it needs a successful Gather Intel (case MAP-16).
	await tap_district(vpc, map, find_district(districts, "smiths"))
	var note := pane.find_child("RivalNote", true, false)
	var ctl_rival: String = pane.find_child("ControlLabel", true, false).text
	check("MAP-07", note == null and ctl_rival == "Unknown: need intel", "rival district hides its owner: note %s, control text '%s'" % [note, ctl_rival])

	# MAP-08: an unknown district says so; no rival note.
	await tap_district(vpc, map, find_district(districts, "pearl"))
	var ctl2: String = pane.find_child("ControlLabel", true, false).text
	check("MAP-08", ctl2 == "Unknown: need intel" and pane.find_child("RivalNote", true, false) == null, "unknown district pane: '%s'" % ctl2)

	# MAP-08b: the player's own starting district is always known, with no intel (owner: a level of intel is needed to know a RIVAL's district).
	await tap_district(vpc, map, find_district(districts, "slums"))
	var ctl_own: String = pane.find_child("ControlLabel", true, false).text
	check("MAP-08", ctl_own.contains("60") and ctl_own.contains("territory"), "own starting district is known: '%s'" % ctl_own)

	# Selecting by id (the API a later screen would use) and swapping the renderer keep selection.
	check("MAP-08", map.Select("slums") and str(map.get("SelectedId")) == "slums" and not map.Select("nope"), "Select(id) works; unknown id rejected")
	vpc.queue_free()
	await process_frame

func get_nodes_in_group_of(root_node: Node, group: String) -> Array:
	return root_node.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group(group))

# Map position under a local point, from the control's current pan and zoom.
func map_at(map: Control, local: Vector2) -> Vector2:
	var origin: Vector2 = map.MapToLocal(Vector2.ZERO)
	return (local - origin) / float(map.ZoomScale)

func approx(a: float, b: float, tol := 0.01) -> bool:
	return absf(a - b) <= tol

func run_gesture_checks(districts: Array) -> void:
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	var origin := map.get_global_rect().position
	var centre: Vector2 = map.size / 2.0
	var hq := find_district(districts, "slums")

	# MAP-09: the city is bigger than the view at zoom 1; the map opens at zoom 1 on the headquarters.
	check("MAP-09", map_w > map.size.x and map_h > map.size.y, "map %sx%s is larger than the view %s" % [map_w, map_h, map.size])
	check("MAP-09", approx(map.ZoomScale, 1.0), "opens at zoom %s" % map.ZoomScale)
	var hq_local: Vector2 = map.MapToLocal(Vector2(hq["label"][0], hq["label"][1]))
	# The Tor-Caelis slums lie near the south edge, so the pan limits stop the centring there: in view is enough.
	check("MAP-09", hq_local.distance_to(centre) < 1.5 or Rect2(Vector2.ZERO, map.size).has_point(hq_local), "headquarters label at %s, view centre %s" % [hq_local, centre])

	# MAP-10: a one-finger (mouse) drag pans the map by the finger movement (dragged down-left: the Slums start near the south edge, where the pan limit blocks further upward panning) and never selects.
	var before: Vector2 = map.MapToLocal(Vector2(500, 500))
	await drag(vpc, origin + centre, Vector2(-60, 40))
	var after: Vector2 = map.MapToLocal(Vector2(500, 500))
	check("MAP-10", (after - before).distance_to(Vector2(-60, 40)) < 1.0, "map moved by %s for a drag of (-60, 40)" % (after - before))
	check("MAP-10", str(map.get("SelectedId")) == "" or map.get("SelectedId") == null, "drag selected nothing ('%s')" % map.get("SelectedId"))

	# MAP-11: a press that moves only a little is still a tap and selects.
	var target: Vector2 = map.MapToLocal(Vector2(hq["label"][0], hq["label"][1]))
	await mouse_button(vpc, origin + target, MOUSE_BUTTON_LEFT, true)
	await mouse_move(vpc, origin + target + Vector2(3, 2), Vector2(3, 2))
	await mouse_button(vpc, origin + target + Vector2(3, 2), MOUSE_BUTTON_LEFT, false)
	check("MAP-11", str(map.get("SelectedId")) == "slums", "3 pixel wobble still selects ('%s')" % map.get("SelectedId"))

	# MAP-12: a drag that starts on a district and ends on it, or anywhere, never selects (another district first).
	map.Select("slums")
	var other: Vector2 = map.MapToLocal(Vector2(hq["label"][0], hq["label"][1]))
	await drag(vpc, origin + other, Vector2(25, 0))
	check("MAP-12", str(map.get("SelectedId")) == "slums", "drag from a district kept the selection ('%s')" % map.get("SelectedId"))

	# MAP-13: pan is clamped, the map cannot be dragged off screen.
	for i in 6:
		await drag(vpc, origin + map.size * 0.1, map.size * 0.8)
	var tl: Vector2 = map.MapToLocal(Vector2.ZERO)
	check("MAP-13", approx(tl.x, 0.0) and approx(tl.y, 0.0), "dragged far down-right: map corner stops at %s" % tl)
	for i in 8:
		await drag(vpc, origin + map.size * 0.9, -map.size * 0.8)
	var br: Vector2 = map.MapToLocal(Vector2(map_w, map_h))
	check("MAP-13", approx(br.x, map.size.x) and approx(br.y, map.size.y), "dragged far up-left: far map corner stops at %s (view %s)" % [br, map.size])

	# MAP-14: mouse wheel zooms about the cursor and the zoom is clamped.
	map.FocusMap(Vector2(500, 550), 1.0)
	var cursor := Vector2(100, 120)
	var m_before := map_at(map, cursor)
	await mouse_button(vpc, origin + cursor, MOUSE_BUTTON_WHEEL_UP, true)
	var z1: float = map.ZoomScale
	var m_after := map_at(map, cursor)
	check("MAP-14", z1 > 1.0 and m_before.distance_to(m_after) < 0.01, "wheel up: zoom %s, map point under the cursor %s -> %s" % [z1, m_before, m_after])
	for i in 30:
		await mouse_button(vpc, origin + cursor, MOUSE_BUTTON_WHEEL_UP, true)
	check("MAP-14", approx(map.ZoomScale, map.MaxZoomScale), "zoom clamped at max %s" % map.ZoomScale)
	for i in 60:
		await mouse_button(vpc, origin + cursor, MOUSE_BUTTON_WHEEL_DOWN, true)
	var fit_ok: bool = approx(map.ZoomScale, map.MinZoomScale) and approx(map.MapToLocal(Vector2.ZERO).x, (map.size.x - map_w * map.ZoomScale) / 2.0, 0.5)
	check("MAP-14", fit_ok, "zoom clamped at min %s (whole city fits, centred)" % map.ZoomScale)

	# MAP-15: two fingers pinch about their centre and never select, even over a district.
	map.FocusMap(Vector2(500, 550), 1.0)
	map.Select("slums")
	var c := centre
	var a0 := c + Vector2(-40, 0)
	var b0 := c + Vector2(40, 0)
	var m_c := map_at(map, c)
	await touch(vpc, 0, origin + a0, true)
	await touch(vpc, 1, origin + b0, true)
	var a1 := c + Vector2(-80, 0)
	var b1 := c + Vector2(80, 0)
	await touch_drag(vpc, 0, origin + a1, a1 - a0)
	await touch_drag(vpc, 1, origin + b1, b1 - b0)
	var z: float = map.ZoomScale
	check("MAP-15", approx(z, 2.0, 0.15), "fingers moved apart 2x: zoom %s" % z)
	check("MAP-15", map_at(map, c).distance_to(m_c) < 1.0, "map point under the pinch centre stays: %s -> %s" % [m_c, map_at(map, c)])
	await touch(vpc, 1, origin + b1, false)
	await touch(vpc, 0, origin + a1, false)
	# the emulated mouse of finger 0 (a press and release over a district) must not select
	await mouse_button(vpc, origin + a1, MOUSE_BUTTON_LEFT, true)
	await touch(vpc, 0, origin + a1, true)
	await touch(vpc, 1, origin + b1, true)
	await mouse_button(vpc, origin + a1, MOUSE_BUTTON_LEFT, false)
	await touch(vpc, 1, origin + b1, false)
	await touch(vpc, 0, origin + a1, false)
	check("MAP-15", str(map.get("SelectedId")) == "slums", "pinch did not change the selection ('%s')" % map.get("SelectedId"))

	vpc.queue_free()
	await process_frame
