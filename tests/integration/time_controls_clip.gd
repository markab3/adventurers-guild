# Integration check: the floating time controls are never cut off or covered (cases TCC-01..TCC-06).
# Bug report 2027-01-01: "Time buttons are cut off at the top." Cause: the map renderer adds its drawing layers as
# children of the map view after the TimeControls node, and a later sibling paints over an earlier one.
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/time_controls_clip.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Headless uses the dummy renderer: nothing is drawn, so the checks are on real layout, real child order (which decides
# the paint order) and glyph rectangles bounded from TimeGlyph's drawing code (pause bars up to 18 x 1.18 tall, underline
# bar up to 13 x 1.18 + 3 below the centre, centre 2 px above the middle of the 48 px area, shadow 1.5 px).
# The tap-outside-the-controls case is covered by title_time_controls.gd TC-08 (a real click on the map next to them).
extends SceneTree

const MARGIN := 8.0
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

# A bound on what a glyph can ink (pressed scale 1.18, shadow, selected underline), in global space.
func ink_rect(button: Control) -> Rect2:
	var glyph: Control = button.get_node("Glyph")   # drawn centred in the Glyph control's own size, not the button's
	var c := glyph.size / 2.0 - Vector2(0, 2)
	return Rect2(glyph.get_global_rect().position + c + Vector2(-14.0, -13.0), Vector2(29.0, 33.0))

# What can be seen of the map area: its rect cut by every clipping ancestor and the viewport.
func visible_rect(map: Control, viewport_size: Vector2) -> Rect2:
	var r := map.get_global_rect()
	var n: Node = map
	while n is Control:
		if (n as Control).clip_contents:
			r = r.intersection((n as Control).get_global_rect())
		n = n.get_parent()
	return r.intersection(Rect2(Vector2.ZERO, viewport_size))

func load_main(size: Vector2i) -> Array:
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	for i in 4:
		await process_frame
	return [vpc, scene]

func glyph_checks(scene: Control, size: Vector2i, tag: String, notch: float) -> void:
	var map: Control = scene.get_node("%MapArea")
	var tc: Control = scene.get_node("%TimeControls")
	var status: Control = scene.get_node("%StatusBar")
	var vis := visible_rect(map, Vector2(size))
	var buttons := []
	for n in ["PauseButton", "PlayButton", "FastButton"]:
		buttons.append(tc.find_child(n, true, false))

	var fits := true
	var worst_top := 1.0e9
	var worst_right := 1.0e9
	var detail := []
	for b in buttons:
		var ink := ink_rect(b)
		var hit: Rect2 = b.get_global_rect()
		worst_top = minf(worst_top, minf(ink.position.y - vis.position.y, hit.position.y - vis.position.y))
		worst_right = minf(worst_right, minf(vis.end.x - ink.end.x, vis.end.x - hit.end.x))
		if not vis.encloses(ink) or not vis.encloses(hit):
			fits = false
		detail.append("%s ink %s" % [b.name, ink])
	check("TCC-01 " + tag, fits and worst_top >= MARGIN and worst_right >= MARGIN,
		"glyph ink and hit areas inside the visible map rect %s; margin top %.1f, right %.1f (each >= %s); %s" % [vis, worst_top, worst_right, MARGIN, detail])

	# TCC-06: each glyph control fills its 48 px button (it was 0 x 0, so glyphs were drawn centred on the button's top left corner).
	var fill_ok := buttons.all(func(b): return b.get_node("Glyph").get_global_rect().is_equal_approx(b.get_global_rect()))
	check("TCC-06 " + tag, fill_ok, "glyph rects equal their button rects: %s" % [buttons.map(func(b): return [b.get_node("Glyph").get_global_rect(), b.get_global_rect()])])

	var sizes_ok := buttons.all(func(b): return absf(b.size.x - 48.0) < 0.01 and absf(b.size.y - 48.0) < 0.01)
	check("TCC-02 " + tag, sizes_ok and absf(tc.size.x - 144.0) < 0.01 and absf(tc.size.y - 48.0) < 0.01 and tc.mouse_filter == Control.MOUSE_FILTER_STOP,
		"three 48 x 48 touch areas in a %s control that stops input only inside itself" % [tc.size])

	# Paint order: later siblings paint over earlier ones, so the time controls must be the last child.
	var names := []
	for c in map.get_children():
		names.append(c.name)
	check("TCC-03 " + tag, tc.get_parent() == map and tc.get_index() == map.get_child_count() - 1 and map.get_child_count() > 3,
		"TimeControls is the last (top-most) of %d children of MapArea: %s" % [map.get_child_count(), names])

	# Nothing between status bar and map area, and a notch pushes both down together.
	var sr := status.get_global_rect()
	var mr := map.get_global_rect()
	check("TCC-04 " + tag, absf(mr.position.y - sr.end.y) < 0.5 and sr.position.y >= notch - 0.5 and tc.get_global_rect().position.y >= sr.end.y + MARGIN - 0.5,
		"status bar %s, map %s directly below it, controls start %.1f px under the status bar (top inset %s)" % [sr, mr, tc.get_global_rect().position.y - sr.end.y, notch])

func test_size(size: Vector2i, tag: String) -> void:
	var loaded := await load_main(size)
	var vpc: SubViewport = loaded[0]
	var scene: Control = loaded[1]
	await glyph_checks(scene, size, tag, 0.0)

	# TCC-05: still top-most after the renderer is swapped (its layers are removed and added again).
	var map: Control = scene.get_node("%MapArea")
	var tc: Control = scene.get_node("%TimeControls")
	map.UseFlatRenderer(true)
	await process_frame
	await process_frame
	var flat_ok: bool = tc.get_index() == map.get_child_count() - 1
	map.UseFlatRenderer(false)
	await process_frame
	await process_frame
	var coastal_ok: bool = tc.get_index() == map.get_child_count() - 1 and map.get_child_count() > 3
	check("TCC-05 " + tag, flat_ok and coastal_ok, "TimeControls last after switching to the flat renderer (%s) and back (%s)" % [flat_ok, coastal_ok])

	vpc.queue_free()
	await process_frame

func test_notch(size: Vector2i, tag: String) -> void:
	var loaded := await load_main(size)
	var vpc: SubViewport = loaded[0]
	var scene: Control = loaded[1]
	var safe: MarginContainer = scene.get_node("%Safe")
	# What Main.ApplySafeArea sets on a phone with a 48 px notch or status bar.
	safe.add_theme_constant_override("margin_top", 48)
	for i in 3:
		await process_frame
	await glyph_checks(scene, size, tag + " +48 px top inset", 48.0)
	vpc.queue_free()
	await process_frame

func _initialize() -> void:
	for s in [Vector2i(360, 740), Vector2i(390, 844), Vector2i(412, 915)]:
		await test_size(s, "%dx%d" % [s.x, s.y])
	await test_notch(Vector2i(390, 844), "390x844")
	await test_notch(Vector2i(360, 740), "360x740")
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
