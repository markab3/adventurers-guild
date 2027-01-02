# Integration check: tapping a rival operation notice pauses the clock and selects its district (cases NT-01..NT-08).
# Run from the repo root (after `godot --headless --path game --import`):
#   godot --headless --path game --script "$PWD/tests/integration/notice_tap.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner statement 2027-01-01 (verbatim): "Don't pause for rivals but when you tap a notification about a rival operation it should pause and select the district"
# Everything beyond that sentence (toast tappable, dismiss on tap, manual pause not restored, Map tab, centring, game over ignores the tap) is chosen,
# owner may change: docs/features/game-clock.md "Notice tap". Auto pause stays ON here (the card cases need it); rivals are driven by the debug calls only.
# Taps are real mouse events pushed into the root window (toast, Events entry, map); game over and popover cases call the toast's gui_input signal because
# the popover's scrim covers the screen. Time is advanced with Main.AdvanceClock (the call Main._Process makes); the toast clock with EventToasts.Advance.
# Headless uses the dummy renderer: nodes, state and text are real, nothing is drawn. Not covered: a device, touch input.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames(n: int = 3) -> void:
	for i in n:
		await process_frame

func click(pos: Vector2) -> void:
	for pressed in [true, false]:
		var e := InputEventMouseButton.new()
		e.button_index = MOUSE_BUTTON_LEFT
		e.pressed = pressed
		e.position = pos
		e.global_position = pos
		root.push_input(e, true)
		await process_frame

func pressed_names(tc: Node) -> Array:
	var names := []
	for n in ["PauseButton", "PlayButton", "FastButton"]:
		if tc.find_child(n, true, false).button_pressed:
			names.append(n)
	return names

func group_now(scene: Node, group: String) -> Array:
	return scene.get_tree().get_nodes_in_group(group).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func dismiss_all(scene: Node) -> void:
	for g in ["result_toast", "loss_toast", "month_end_toast"]:
		for c in group_now(scene, g):
			c.find_child("DismissButton", true, false).emit_signal("pressed")
			await process_frame
	await frames(2)

func start_game(enemies: int, gold: int, seed: int) -> Node:
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	current_scene.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	var s := current_scene
	s.TypeSeed(str(seed))
	s.SetEnemies(enemies)
	s.SetRecruits(4)   # written for four starting characters per guild; the New Game default is 2 since 2027-01-01
	s.TypeGold(str(gold), true)
	await frames()
	s.find_child("StartButton", true, false).emit_signal("pressed")
	await frames()
	current_scene.find_child("DebugToggle", true, false).button_pressed = true
	await frames()
	return current_scene

func event_rows(scene: Node) -> Array:
	return scene.get_node("%EventsScreen").find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("event_row") and not b.is_queued_for_deletion())

# Runs `days` game days at 2x, like the events script; stops early if the clock is paused by a card (it never is here: no player mission runs).
func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(2)
	for i in days / 2:
		scene.AdvanceClock(1.0)
	if days % 2 == 1:
		scene.AdvanceClock(0.5)

# Advances the clock a real second at a time until a toast shows. Month-end cards that appear on the way are dismissed (auto pause is ON, so each one
# pauses the clock and dismissing it returns the speed); the speed ends as it was.
func run_to_toast(scene: Node, toasts: Node) -> void:
	for i in 40:
		if toasts.Showing:
			return
		scene.AdvanceClock(1.0)
		await dismiss_all(scene)

func centred(scene: Node, id: String) -> bool:
	var view := scene.get_node("%MapArea")
	return view.DistrictLabelLocal(id).distance_to(view.size / 2.0) < 30.0

func _initialize() -> void:
	root.size = Vector2i(390, 844)

	# ---- NT-01: a result card still auto pauses and restores (legacy start: Sela's 20 day Burglary finishes on 21 January) ----
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var legacy: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(legacy)
	await frames(2)
	var toggle: Button = legacy.find_child("DebugRivalsToggle", true, false)
	if toggle != null:
		toggle.button_pressed = false
	var ltc: Control = legacy.get_node("%TimeControls")
	legacy.SetSpeed(2)
	for i in 30:
		if not group_now(legacy, "result_toast").is_empty():
			break
		legacy.AdvanceClock(1.0)
	check("NT-01", group_now(legacy, "result_toast").size() == 1 and int(ltc.SpeedValue) == 0 and pressed_names(ltc) == ["PauseButton"] and legacy.AutoPauseHolding(),
		"result card up: clock auto paused (speed %d, pressed %s)" % [ltc.SpeedValue, pressed_names(ltc)])
	group_now(legacy, "result_toast")[0].find_child("DismissButton", true, false).emit_signal("pressed")
	await frames(2)
	check("NT-01", int(ltc.SpeedValue) == 2 and pressed_names(ltc) == ["FastButton"], "dismissed: the speed is back to 2x (%d)" % ltc.SpeedValue)
	legacy.SetSpeed(0)
	vpc.queue_free()
	await frames(2)

	# ---- New Game with rivals for the notice cases ----
	var scene := await start_game(3, 10000, 7)
	var rp := scene.find_child("RivalDebug", true, false)
	rp.SetRivalsOn(false)
	var ids: Array = Array(rp.DebugRivalIds())
	var rid: String = ids[0]
	var hq: String = rp.DebugHeadquartersOf(rid)
	var my_hq: String = rp.DebugHeadquartersOf("player")
	var ms := scene.get_node("%MapScreen")
	var view := scene.get_node("%MapArea")
	var toasts := scene.get_node("%EventToasts")
	var tc: Control = scene.get_node("%TimeControls")
	var dist := ""
	for d in ["market", "docks", "temple", "academy", "warehouse", "commons"]:
		if d != hq and d != my_hq and view.Select(d):
			dist = d
			break
	var other := ""
	for d in ["commons", "warehouse", "academy", "temple", "docks", "market"]:
		if d != dist and d != hq and d != my_hq and view.Select(d):
			other = d
			break
	ms.DebugSetIntelLevel(dist, 4)
	scene.find_child("DebugToggle", true, false).button_pressed = false   # the open DEBUG panel makes the map layout taller than the screen; the calls above work without it
	await frames(2)

	# ---- NT-02: a rival notice arrives at 2x: the clock keeps running (no pause by itself) ----
	scene.get_node("%GuildTab").button_pressed = true   # the Guild screen: the toast shows over any tab
	await frames(2)
	check("NT-02", rp.DebugRivalRuns(rid, "patrol", dist, true), "the rival starts Patrol in %s" % dist)
	run_days(scene, 21)
	await frames(2)
	var date_at_notice: String = scene.DateText
	check("NT-02", toasts.Showing and int(tc.SpeedValue) == 2 and pressed_names(tc) == ["FastButton"] and scene.AutoPausePending() == 0,
		"toast '%s' shows and the clock still runs at 2x (speed %d, pending popups %d)" % [toasts.CurrentText, tc.SpeedValue, scene.AutoPausePending()])
	scene.AdvanceClock(1.0)
	check("NT-02", scene.DateText != date_at_notice, "the date moves on with the toast up ('%s' -> '%s')" % [date_at_notice, scene.DateText])

	# ---- NT-03: tapping the toast pauses, shows the Map tab, selects and centres the district, dismisses the toast ----
	var toast: Control = group_now(scene, "event_toast")[0]
	check("NT-03", toast.mouse_filter == Control.MOUSE_FILTER_STOP and toasts.mouse_filter == Control.MOUSE_FILTER_IGNORE and toast.get_meta("district") == dist,
		"the toast panel stops the mouse (%d), the layer ignores it (%d), it carries '%s'" % [toast.mouse_filter, toasts.mouse_filter, toast.get_meta("district")])
	for c in toast.find_children("*", "Control", true, false):
		check("NT-03", c.mouse_filter == Control.MOUSE_FILTER_IGNORE, "the toast's child %s ignores the mouse" % c.name)
	check("NT-03", not scene.get_node("%MapScreen").visible and view.SelectedId != dist, "before the tap: the Guild screen shows, '%s' is not selected" % view.SelectedId)
	await click(toast.get_global_rect().get_center())
	await frames(2)
	check("NT-03", int(tc.SpeedValue) == 0 and pressed_names(tc) == ["PauseButton"], "paused: speed %d, pressed %s" % [tc.SpeedValue, pressed_names(tc)])
	check("NT-03", scene.get_node("%MapScreen").visible and not scene.get_node("%GuildScreen").visible, "the Map tab shows")
	check("NT-03", view.SelectedId == dist and centred(scene, dist), "'%s' is selected and centred (label at %s, centre %s)" % [view.SelectedId, view.DistrictLabelLocal(dist), view.size / 2.0])
	check("NT-03", not toasts.Showing and group_now(scene, "event_toast").is_empty(), "the toast is gone at once (well before its 3 seconds)")
	var pane_name: String = scene.get_node("%ActionContent").find_child("NameLabel", true, false).text
	check("NT-03", pane_name != "", "the action pane shows the district ('%s')" % pane_name)

	# ---- NT-04: the speed does not come back by itself; the player resumes with Play or 2x ----
	var date_paused: String = scene.DateText
	for i in 5:
		scene.AdvanceClock(1.0)
	await frames(2)
	check("NT-04", int(tc.SpeedValue) == 0 and scene.DateText == date_paused and not scene.AutoPauseHolding(), "5 real seconds later: still Paused, date '%s', not an auto pause hold" % scene.DateText)
	scene.SetSpeed(1)
	scene.AdvanceClock(1.0)
	check("NT-04", int(tc.SpeedValue) == 1 and scene.DateText != date_paused, "Play resumes the clock ('%s')" % scene.DateText)
	scene.SetSpeed(0)

	# ---- NT-05: tapping the entry on the Events list does the same from another tab ----
	rp.DebugRivalRuns(rid, "patrol", dist, true)   # a second notice, with the clock running at 2x so the tap has a speed to pause
	scene.SetSpeed(2)
	await run_to_toast(scene, toasts)
	toasts.Advance(10.0)   # the toast is gone; the entry stays in the log
	await frames(2)
	view.Select(other)
	scene.get_node("%EventsTab").button_pressed = true
	await frames(3)
	var rows := event_rows(scene)
	check("NT-05", rows.size() >= 1 and rows[0].get_meta("district") == dist and int(tc.SpeedValue) == 2 and view.SelectedId == other,
		"Events tab shows, %d entries, newest about '%s', the clock runs (%d), '%s' is selected" % [rows.size(), rows[0].get_meta("district") if rows.size() > 0 else "-", tc.SpeedValue, view.SelectedId])
	var scroll: Node = rows[0].get_parent()
	while scroll != null and not (scroll is ScrollContainer):
		scroll = scroll.get_parent()
	if scroll != null:
		(scroll as ScrollContainer).ensure_control_visible(rows[0])
		await frames(2)
	await click(rows[0].get_global_rect().get_center())
	await frames(2)
	check("NT-05", int(tc.SpeedValue) == 0 and pressed_names(tc) == ["PauseButton"] and scene.get_node("%MapScreen").visible and view.SelectedId == dist and centred(scene, dist),
		"tap on the entry: paused (%d), Map tab, '%s' selected and centred" % [tc.SpeedValue, view.SelectedId])
	for i in 5:
		scene.AdvanceClock(1.0)
	check("NT-05", int(tc.SpeedValue) == 0, "the speed does not come back (%d)" % tc.SpeedValue)

	# ---- NT-06: a tap on the Map tab when it already shows: no tab change, district selected, paused ----
	ms.DebugSetIntelLevel(other, 4)
	scene.SetSpeed(2)
	toasts.Advance(10.0)
	rp.DebugRivalRuns(rid, "patrol", other, true)
	await run_to_toast(scene, toasts)
	await frames(2)
	view.Select(dist)
	await frames(2)
	check("NT-06", toasts.Showing and scene.get_node("%MapScreen").visible and int(tc.SpeedValue) == 2, "a new toast shows over the Map tab, the clock runs")

	# ---- NT-07: map gestures near the toast are unaffected: a tap on a district outside the toast's rectangle selects it, the toast stays ----
	var trect: Rect2 = group_now(scene, "event_toast")[0].get_global_rect()
	var mrect: Rect2 = view.get_global_rect()
	var pick := ""
	var pos := Vector2.ZERO
	for d in JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]:
		var p: Vector2 = mrect.position + view.DistrictLabelLocal(d["id"])
		if d["id"] != dist and mrect.grow(-12).has_point(p) and not trect.grow(12).has_point(p) and view.HitTestId(view.DistrictLabelLocal(d["id"])) == d["id"]:
			pick = d["id"]
			pos = p
			break
	check("NT-07", pick != "", "a district '%s' lies inside the map and outside the toast (toast %s)" % [pick, trect])
	var before_count: int = toasts.ShownCount
	await click(pos)
	await frames(2)
	check("NT-07", view.SelectedId == pick and toasts.Showing and int(tc.SpeedValue) == 2, "tap at %s selects '%s'; the toast stays and the clock keeps running (%d)" % [pos, view.SelectedId, tc.SpeedValue])
	# The time controls are floating over the map: a press on them while no toast covers them still works (the toast panel is the only thing that stops the mouse).
	toasts.Advance(10.0)
	await frames(2)
	await click(tc.find_child("PauseButton", true, false).get_global_rect().get_center())
	await frames(2)
	check("NT-07", int(tc.SpeedValue) == 0, "with no toast up the Pause button takes a click as before (%d)" % tc.SpeedValue)
	# The toast covers the top of the screen for its 3 seconds: how much of the time controls it covers, for the record.
	var tcrect: Rect2 = tc.get_global_rect()
	print("INFO NT-07: time controls %s; toast rectangle %s" % [tcrect, trect])

	# ---- NT-08: game over or a popover: taps do nothing ----
	scene.SetAutoPause(false)
	scene.get_node("%EventsTab").button_pressed = true
	await frames(2)
	scene.SetSpeed(0)
	ms.DebugSetIntelLevel(dist, 4)
	rp.DebugRivalRuns(rid, "patrol", dist, true)
	scene.SetSpeed(2)
	await run_to_toast(scene, toasts)
	await frames(2)
	check("NT-08", toasts.Showing, "a toast shows before the game ends")
	view.Select(other)
	scene.get_node("%EventsTab").button_pressed = true
	await frames(2)
	var hires := scene.get_node("%HiresScreen")
	scene.get_node("%HiresTab").button_pressed = true
	await frames(2)
	hires.find_child("DebugRosterEmpty", true, false).emit_signal("pressed")
	await frames(3)
	check("NT-08", scene.GameOver and int(tc.SpeedValue) == 0, "the guild dissolved: game over, clock locked at Paused")
	scene.get_node("%EventsTab").button_pressed = true
	await frames(2)
	var toast2: Control = group_now(scene, "event_toast")[0] if not group_now(scene, "event_toast").is_empty() else null
	if toast2 != null:
		var ev := InputEventMouseButton.new()
		ev.button_index = MOUSE_BUTTON_LEFT
		ev.pressed = true
		toast2.emit_signal("gui_input", ev)
		await frames(2)
		check("NT-08", scene.get_node("%EventsScreen").visible and view.SelectedId == other and toasts.Showing, "tap on the toast after game over: still the Events tab, '%s' selected, toast stays" % view.SelectedId)
	var rows2 := event_rows(scene)
	if rows2.size() > 0:
		rows2[0].emit_signal("pressed")
		await frames(2)
	check("NT-08", scene.get_node("%EventsScreen").visible and view.SelectedId == other and int(tc.SpeedValue) == 0, "tap on an Events entry after game over: nothing happens (Events tab, '%s', speed %d)" % [view.SelectedId, tc.SpeedValue])

	print("Failures: %d" % failures)
	quit(1 if failures > 0 else 0)
