# Integration check: touch scrolling on every list (cases TS-01..TS-16).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/touch_scroll.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner report 2026-12-31 (docs/features/main-ui.md): swiping up on the content of the New Game screen did nothing, only the
# scroll bar scrolled, "elsewhere too"; the owner wants it fluid and usable. Chosen (owner may change): a drag anywhere on the
# content scrolls, momentum after release, a tap of 12 px or less still presses a button, a drag that starts on a button scrolls
# and does not press it, a thin scroll bar that shows only while moving.
# HONEST LIMIT: the events are synthetic. A real finger is a ScreenTouch/ScreenDrag plus a mouse Godot emulates from it (device -1);
# headless has no OS touch, so this script pushes both, the way the engine does on a phone. Feel, speed, friction and the look of
# the bar are NOT verified here; they need a phone.
extends SceneTree

var failures := 0
var vp: SubViewport
var clock := 1.0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames(n := 2) -> void:
	for i in n:
		await process_frame

# ---- synthetic fingers ----
# One finger as the engine delivers it: the touch event and the emulated mouse (device -1).
func finger_down(p: Vector2, index := 0) -> void:
	var t := InputEventScreenTouch.new(); t.index = index; t.pressed = true; t.position = p
	vp.push_input(t)
	if index == 0:
		var m := InputEventMouseButton.new(); m.button_index = MOUSE_BUTTON_LEFT; m.pressed = true; m.position = p; m.global_position = p
		m.button_mask = MOUSE_BUTTON_MASK_LEFT; m.device = -1
		vp.push_input(m)
	await process_frame

func finger_move(p: Vector2, from: Vector2, index := 0) -> void:
	var d := InputEventScreenDrag.new(); d.index = index; d.position = p; d.relative = p - from
	vp.push_input(d)
	if index == 0:
		var m := InputEventMouseMotion.new(); m.position = p; m.global_position = p; m.relative = p - from; m.button_mask = MOUSE_BUTTON_MASK_LEFT; m.device = -1
		vp.push_input(m)
	await process_frame

func finger_up(p: Vector2, index := 0) -> void:
	var t := InputEventScreenTouch.new(); t.index = index; t.pressed = false; t.position = p
	vp.push_input(t)
	if index == 0:
		var m := InputEventMouseButton.new(); m.button_index = MOUSE_BUTTON_LEFT; m.pressed = false; m.position = p; m.global_position = p; m.device = -1
		vp.push_input(m)
	await process_frame

func tap_finger(p: Vector2) -> void:
	await finger_down(p)
	await finger_up(p)

# Drags the finger by dy pixels in steps of `step` px, 16 ms apart on the scroller's test clock; lifts at the end unless hold.
func drag_finger(scroll: Control, from: Vector2, dy: float, step := 10.0, hold := false) -> Vector2:
	var p := from
	await finger_down(p)
	var n := int(absf(dy) / step)
	for i in n:
		var q := p + Vector2(0, signf(dy) * step)
		clock += 0.016
		scroll.ClockOverride = clock
		await finger_move(q, p)
		p = q
	if not hold:
		clock += 0.016
		scroll.ClockOverride = clock
		await finger_up(p)
	return p

# Adds a tall empty filler to the scroll content so the area overflows (the MOCK lists are short); returns the filler.
func overflow(scroll: Control, height := 2000) -> Control:
	var content: Control = scroll.get_child(0)
	var f := Control.new(); f.name = "TestFiller"; f.custom_minimum_size = Vector2(0, height); f.mouse_filter = Control.MOUSE_FILTER_PASS
	content.add_child(f)
	return f

# Scrolls so that the top of `ctrl` sits a little below the top of the scroll area (the real list is short on a phone).
func bring_into_view(scroll: ScrollContainer, ctrl: Control) -> void:
	await process_frame   # a scroll change lays the children out on the next frame
	await process_frame
	scroll.scroll_vertical = maxi(0, int(ctrl.get_global_rect().position.y - scroll.get_global_rect().position.y) + scroll.scroll_vertical - 4)
	await process_frame
	await process_frame

func max_scroll(scroll: ScrollContainer) -> int:
	var bar := scroll.get_v_scroll_bar()
	return int(bar.max_value - bar.page)

# A point on the scroll area that is a plain row/label, not the bar (left part, vertical middle).
func row_point(scroll: Control) -> Vector2:
	var r := scroll.get_global_rect()
	return Vector2(r.position.x + 30, r.position.y + r.size.y * 0.5)

func stone_scrolls(node: Node) -> Array:
	return node.find_children("*", "ScrollContainer", true, false)

func stops_not_buttons(scroll: Node) -> Array:
	var bad := []
	var stack := [scroll]
	while not stack.is_empty():
		var n: Node = stack.pop_back()
		for c in n.get_children(true):
			stack.append(c)
		if n == scroll or n is ScrollBar:
			continue
		if n is Control and n.mouse_filter == Control.MOUSE_FILTER_STOP and not (n is BaseButton or n is LineEdit or n is TextEdit):
			bad.append("%s (%s, parent %s)" % [scroll.get_path_to(n), n.get_class(), n.get_parent().get_class()])
	return bad

func scene_main() -> Control:
	var s: Control = load("res://scenes/main.tscn").instantiate()
	vp.add_child(s)
	await frames()
	return s

func _initialize() -> void:
	vp = SubViewport.new()
	vp.size = Vector2i(390, 844)
	root.add_child(vp)

	# ---------- TS-01: the cause, shown on a plain Godot 4.3 ScrollContainer ----------
	var probe := ScrollContainer.new(); probe.size = Vector2(390, 500); probe.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	vp.add_child(probe)
	var pbox := VBoxContainer.new(); pbox.size_flags_horizontal = Control.SIZE_EXPAND_FILL; probe.add_child(pbox)
	var stop_panel := PanelContainer.new(); stop_panel.custom_minimum_size = Vector2(0, 200)   # a PanelContainer defaults to Stop
	var pass_panel := PanelContainer.new(); pass_panel.mouse_filter = Control.MOUSE_FILTER_PASS; pass_panel.custom_minimum_size = Vector2(0, 200)
	pbox.add_child(stop_panel); pbox.add_child(pass_panel)
	var seen := {"stop": 0, "pass": 0, "scroll": 0}
	var is_mouse := func(ev: InputEvent) -> bool: return ev is InputEventMouseButton or ev is InputEventMouseMotion
	stop_panel.gui_input.connect(func(ev): if is_mouse.call(ev): seen["stop"] += 1)
	pass_panel.gui_input.connect(func(ev): if is_mouse.call(ev): seen["pass"] += 1)
	probe.gui_input.connect(func(ev): if is_mouse.call(ev): seen["scroll"] += 1)
	await frames()
	var pp := stop_panel.get_global_rect().get_center()
	await finger_down(pp)
	await finger_move(pp + Vector2(0, -40), pp)
	await finger_up(pp + Vector2(0, -40))
	check("TS-01", seen["stop"] >= 2 and seen["scroll"] == 0, "a drag on a Stop panel inside a stock ScrollContainer: the panel saw %d mouse events, the container %d (cause a: Stop children take the whole gesture)" % [seen["stop"], seen["scroll"]])
	var pp2 := pass_panel.get_global_rect().get_center() - Vector2(0, probe.scroll_vertical)
	seen["scroll"] = 0
	await finger_down(pp2)
	await finger_move(pp2 + Vector2(0, -40), pp2)
	await finger_up(pp2 + Vector2(0, -40))
	check("TS-01", seen["scroll"] >= 2 and probe.scroll_vertical == 0, "on a Pass panel the container gets the events (%d) but the stock container still does not scroll here: its touch path needs DisplayServer.is_touchscreen_available() (%s) and a press it sees (cause c); scroll_vertical stays %d" % [seen["scroll"], DisplayServer.is_touchscreen_available(), probe.scroll_vertical])
	probe.queue_free()
	await frames()

	# ---------- main scene ----------
	var scene := await scene_main()
	var all_scrolls := stone_scrolls(scene)

	# TS-02: every scroll area in the game is a StoneScroll (no plain ScrollContainer left), and none has a Stop node that is not a button.
	# (The popup list of the DEBUG rival picker is an engine OptionButton popup, not a game scroll area: skipped.)
	all_scrolls = all_scrolls.filter(func(s): return not ("@PopupMenu" in str(s.get_path())))
	var plain := all_scrolls.filter(func(s): return s.get_script() == null)
	check("TS-02", plain.is_empty() and all_scrolls.size() >= 5, "%d scroll areas in the main scene, %d plain ScrollContainers: %s" % [all_scrolls.size(), plain.size(), plain.map(func(s): return str(s.get_path()))])
	var bad_all := []
	for s in all_scrolls:
		bad_all.append_array(stops_not_buttons(s))
	check("TS-02", bad_all.is_empty(), "MouseFilter audit of the main scene scroll areas (Stop only on buttons and text boxes): %s" % [bad_all])

	# TS-03: the scroll bar is thin (6 px), semi-transparent and hidden at rest.
	var pane_scroll: Control = scene.get_node("%ActionContent").get_parent()
	check("TS-03", pane_scroll.get_script() != null and pane_scroll.get_v_scroll_bar().get_combined_minimum_size().x == 6.0, "action pane scroll bar width %s px (chosen 6)" % [pane_scroll.get_v_scroll_bar().get_combined_minimum_size().x])
	check("TS-03", pane_scroll.BarAlpha == 0.0 and pane_scroll.get_v_scroll_bar().modulate.a == 0.0, "hidden at rest (alpha %s)" % [pane_scroll.get_v_scroll_bar().modulate.a])

	# TS-04: drag on a row (not the bar) scrolls each list screen; main tabs first, with the list made long.
	var screens := {"Guild": "%GuildTab", "Hires": "%HiresTab", "Holdings": "%HoldingsTab", "Events": "%EventsTab"}
	for name in screens:
		scene.get_node(screens[name]).button_pressed = true
		await frames()
		var screen: Control = scene.get_node("%" + name + "Screen")
		var sc: Control = screen.find_child("Scroll", true, false)
		overflow(sc)
		await frames()
		sc.scroll_vertical = 0
		await frames()
		var start: int = sc.scroll_vertical
		clock += 5.0
		await drag_finger(sc, row_point(sc), -120.0, 10.0)
		check("TS-04", sc.scroll_vertical > start + 80, "%s: dragging up 120 px on a row scrolled from %d to %d" % [name, start, sc.scroll_vertical])
		# Finger down content follows: dragging down scrolls back.
		sc.Advance(5.0)
		var mid: int = sc.scroll_vertical
		clock += 5.0
		await drag_finger(sc, row_point(sc), 60.0, 10.0)
		check("TS-04", sc.scroll_vertical < mid, "%s: dragging down scrolls back (%d to %d)" % [name, mid, sc.scroll_vertical])
		sc.Advance(5.0)
	scene.get_node("%MapTab").button_pressed = true
	await frames()

	# TS-05: the action pane on the map scrolls the same way, and a drag on the map still belongs to the map (pane scroll unchanged).
	var ap_filler := overflow(pane_scroll)
	await frames()
	pane_scroll.scroll_vertical = 0
	clock += 5.0
	await drag_finger(pane_scroll, row_point(pane_scroll), -100.0)
	check("TS-05", pane_scroll.scroll_vertical > 60, "action pane scrolled by a drag on its content: %d" % pane_scroll.scroll_vertical)
	pane_scroll.Advance(5.0)
	var before: int = pane_scroll.scroll_vertical
	var map_area: Control = scene.get_node("%MapArea")
	var mp := map_area.get_global_rect().get_center()
	clock += 5.0
	await drag_finger(pane_scroll, mp, -100.0)
	check("TS-05", pane_scroll.scroll_vertical == before and not pane_scroll.Dragging, "a drag that starts on the map leaves the pane alone (%d)" % pane_scroll.scroll_vertical)
	ap_filler.queue_free()
	await frames()

	# TS-06: a tap still presses a button inside a scroll area (the map tabs are outside; use the Hires Hire buttons? use a fresh New Game screen below),
	# here: a tap on the running-missions toggle (a Button under the pane) and the Events badge-free tab bar are outside scrolls. Use the level-up arrow in the Guild list.
	scene.get_node("%GuildTab").button_pressed = true
	await frames()
	var guild: Control = scene.get_node("%GuildScreen")
	var gscroll: Control = guild.find_child("Scroll", true, false)
	gscroll.scroll_vertical = 0
	await frames()
	var arrow: Button = guild.find_child("LevelUpButton", true, false)
	var tapped := {"n": 0}
	arrow.pressed.connect(func(): tapped["n"] += 1)
	var ap := arrow.get_global_rect().get_center()
	await tap_finger(ap)
	await frames()
	check("TS-06", tapped["n"] == 1 or guild.find_child("LevelUpScreen", true, false) != null, "a tap on the level-up arrow inside the Guild scroll pressed it (%d press, level-up screen %s)" % [tapped["n"], guild.find_child("LevelUpScreen", true, false) != null])

	# TS-07: the level-up screen scrolls by a drag, its Save and Cancel stay pinned.
	var lu := guild.find_child("LevelUpScreen", true, false)
	if lu != null:
		var lus: Control = lu.find_child("Scroll", true, false)
		check("TS-07", lus.get_script() != null, "level-up list is a StoneScroll")
		var cancel: Control = lu.find_child("CancelButton", true, false)
		var cancel_before := cancel.get_global_rect()
		lus.scroll_vertical = 0
		await frames()
		clock += 5.0
		await drag_finger(lus, row_point(lus), -150.0)
		check("TS-07", lus.scroll_vertical > 100 and cancel.get_global_rect() == cancel_before, "level-up list scrolled to %d by a drag; Cancel did not move (%s)" % [lus.scroll_vertical, cancel.get_global_rect() == cancel_before])
		bad_all = stops_not_buttons(lus)
		check("TS-02", bad_all.is_empty(), "MouseFilter audit of the level-up list: %s" % [bad_all])
		lus.Advance(5.0)
		# TS-08: a drag that starts on a skill row (a Button) scrolls and does not press it; a tap presses it.
		lus.scroll_vertical = 0
		await frames()
		var rows: Array = lu.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("skill_row") and not b.disabled)
		var target: Button = rows[0]
		var pressed := {"n": 0}
		target.pressed.connect(func(): pressed["n"] += 1)
		var tp := target.get_global_rect().get_center()
		clock += 5.0
		await drag_finger(lus, tp, -100.0)
		check("TS-08", lus.scroll_vertical > 60 and pressed["n"] == 0, "a drag starting on a skill button scrolled (%d) and did not press it (%d presses)" % [lus.scroll_vertical, pressed["n"]])
		lus.Advance(5.0)
		lus.scroll_vertical = 0
		await frames()
		await tap_finger(target.get_global_rect().get_center())
		check("TS-08", pressed["n"] == 1, "a tap on the same skill button presses it once (%d)" % pressed["n"])
		var cancel_btn: Button = lu.find_child("CancelButton", true, false)
		cancel_btn.emit_signal("pressed")
		await frames()
	else:
		check("TS-07", false, "the level-up screen did not open from the arrow")

	# TS-09: mission dialog: list scrolls by drag, Cancel and Start pinned, a tick box (row button) taps, a drag from a row does not pick it.
	scene.get_node("%MapTab").button_pressed = true
	await frames()
	scene.get_node("%MapScreen").OpenMissionDialog("Gather Intel", "market")
	await frames()
	var dlg := scene.find_child("MissionDialog", true, false)
	var dscroll: Control = dlg.find_child("CharacterScroll", true, false)
	check("TS-09", dscroll.get_script() != null, "mission dialog character list is a StoneScroll")
	bad_all = stops_not_buttons(dscroll)
	check("TS-02", bad_all.is_empty(), "MouseFilter audit of the mission dialog list: %s" % [bad_all])
	overflow(dscroll, 1500)
	await frames()
	var footer: Control = dlg.find_child("Footer", true, false)
	var foot_before := footer.get_global_rect()
	var mrow: Button = dlg.find_child("Row_doran", true, false)
	dscroll.scroll_vertical = 0
	await frames()
	await bring_into_view(dscroll, mrow)   # the list is short on a phone: bring the row into view first
	var rp := mrow.get_global_rect().intersection(dscroll.get_global_rect()).get_center()
	var s0: int = dscroll.scroll_vertical
	clock += 5.0
	await drag_finger(dscroll, rp, -120.0)
	check("TS-09", dscroll.scroll_vertical > s0 + 80 and not mrow.button_pressed, "a drag starting on a character row scrolled the dialog list (%d) and did not pick the character" % dscroll.scroll_vertical)
	check("TS-09", footer.get_global_rect() == foot_before and dlg.find_child("CancelButton", true, false).get_global_rect().end.y <= 844, "Cancel and Start stay pinned in the footer while the list scrolls")
	dscroll.Advance(5.0)
	await bring_into_view(dscroll, mrow)
	var tpt := mrow.get_global_rect().intersection(dscroll.get_global_rect()).get_center()
	print("INFO TS-09: tap at %s row %s scroll %s sv %d max %d" % [tpt, mrow.get_global_rect(), dscroll.get_global_rect(), dscroll.scroll_vertical, max_scroll(dscroll)])
	await tap_finger(tpt)
	check("TS-09", mrow.button_pressed, "a tap on the character row still picks the character (tick box works)")
	# TS-10: the dialog is modal: a drag on it does not scroll the action pane under it.
	var pane_before: int = pane_scroll.scroll_vertical
	var f2 := overflow(pane_scroll)
	await frames()
	clock += 5.0
	await drag_finger(pane_scroll, dlg.find_child("TeamLabel", true, false).get_global_rect().get_center(), -80.0)
	check("TS-10", pane_scroll.scroll_vertical == pane_before and not pane_scroll.Dragging, "a drag on the open mission dialog does not scroll the action pane below it (%d)" % pane_scroll.scroll_vertical)
	f2.queue_free()
	dlg.find_child("CancelButton", true, false).emit_signal("pressed")
	await frames()

	# TS-11: momentum: keeps moving after the release, slows and stops; touching again stops it at once; the content never passes its ends.
	scene.get_node("%HiresTab").button_pressed = true
	await frames()
	var hs: Control = scene.get_node("%HiresScreen").find_child("Scroll", true, false)
	hs.scroll_vertical = 0
	await frames()
	clock += 5.0
	# Fast flick: 9 steps of 14 px at 16 ms = about 875 px/s.
	var endp := await drag_finger(hs, row_point(hs), -126.0, 14.0)
	var at_release: int = hs.scroll_vertical
	check("TS-11", hs.Coasting and hs.Speed > 300.0, "after a fast flick it coasts (speed %.0f px/s)" % hs.Speed)
	for i in 10:
		hs.Advance(0.016)
	var later: int = hs.scroll_vertical
	check("TS-11", later > at_release + 20, "momentum moved the content after the release: %d to %d" % [at_release, later])
	var v1: float = hs.Speed
	for i in 10:
		hs.Advance(0.016)
	check("TS-11", hs.Speed < v1, "friction slows it (%.0f to %.0f px/s)" % [v1, hs.Speed])
	for i in 400:
		hs.Advance(0.016)
	check("TS-11", not hs.Coasting and hs.Speed == 0.0, "it stops by itself (speed %.1f)" % hs.Speed)
	var final_pos: int = hs.scroll_vertical
	hs.Advance(1.0)
	check("TS-11", hs.scroll_vertical == final_pos, "and stays stopped at %d" % final_pos)
	# A slow drag that rests before lifting has no momentum.
	hs.scroll_vertical = 0
	await frames()
	clock += 5.0
	var ep := await drag_finger(hs, row_point(hs), -60.0, 6.0, true)
	clock += 0.5
	hs.ClockOverride = clock
	await finger_up(ep)
	check("TS-11", not hs.Coasting, "a finger that rested before lifting leaves no momentum")
	# Touch to stop: flick, then touch a button while it glides; it stops at once and the button is not pressed.
	hs.scroll_vertical = 0
	await frames()
	clock += 5.0
	await drag_finger(hs, row_point(hs), -126.0, 14.0)
	hs.Advance(0.016)
	check("TS-11", hs.Coasting, "gliding again")
	var hire: Button = scene.get_node("%HiresScreen").find_children("*", "Button", true, false).filter(func(b): return b.is_visible_in_tree() and hs.get_global_rect().encloses(b.get_global_rect()))[0]
	var hp := {"n": 0}
	hire.pressed.connect(func(): hp["n"] += 1)
	await tap_finger(hire.get_global_rect().get_center())
	check("TS-11", not hs.Coasting and hs.Speed == 0.0 and hp["n"] == 0, "touching a gliding list stops it at once (speed %.0f) and that touch pressed no button (%d)" % [hs.Speed, hp["n"]])
	# End clamp.
	hs.scroll_vertical = 0
	await frames()
	clock += 5.0
	await drag_finger(hs, row_point(hs), -240.0, 24.0)
	for i in 600:
		hs.Advance(0.016)
	check("TS-11", hs.scroll_vertical <= max_scroll(hs) and hs.scroll_vertical >= 0, "never past the end: %d of %d" % [hs.scroll_vertical, max_scroll(hs)])

	# TS-12: the scroll bar still works, shows while moving and fades; it is draggable while shown.
	var bar: VScrollBar = hs.get_v_scroll_bar()
	hs.scroll_vertical = 0
	await frames()
	hs.scroll_vertical = 40
	hs.Advance(0.05)
	check("TS-12", hs.BarAlpha > 0.0 and bar.mouse_filter == Control.MOUSE_FILTER_STOP, "the bar fades in while the content moves (alpha %.2f)" % hs.BarAlpha)
	check("TS-12", hs.BarAlpha <= StoneScrollBarMax(), "the bar is semi-transparent (alpha %.2f, at most 0.55)" % hs.BarAlpha)
	await frames()
	var grab := Vector2(bar.get_global_rect().position.x + 3.0, bar.get_global_rect().position.y + bar.get_global_rect().size.y * 0.1)
	var gp := grab
	var ev := InputEventMouseButton.new(); ev.button_index = MOUSE_BUTTON_LEFT; ev.pressed = true; ev.position = gp; ev.global_position = gp; ev.button_mask = MOUSE_BUTTON_MASK_LEFT
	vp.push_input(ev)
	await process_frame
	var bar_before: int = hs.scroll_vertical
	for i in 5:
		var mv := InputEventMouseMotion.new(); mv.position = gp + Vector2(0, 20 * (i + 1)); mv.global_position = mv.position; mv.relative = Vector2(0, 20); mv.button_mask = MOUSE_BUTTON_MASK_LEFT
		vp.push_input(mv)
		await process_frame
	var up := InputEventMouseButton.new(); up.button_index = MOUSE_BUTTON_LEFT; up.pressed = false; up.position = gp + Vector2(0, 100); up.global_position = up.position
	vp.push_input(up)
	await process_frame
	check("TS-12", hs.scroll_vertical > bar_before, "dragging the bar itself still scrolls (%d to %d)" % [bar_before, hs.scroll_vertical])
	hs.Advance(3.0)
	check("TS-12", hs.BarAlpha == 0.0 and bar.mouse_filter == Control.MOUSE_FILTER_IGNORE, "after a pause the bar has faded out (alpha %.2f)" % hs.BarAlpha)

	# TS-13: desktop mouse drag works like a finger (real mouse, device 0).
	hs.scroll_vertical = 0
	await frames()
	var mp0 := row_point(hs)
	var md := InputEventMouseButton.new(); md.button_index = MOUSE_BUTTON_LEFT; md.pressed = true; md.position = mp0; md.global_position = mp0; md.button_mask = MOUSE_BUTTON_MASK_LEFT
	vp.push_input(md)
	await process_frame
	for i in 6:
		clock += 0.016
		hs.ClockOverride = clock
		var mm := InputEventMouseMotion.new(); mm.position = mp0 + Vector2(0, -20 * (i + 1)); mm.global_position = mm.position; mm.relative = Vector2(0, -20); mm.button_mask = MOUSE_BUTTON_MASK_LEFT
		vp.push_input(mm)
		await process_frame
	var mu := InputEventMouseButton.new(); mu.button_index = MOUSE_BUTTON_LEFT; mu.pressed = false; mu.position = mp0 + Vector2(0, -120); mu.global_position = mu.position
	vp.push_input(mu)
	await process_frame
	check("TS-13", hs.scroll_vertical > 60, "mouse drag on a row scrolled to %d" % hs.scroll_vertical)
	hs.Advance(10.0)

	# TS-14: a tap of 12 px or less is a tap, more than 12 px is a drag.
	var tap_btn: Button = hire
	hs.scroll_vertical = 0
	await frames()
	hp["n"] = 0
	var c0 := tap_btn.get_global_rect().get_center()
	await finger_down(c0)
	await finger_move(c0 + Vector2(0, 8), c0)
	await finger_up(c0 + Vector2(0, 8))
	check("TS-14", hp["n"] == 1 and hs.scroll_vertical == 0, "an 8 px wobble is still a tap: pressed %d, scrolled %d" % [hp["n"], hs.scroll_vertical])
	hp["n"] = 0
	overflow(hs)   # the hire rebuilt the list, the filler went with it
	await frames()
	c0 = hs.get_global_rect().get_center()
	await finger_down(c0)
	await finger_move(c0 + Vector2(0, -20), c0)
	await finger_move(c0 + Vector2(0, -40), c0 + Vector2(0, -20))
	await finger_up(c0 + Vector2(0, -40))
	check("TS-14", hp["n"] == 0 and hs.scroll_vertical != 0, "a 40 px move is a drag: pressed %d, scrolled %d" % [hp["n"], hs.scroll_vertical])
	hs.Advance(10.0)

	# TS-15: a second finger is ignored (the scroller never takes a pinch).
	hs.scroll_vertical = 0
	await frames()
	clock += 5.0
	await finger_down(row_point(hs), 0)
	await finger_down(row_point(hs) + Vector2(60, 0), 1)
	var sv: int = hs.scroll_vertical
	await finger_move(row_point(hs) + Vector2(60, -40), row_point(hs) + Vector2(60, 0), 1)
	await finger_up(row_point(hs) + Vector2(60, -40), 1)
	await finger_up(row_point(hs), 0)
	check("TS-15", hs.scroll_vertical == sv, "moving a second finger does not scroll (%d)" % hs.scroll_vertical)
	hs.Advance(10.0)

	# TS-16: result card scroll box and the running-missions list use the component and pass the audit.
	scene.SetSpeed(1)
	for i in 32:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)
	await frames(3)
	print("INFO TS-16: month cards showing %d, queued %d, result cards %d" % [scene.get_tree().get_nodes_in_group("month_end_toast").size(), scene.get_node("%ResultToasts").QueuedMonthCardCount(), scene.get_tree().get_nodes_in_group("result_toast").size()])
	for i in 6:   # a mission result card from the MOCK start may be in front of the queued month-end card: dismiss until it shows
		var dismiss := scene.get_node("%ResultToasts").find_child("DismissButton", true, false)
		if dismiss == null or not scene.get_tree().get_nodes_in_group("month_end_toast").is_empty():
			break
		print("INFO TS-16: dismissing %s" % dismiss.get_parent().get_parent().name)
		dismiss.emit_signal("pressed")
		await frames(2)
	await frames(2)
	print("INFO TS-16: after: month cards %d, queued %d, result cards %d" % [scene.get_tree().get_nodes_in_group("month_end_toast").size(), scene.get_node("%ResultToasts").QueuedMonthCardCount(), scene.get_tree().get_nodes_in_group("result_toast").size()])
	for card in scene.get_tree().get_nodes_in_group("month_end_toast"):
		print("INFO TS-16: month card labels: ", card.find_children("*", "Label", true, false).map(func(l): return l.text))
	var rs := scene.find_child("RewardScroll", true, false)
	if rs != null:
		check("TS-16", rs.get_script() != null and stops_not_buttons(rs).is_empty(), "month-end card reward box is a StoneScroll with no stray Stop node")
		var rf := overflow(rs, 600)
		await frames()
		clock += 5.0
		await drag_finger(rs, rs.get_global_rect().get_center() - Vector2(rs.size.x * 0.3, 0), -60.0)
		check("TS-16", rs.scroll_vertical > 30, "reward box scrolled by a drag (%d)" % rs.scroll_vertical)
	else:
		print("INFO TS-16: no month-end card with a reward box showed (RewardScroll not found)")
	var running: Control = scene.find_child("RunningScroll", true, false)
	check("TS-16", running != null and running.get_script() != null and stops_not_buttons(running).is_empty(), "running-missions list is a StoneScroll with no stray Stop node")

	# ---------- New Game settings screen ----------
	scene.queue_free()
	await frames()
	var ng: Control = load("res://scenes/new_game_settings.tscn").instantiate()
	vp.add_child(ng)
	await frames(3)
	var ns: Control = ng.find_child("Scroll", true, false)
	check("TS-17", ns.get_script() != null, "New Game screen uses the StoneScroll")
	var ng_bad := stops_not_buttons(ns)
	check("TS-02", ng_bad.is_empty(), "MouseFilter audit of the New Game screen (section panels must not stop the drag): %s" % [ng_bad])
	# Many items: the map list gets 20 more entries (the custom city files of a player with many cities).
	var maplist := ng.find_child("MapList", true, false)
	for i in 20:
		var b := Button.new(); b.name = "ExtraMap_%d" % i; b.text = "Extra city %d" % i; b.custom_minimum_size = Vector2(0, 44)
		maplist.add_child(b)
	await frames(3)
	check("TS-17", max_scroll(ns) > 300, "New Game content is taller than the screen (%d px to scroll)" % max_scroll(ns))
	var start_btn: Control = ng.find_child("StartButton", true, false)
	var back_btn: Control = ng.find_child("BackButton", true, false)
	var start_before := start_btn.get_global_rect()
	# The owner's swipe: a finger on a section panel (not the bar, not a button) swipes up.
	var section: Control = ng.find_child("Enemy_guildsSection", true, false)
	var sp := Vector2(section.get_global_rect().position.x + 6, section.get_global_rect().position.y + 6)
	var hit: Control = ns.HitTest(sp)
	check("TS-17", hit != null and section.is_ancestor_of(hit) and not (hit is BaseButton), "the swipe starts on the section panel, not on a button (%s)" % [hit])
	ns.scroll_vertical = 0
	clock += 5.0
	await drag_finger(ns, sp, -150.0)
	check("TS-17", ns.scroll_vertical > 100, "swiping up on the New Game content scrolled it to %d (owner report)" % ns.scroll_vertical)
	check("TS-17", start_btn.get_global_rect() == start_before and not ns.is_ancestor_of(start_btn) and not ns.is_ancestor_of(back_btn) and start_btn.get_global_rect().end.y <= 844.0, "Start and Back stay pinned below the scroll area (Start at %s)" % [start_btn.get_global_rect()])
	ns.Advance(10.0)
	# Tap and drag on the Enemies plus button.
	ns.scroll_vertical = 0
	await frames()
	var plus: Button = ng.find_child("EnemiesPlus", true, false)
	var label: Label = ng.find_child("EnemiesValue", true, false)
	var n0 := int(label.text)
	await tap_finger(plus.get_global_rect().get_center())
	var n1 := int(label.text)
	check("TS-18", n1 == n0 + 1, "a tap on the Enemies + button inside the scroll area still presses it (%d to %d)" % [n0, n1])
	clock += 5.0
	await drag_finger(ns, plus.get_global_rect().get_center(), -100.0)
	check("TS-18", int(label.text) == n1 and ns.scroll_vertical > 60, "a drag that starts on the + button scrolls (%d) and does not press it (%d)" % [ns.scroll_vertical, int(label.text)])
	ns.Advance(10.0)
	# A drag that starts on the seed text box scrolls too, with the box focused or not.
	ns.scroll_vertical = 0
	await frames()
	var seed_edit: LineEdit = ng.find_child("SeedEdit", true, false)
	if seed_edit == null:
		seed_edit = ng.find_children("*", "LineEdit", true, false)[-1]
	seed_edit.grab_focus()
	await frames()
	ns.ensure_control_visible(seed_edit)
	await frames()
	var before_kb: int = ns.scroll_vertical
	clock += 5.0
	await drag_finger(ns, Vector2(ns.get_global_rect().position.x + 6, ns.get_global_rect().position.y + ns.size.y * 0.4), 60.0)
	check("TS-19", ns.scroll_vertical < before_kb or before_kb == 0, "with a text box focused (on-screen keyboard open on a phone) a drag still scrolls (%d to %d)" % [before_kb, ns.scroll_vertical])

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)

func StoneScrollBarMax() -> float:
	return 0.55
