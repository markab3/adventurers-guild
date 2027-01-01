# Integration check: title screen and floating time controls (cases TTL-01..TTL-12, TC-01..TC-11).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/title_time_controls.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Clicks are real mouse events and touches real screen-touch events pushed into a SubViewport.
# Headless uses the dummy renderer: geometry, nodes and state are real, nothing is drawn.
extends SceneTree

const MIN_TOUCH := 44.0
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func mouse_button(vpc: SubViewport, pos: Vector2, pressed: bool) -> void:
	var e := InputEventMouseButton.new()
	e.button_index = MOUSE_BUTTON_LEFT
	e.pressed = pressed
	e.position = pos
	e.global_position = pos
	if pressed:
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

func click(vpc: SubViewport, pos: Vector2) -> void:
	await mouse_button(vpc, pos, true)
	await mouse_button(vpc, pos, false)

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

func pressed_names(tc: Node) -> Array:
	var names := []
	for n in ["PauseButton", "PlayButton", "FastButton"]:
		if tc.find_child(n, true, false).button_pressed:
			names.append(n)
	return names

func test_title() -> void:
	check("TTL-01", ProjectSettings.get_setting("application/run/main_scene") == "res://scenes/title.tscn", "project main scene is the title scene")
	check("TTL-02", ProjectSettings.get_setting("application/config/name") == "Underhanded Empire", "project display name / window title is 'Underhanded Empire'")
	var presets := FileAccess.get_file_as_string("res://export_presets.cfg")
	check("TTL-03", presets.contains("package/name=\"Underhanded Empire\"") and presets.contains("package/unique_name=\"com.markab3.adventurersguild\""),
		"Android label is 'Underhanded Empire', package id unchanged (com.markab3.adventurersguild)")

	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var title: Control = load("res://scenes/title.tscn").instantiate()
	vpc.add_child(title)
	await process_frame
	await process_frame
	var label: Label = title.find_child("TitleLabel", true, false)
	var ng: Button = title.find_child("NewGameButton", true, false)
	var cg: Button = title.find_child("ContinueButton", true, false)
	check("TTL-04", label != null and label.text == "Underhanded Empire" and label.get_theme_font_size("font_size") >= 40,
		"title text '%s' large (font size %s)" % [label.text if label else "?", label.get_theme_font_size("font_size") if label else "?"])
	check("TTL-05", ng != null and cg != null and ng.text == "New Game" and cg.text == "Continue Game" and ng.size.y >= MIN_TOUCH and cg.size.y >= MIN_TOUCH,
		"New Game and Continue Game present, heights %s / %s (>= %s)" % [ng.size.y, cg.size.y, MIN_TOUCH])
	var vr := Rect2(Vector2.ZERO, Vector2(vpc.size))
	check("TTL-06", vr.encloses(label.get_global_rect()) and vr.encloses(ng.get_global_rect()) and vr.encloses(cg.get_global_rect()),
		"title and buttons inside the viewport (label %s)" % label.get_global_rect())
	check("TTL-07", cg.modulate.a < 1.0 and not cg.disabled, "Continue Game looks disabled (alpha %s) but is pressable" % cg.modulate.a)

	# Continue Game does nothing: still on the title, no scene change.
	var reached := [false]
	title.connect("ContinuePressed", func(): reached[0] = true)
	var nodes_before := title.find_children("*", "", true, false).size()
	await click(vpc, cg.get_global_rect().get_center())
	await process_frame
	check("TTL-08", reached[0] and is_instance_valid(title) and title.is_inside_tree() and title.find_children("*", "", true, false).size() == nodes_before and ng.is_visible_in_tree(),
		"Continue pressed (signal seen), title unchanged, nothing else happened")
	vpc.queue_free()
	await process_frame

	# New Game: a real scene change from the title to the map view (main scene).
	var title2: Node = load("res://scenes/title.tscn").instantiate()
	root.add_child(title2)
	current_scene = title2
	await process_frame
	await process_frame
	title2.find_child("NewGameButton", true, false).emit_signal("pressed")
	await process_frame
	await process_frame
	await process_frame
	current_scene.find_child("StartButton", true, false).emit_signal("pressed")   # the New Game settings screen
	await process_frame
	await process_frame
	await process_frame
	var cs := current_scene
	var map_ok: bool = cs != null and cs.scene_file_path == "res://scenes/main.tscn" and cs.get_node("%MapScreen").visible and cs.get_node("%MapTab").button_pressed
	check("TTL-09", map_ok, "New Game leads to res://scenes/main.tscn with the Map tab and map screen showing (scene: %s)" % [cs.scene_file_path if cs else "none"])
	check("TTL-10", cs != null and cs.find_children("NewGameButton", "", true, false).is_empty() and not is_instance_valid(title2) or title2.is_queued_for_deletion(),
		"the title scene is gone after New Game (no way back, open question)")
	if cs:
		cs.queue_free()
	current_scene = null
	await process_frame

func test_time_controls(size: Vector2i, tag: String) -> void:
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	var tc: Control = scene.get_node("%TimeControls")
	var status: Control = scene.get_node("%StatusBar")
	var mr := map.get_global_rect()
	var tr := tc.get_global_rect()

	# TC-01: floating at the top right of the map, inside it, not in the status bar.
	check("TC-01 " + tag, tc.get_parent() == map and mr.encloses(tr) and tr.position.y - mr.position.y < 12.0 and mr.end.x - tr.end.x < 12.0 and not status.is_ancestor_of(tc),
		"time controls %s inside map %s, at its top right corner, not in the status bar" % [tr, mr])
	# The status bar still holds no buttons (it holds date, gold, wages, infamy).
	check("TC-02 " + tag, status.find_children("*", "Button", true, false).is_empty(), "status bar has no buttons (unchanged)")

	var btns := []
	var size_ok := true
	for n in ["PauseButton", "PlayButton", "FastButton"]:
		var b: Button = tc.find_child(n, true, false)
		btns.append(b)
		if b == null or b.size.x < MIN_TOUCH or b.size.y < MIN_TOUCH:
			size_ok = false
	check("TC-03 " + tag, size_ok, "three buttons, sizes %s (each >= %s)" % [btns.map(func(b): return b.size), MIN_TOUCH])
	check("TC-03b " + tag, tc.mouse_filter == Control.MOUSE_FILTER_STOP and tr.size.x <= 160.0 and tr.size.y <= 62.0 and tr.size.x * tr.size.y < 0.1 * mr.size.x * mr.size.y,
		"hit area %s stops mouse input and covers %.1f%% of the map area" % [tr.size, 100.0 * tr.size.x * tr.size.y / (mr.size.x * mr.size.y)])

	# TC-10 (2026-12-29): no visible box. The control itself has no panel and every button style is empty in every state.
	var styles_ok := tc.find_children("*", "PanelContainer", true, false).is_empty() and not (tc is PanelContainer)
	var style_names := []
	for b in btns:
		for st in ["normal", "hover", "pressed", "hover_pressed", "disabled", "focus"]:
			if not (b.get_theme_stylebox(st) is StyleBoxEmpty):
				styles_ok = false
				style_names.append("%s.%s" % [b.name, st])
	check("TC-10 " + tag, styles_ok, "no panel behind the glyphs and all button styleboxes are StyleBoxEmpty (non-empty: %s)" % [style_names])

	# TC-11: three hit areas, each at least 44 px, on one line (same y and height), evenly spaced, last one at the map's right inset.
	var r0: Rect2 = btns[0].get_global_rect()
	var r1: Rect2 = btns[1].get_global_rect()
	var r2: Rect2 = btns[2].get_global_rect()
	var line_ok: bool = is_equal_approx(r0.position.y, r1.position.y) and is_equal_approx(r1.position.y, r2.position.y) and is_equal_approx(r0.size.y, r1.size.y) and is_equal_approx(r1.size.y, r2.size.y)
	var even_ok: bool = absf((r1.position.x - r0.end.x) - (r2.position.x - r1.end.x)) < 0.5 and absf(r0.size.x - r2.size.x) < 0.5
	var inset_ok: bool = absf((mr.end.x - r2.end.x) - 8.0) < 0.5 and absf((r0.position.y - mr.position.y) - 8.0) < 0.5   # 8 px since 2027-01-01 (was 6)
	check("TC-11 " + tag, line_ok and even_ok and inset_ok and r0.size.x >= MIN_TOUCH and r1.size.x >= MIN_TOUCH and r2.size.x >= MIN_TOUCH,
		"hit areas %s %s %s: one line %s, evenly spaced %s, 6 px inset from the map's top right %s" % [r0, r1, r2, line_ok, even_ok, inset_ok])

	# TC-04: default Pause, exactly one pressed.
	check("TC-04 " + tag, pressed_names(tc) == ["PauseButton"] and int(tc.SpeedValue) == 0, "default: %s, speed %s (Paused = 0)" % [pressed_names(tc), tc.SpeedValue])

	# TC-05: clicking switches, mutually exclusive, state follows (Play = 1, Double = 2).
	await click(vpc, btns[1].get_global_rect().get_center())
	var a: Array = pressed_names(tc)
	var sa := int(tc.SpeedValue)
	await click(vpc, btns[2].get_global_rect().get_center())
	var b2: Array = pressed_names(tc)
	var sb := int(tc.SpeedValue)
	await click(vpc, btns[2].get_global_rect().get_center())   # again: stays selected
	var c2: Array = pressed_names(tc)
	await click(vpc, btns[0].get_global_rect().get_center())
	var d2: Array = pressed_names(tc)
	check("TC-05 " + tag, a == ["PlayButton"] and sa == 1 and b2 == ["FastButton"] and sb == 2 and c2 == ["FastButton"] and d2 == ["PauseButton"] and int(tc.SpeedValue) == 0,
		"Play -> %s/%s, 2x -> %s/%s, 2x again -> %s, Pause -> %s/%s" % [a, sa, b2, sb, c2, d2, tc.SpeedValue])

	# TC-06: a click on a button never selects a district underneath and never moves the map.
	# Put a district under the Play button first.
	var played: Vector2 = btns[1].get_global_rect().get_center() - mr.position
	map.ShowAll()
	var hit: String = map.HitTestId(played)
	var offsets := [Vector2.ZERO, Vector2(150, 150), Vector2(-150, 150), Vector2(-100, 250), Vector2(0, 300)]
	var oi := 0
	while hit == "" and oi < offsets.size():
		map.FocusMap(Vector2(500, 550) + offsets[oi], 1.0)
		hit = map.HitTestId(played)
		oi += 1
	var zoom_before: float = map.ZoomScale
	var probe := Vector2(100, 100)
	var at_before: Vector2 = map.MapToLocal(probe)
	await click(vpc, btns[1].get_global_rect().get_center())
	await mouse_button(vpc, btns[2].get_global_rect().get_center(), true)
	await mouse_move(vpc, btns[2].get_global_rect().get_center() + Vector2(-30, 40), Vector2(-30, 40))
	await mouse_button(vpc, btns[2].get_global_rect().get_center() + Vector2(-30, 40), false)
	var sel := str(map.get("SelectedId"))
	check("TC-06 " + tag, hit != "" and (sel == "" or sel == "<null>") and is_equal_approx(map.ZoomScale, zoom_before) and map.MapToLocal(probe).is_equal_approx(at_before),
		"district under the button: '%s'; after click and drag on buttons: selection '%s', zoom and pan unchanged" % [hit, sel])

	# TC-07: a finger on a button plus a finger on the map is not a pinch (zoom unchanged).
	var bc: Vector2 = btns[1].get_global_rect().get_center()
	var mc := mr.get_center()
	await touch(vpc, 0, bc, true)
	await touch(vpc, 1, mc, true)
	await touch_drag(vpc, 1, mc + Vector2(0, 60), Vector2(0, 60))
	await touch_drag(vpc, 0, bc + Vector2(30, 0), Vector2(30, 0))
	await touch(vpc, 1, mc + Vector2(0, 60), false)
	await touch(vpc, 0, bc + Vector2(30, 0), false)
	check("TC-07 " + tag, is_equal_approx(map.ZoomScale, zoom_before), "no pinch started by a finger on a time button (zoom %s -> %s)" % [zoom_before, map.ZoomScale])

	# TC-08: the map still works next to the controls: tapping a district away from them selects it.
	map.ShowAll()
	var target: Vector2 = Vector2.ZERO
	var tid := ""
	for gx in range(20, int(mr.size.x), 20):
		for gy in range(int(mr.size.y * 0.5), int(mr.size.y), 20):
			var pt := Vector2(gx, gy)
			if tid == "" and map.HitTestId(pt) != "":
				tid = map.HitTestId(pt)
				target = pt
	await click(vpc, mr.position + target)
	check("TC-08 " + tag, tid != "" and str(map.get("SelectedId")) == tid, "tap on district '%s' away from the controls selects it" % tid)

	# TC-09: visible on the map screen only.
	var vis_map: bool = tc.is_visible_in_tree()
	scene.get_node("%GuildTab").button_pressed = true
	var vis_guild: bool = tc.is_visible_in_tree()
	scene.get_node("%HoldingsTab").button_pressed = true
	var vis_hold: bool = tc.is_visible_in_tree()
	scene.get_node("%MapTab").button_pressed = true
	var vis_back: bool = tc.is_visible_in_tree()
	check("TC-09 " + tag, vis_map and not vis_guild and not vis_hold and vis_back, "visible on Map (%s), hidden on Guild (%s) and Holdings (%s), back on Map (%s)" % [vis_map, vis_guild, vis_hold, vis_back])

	vpc.queue_free()
	await process_frame

func _initialize() -> void:
	await test_title()
	await test_time_controls(Vector2i(390, 844), "390x844 (design size)")
	await test_time_controls(Vector2i(360, 640), "360x640 (small phone)")
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
