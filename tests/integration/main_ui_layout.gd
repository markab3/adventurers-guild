# Integration check for docs/integration-tests/main-ui.md (cases MUI-01..MUI-10, MUI-16, MUI-17).
# Layout: thin status bar on top, content area, five-button tab bar at the bottom (portrait).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/main_ui_layout.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# This replaces the old left-map / right-panel test, which the owner superseded (2026-12-26).
extends SceneTree

const MIN_TOUCH := 44.0
const SCREENS := ["%MapScreen", "%GuildScreen", "%HiresScreen", "%HoldingsScreen", "%EventsScreen"]
const TABS := ["%MapTab", "%GuildTab", "%HiresTab", "%HoldingsTab", "%EventsTab"]

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func run_at(size: Vector2i, tag: String) -> void:
	# SubViewport of exact size so the project's window stretch does not change the size under test.
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var status: Control = scene.get_node_or_null("%StatusBar")
	var content: Control = scene.get_node_or_null("%Content")
	var tabbar: Control = scene.get_node_or_null("%TabBar")
	var ok := status != null and content != null and tabbar != null
	check("MUI-01 " + tag, ok, "status bar, content area and tab bar nodes exist")
	if not ok:
		vpc.queue_free()
		return
	var sr := status.get_global_rect()
	var cr := content.get_global_rect()
	var tr := tabbar.get_global_rect()
	check("MUI-02 " + tag, sr.position.y < cr.position.y and cr.position.y < tr.position.y,
		"order top to bottom: status y=%s, content y=%s, tabs y=%s" % [sr.position.y, cr.position.y, tr.position.y])
	check("MUI-03 " + tag, sr.end.y <= cr.position.y + 0.5 and cr.end.y <= tr.position.y + 0.5,
		"no overlap: status end %s <= content y %s, content end %s <= tabs y %s" % [sr.end.y, cr.position.y, cr.end.y, tr.position.y])
	var vp := Rect2(Vector2.ZERO, Vector2(size))
	check("MUI-04 " + tag, vp.encloses(sr) and vp.encloses(cr) and vp.encloses(tr),
		"all three inside viewport %s (status %s, content %s, tabs %s)" % [vp, sr, cr, tr])
	check("MUI-05 " + tag, sr.size.y <= 50.0 and sr.size.x >= size.x - 0.5,
		"status bar is thin (height %s <= 50; headless text metrics are inflated, see docs) and full width (%s)" % [sr.size.y, sr.size.x])

	# MUI-17: the ten infamy pips (4 px wide, no gap) fit the thin status bar next to date, gold and wages: no item
	# leaves the bar, the row's minimum width is not wider than the viewport, nothing overlaps. Display only: the 44 px rule does not apply.
	var row: Control = status.get_node("Row")
	var fit_ok := row.get_combined_minimum_size().x <= size.x
	var spans := []
	for c in row.get_children():
		if c is Control and c.visible:
			var r: Rect2 = c.get_global_rect()
			if r.position.x < sr.position.x - 0.5 or r.end.x > sr.end.x + 0.5 or r.position.y < sr.position.y - 0.5 or r.end.y > sr.end.y + 0.5:
				fit_ok = false
			if not spans.is_empty() and r.position.x < spans[-1] - 0.5:
				fit_ok = false
			spans.append(r.end.x)
	var pip_row: Control = scene.get_node("%Pips")
	var pip_ok := pip_row.get_child_count() == 10 and pip_row.get_theme_constant("separation") == 0
	for p in pip_row.get_children():
		if p.size.x != 4.0 or not sr.encloses(p.get_global_rect()):
			pip_ok = false
	check("MUI-17 " + tag, fit_ok and pip_ok, "10 pips 4 px wide, gap 0: row needs %s of %s px, last item ends at %s (bar ends %s), all inside the bar" % [row.get_combined_minimum_size().x, size.x, spans[-1], sr.end.x])

	# MUI-06: five tab buttons, each at least 44 px high, side by side.
	var tab_ok := true
	var heights := []
	var last_x := -1.0
	for t in TABS:
		var b: Button = scene.get_node_or_null(t)
		if b == null or b.size.y < MIN_TOUCH or b.global_position.x <= last_x:
			tab_ok = false
		else:
			last_x = b.global_position.x
			heights.append(b.size.y)
	check("MUI-06 " + tag, tab_ok, "5 tab buttons, left to right, heights %s (>= %s)" % [heights, MIN_TOUCH])

	# MUI-18: the five tabs fit the screen width with their full labels (nothing clipped, no horizontal overflow): each button is at least as wide as
	# its own text needs, and the row needs no more than the viewport. Checked at 360, 390 and 1080 px wide.
	var tab_row: Control = scene.get_node("%TabBar").get_node("Row")
	var fits := tab_row.get_combined_minimum_size().x <= size.x
	var widths := []
	for t in TABS:
		var b: Button = scene.get_node(t)
		var font := b.get_theme_font("font")
		var need := font.get_string_size(b.text, HORIZONTAL_ALIGNMENT_LEFT, -1, b.get_theme_font_size("font_size")).x
		widths.append("%s %d/%d" % [b.text, b.size.x, ceil(need)])
		if b.size.x < need or not tabbar.get_global_rect().encloses(b.get_global_rect()):
			fits = false
	check("MUI-18 " + tag, fits, "tab widths (button/needed by label): %s; row needs %d of %d px" % [widths, tab_row.get_combined_minimum_size().x, size.x])

	# MUI-07: selecting a tab shows exactly that screen. Setting button_pressed drives the same toggle path as a tap.
	var switch_ok := true
	var detail := []
	for i in TABS.size():
		var b: Button = scene.get_node(TABS[i])
		b.button_pressed = true
		var visible_names := []
		for j in SCREENS.size():
			var s: Control = scene.get_node(SCREENS[j])
			if s.visible:
				visible_names.append(s.name)
			if s.visible != (i == j):
				switch_ok = false
		detail.append("%s -> %s" % [b.name, visible_names])
	check("MUI-07 " + tag, switch_ok, "one screen visible per tab: %s" % [detail])
	scene.get_node("%MapTab").button_pressed = true
	vpc.queue_free()
	await process_frame

func _initialize() -> void:
	# Since 2026-12-28 the game launches on the title screen; New Game enters res://scenes/main.tscn (tested in title_time_controls.gd).
	check("MUI-08", ProjectSettings.get_setting("application/run/main_scene") == "res://scenes/title.tscn" and FileAccess.file_exists("res://scenes/main.tscn"), "project main scene is the title res://scenes/title.tscn; the map view scene res://scenes/main.tscn exists")
	check("MUI-09", ProjectSettings.get_setting("display/window/size/viewport_width") == 390
		and ProjectSettings.get_setting("display/window/size/viewport_height") == 844
		and ProjectSettings.get_setting("display/window/handheld/orientation") == 1
		and ProjectSettings.get_setting("display/window/stretch/mode") == "canvas_items"
		and ProjectSettings.get_setting("display/window/stretch/aspect") == "expand"
		and ProjectSettings.get_setting("rendering/renderer/rendering_method") == "gl_compatibility",
		"portrait, 390x844, canvas_items, expand, Compatibility renderer")
	await run_at(Vector2i(390, 844), "390x844 (design size)")
	await run_at(Vector2i(360, 640), "360x640 (small phone)")
	await run_at(Vector2i(1080, 2340), "1080x2340 (tall phone)")

	# MUI-10: status bar shows the MOCK values (labels are filled from MockData).
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	var gold: Label = scene.get_node("%GoldLabel")
	var wages: Label = scene.get_node("%WagesLabel")
	var date: Label = scene.get_node("%DateLabel")
	var pips: Control = scene.get_node("%Pips")
	check("MUI-10", gold.text.contains("1,240") and wages.text.contains("140") and date.text == "1 January 1312" and scene.get_node_or_null("%MonthLabel") == null and pips.get_child_count() == 10,
		"status bar text: '%s' '%s' '%s', %d pips (gold, wages MOCK; infamy cap 10, owner; date is the game clock; old MONTH item gone)" % [gold.text, wages.text, date.text, pips.get_child_count()])
	var lit := pips.get_children().filter(func(p): return p.get_meta("on")).size()
	check("MUI-16", lit == 0, "infamy starts at 0: %d of %d pips lit (owner 2026-12-30)" % [lit, pips.get_child_count()])
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
