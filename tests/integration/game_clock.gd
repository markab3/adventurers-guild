# Integration check: game clock, date display and time controls wiring (cases GC-01..GC-14).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/game_clock.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Runs the real scene res://scenes/main.tscn in a SubViewport. Time is advanced with Main.AdvanceClock,
# the same call Main._Process makes with the frame delta (a real-time wait would make the test slow and flaky).
# Headless uses the dummy renderer: geometry, nodes and state are real, nothing is drawn.
extends SceneTree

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

func click(vpc: SubViewport, pos: Vector2) -> void:
	await mouse_button(vpc, pos, true)
	await mouse_button(vpc, pos, false)

func pressed_names(tc: Node) -> Array:
	var names := []
	for n in ["PauseButton", "PlayButton", "FastButton"]:
		if tc.find_child(n, true, false).button_pressed:
			names.append(n)
	return names

# Advance whole real seconds, one second per call (one tick is clamped to 1 s).
func run_seconds(scene: Node, seconds: int) -> void:
	for i in seconds:
		scene.AdvanceClock(1.0)

func make_scene(size: Vector2i) -> Array:
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	scene.SetAutoPause(false)   # this script runs the clock through the MOCK Burglary's result card and month ends; auto pause has its own script (auto_pause.gd)
	return [vpc, scene]

func test_clock() -> void:
	var made: Array = await make_scene(Vector2i(390, 844))
	var vpc: SubViewport = made[0]
	var scene: Control = made[1]
	var date: Label = scene.get_node("%DateLabel")
	var tc: Control = scene.get_node("%TimeControls")
	var status: Control = scene.get_node("%StatusBar")

	check("GC-01", date.text == "1 January 1312" and scene.DateText == "1 January 1312", "new game starts on '%s'" % date.text)
	check("GC-02", int(tc.SpeedValue) == 0 and pressed_names(tc) == ["PauseButton"], "default speed Paused, Pause looks pressed")
	# Real frames pass at Paused: the date must not move.
	for i in 5:
		await process_frame
	check("GC-03", date.text == "1 January 1312", "Paused over real frames: '%s'" % date.text)

	# 1x: 10 real seconds = 10 days.
	scene.SetSpeed(1)
	run_seconds(scene, 10)
	check("GC-04", date.text == "11 January 1312", "1x for 10 s -> '%s' (expect 11 January 1312)" % date.text)
	# 2x: 10 real seconds = 20 days.
	scene.SetSpeed(2)
	run_seconds(scene, 10)
	check("GC-05", date.text == "31 January 1312", "2x for 10 s -> '%s' (expect 31 January 1312)" % date.text)
	# Pause freezes.
	scene.SetSpeed(0)
	run_seconds(scene, 10)
	check("GC-06", date.text == "31 January 1312", "Paused for 10 s -> '%s' (unchanged)" % date.text)
	# Month end and a fractional step: 0.5 s at 1x changes nothing, the second half crosses the day.
	scene.SetSpeed(1)
	scene.AdvanceClock(0.5)
	var half: String = date.text
	scene.AdvanceClock(0.5)
	check("GC-07", half == "31 January 1312" and date.text == "1 February 1312", "0.5 s: '%s', then 1.0 s total: '%s'" % [half, date.text])
	# Clamp: a 100 s delta counts as 1 s.
	scene.AdvanceClock(100.0)
	check("GC-08", date.text == "2 February 1312", "one 100 s delta is clamped to 1 s -> '%s'" % date.text)

	# Setting the speed from code moves the pressed look, and the other way round.
	scene.SetSpeed(2)
	check("GC-09", pressed_names(tc) == ["FastButton"] and int(tc.SpeedValue) == 2, "speed set from code: %s" % [pressed_names(tc)])
	scene.SetSpeed(0)
	check("GC-10", pressed_names(tc) == ["PauseButton"], "speed set from code to Paused: %s" % [pressed_names(tc)])

	# Real clicks on the buttons change the speed at once and the clock follows.
	# A toast (tappable since the notice tap card) covers the top of the screen for 3 real seconds, time controls included: let it pass first, as a player would.
	# Drain the whole toast queue (each toast shows 3 s), capped at 50 rounds.
	for _i in 50:
		scene.get_node("%EventToasts").Advance(3.0)
		await process_frame
		if get_nodes_in_group("event_toast").is_empty():
			break
	var before: String = date.text
	await click(vpc, tc.find_child("PlayButton", true, false).get_global_rect().get_center())
	var play_ok: bool = int(tc.SpeedValue) == 1 and pressed_names(tc) == ["PlayButton"]
	scene.AdvanceClock(1.0)
	var after_play: String = date.text
	await click(vpc, tc.find_child("FastButton", true, false).get_global_rect().get_center())
	var fast_ok: bool = int(tc.SpeedValue) == 2
	scene.AdvanceClock(1.0)
	var after_fast: String = date.text
	await click(vpc, tc.find_child("PauseButton", true, false).get_global_rect().get_center())
	scene.AdvanceClock(1.0)
	check("GC-11", play_ok and fast_ok and before == "2 February 1312" and after_play == "3 February 1312" and after_fast == "5 February 1312" and date.text == after_fast,
		"click Play +1 day ('%s'), 2x +2 days ('%s'), Pause freezes ('%s')" % [after_play, after_fast, date.text])

	# The clock keeps running on other screens.
	scene.SetSpeed(1)
	scene.get_node("%GuildTab").button_pressed = true
	var on_map: String = date.text
	run_seconds(scene, 3)
	var on_guild: String = date.text
	scene.get_node("%MapTab").button_pressed = true
	check("GC-12", on_map == "5 February 1312" and on_guild == "8 February 1312", "Guild tab: '%s' -> '%s' (clock keeps running)" % [on_map, on_guild])

	# Year rollover through the real scene: 365 days from the start is 1 January 1313.
	# A year of month-end wages would empty the MOCK purse, dissolve the guild (game over) and lock the clock at Paused
	# (docs/features/victory-and-rivals.md); this case is about the date, so the DEBUG gold control makes the guild rich first.
	var debug_input: LineEdit = scene.get_node("%HiresScreen").find_child("DebugGoldInput", true, false)
	debug_input.text = "1000000"
	scene.get_node("%HiresScreen").find_child("DebugGoldSet", true, false).emit_signal("pressed")
	# The rivals are switched off for this date check (DEBUG toggle): since the district income table was removed (2027-01-02) a rival can root out the
	# player's Headquarters within the year, end the game and freeze the date, which this case is not about.
	scene.find_child("DebugRivalsToggle", true, false).button_pressed = false
	scene.SetSpeed(2)
	run_seconds(scene, 180)   # 360 days
	run_seconds(scene, 0)
	# 8 Feb 1312 is day 38; +360 = day 398 = 3 February 1313.
	check("GC-13", date.text == "3 February 1313", "after 360 more days at 2x: '%s' (no leap years)" % date.text)

	# Date is the first item of the status bar, at its left; gold and infamy are still there.
	var sr := status.get_global_rect()
	var dr := date.get_global_rect()
	var first_left := true
	for c in status.get_node("Row").get_children():
		if c is Control and c != date and c.visible and c.get_global_rect().position.x < dr.position.x:
			first_left = false
	check("GC-14", first_left and dr.position.x - sr.position.x < 16.0 and scene.get_node("%GoldLabel").text.begins_with("GOLD") and scene.get_node("%Pips").get_child_count() == 10,
		"date at the left of the status bar (x %s), gold and infamy kept" % dr.position.x)

	vpc.queue_free()
	await process_frame

func test_fit(size: Vector2i, tag: String) -> void:
	var made: Array = await make_scene(size)
	var vpc: SubViewport = made[0]
	var scene: Control = made[1]
	var status: Control = scene.get_node("%StatusBar")
	var row: Control = status.get_node("Row")
	# Worst case: the longest date ("28 September 1312" is 17 characters; "30 September 1312" too).
	scene.get_node("%DateLabel").text = "28 September 1312"
	await process_frame
	await process_frame
	var vr := Rect2(Vector2.ZERO, Vector2(size))
	var sr := status.get_global_rect()
	var ok := vr.encloses(sr)
	var last_right := 0.0
	for c in row.get_children():
		if c is Control and c.visible:
			last_right = max(last_right, c.get_global_rect().end.x)
			if not sr.encloses(c.get_global_rect()):
				ok = false
	# The row's minimum width (what it needs) must not exceed the bar: no clipping.
	var fits: bool = row.get_combined_minimum_size().x <= size.x + 0.5
	check("GC-15 " + tag, ok and fits and last_right <= size.x + 0.5, "status bar %s, row needs %s px of %s, last item ends at %s (widest date)" % [sr, row.get_combined_minimum_size().x, size.x, last_right])
	vpc.queue_free()
	await process_frame

func _initialize() -> void:
	await test_clock()
	await test_fit(Vector2i(390, 844), "390x844 (design size)")
	await test_fit(Vector2i(360, 640), "360x640 (small phone)")
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
