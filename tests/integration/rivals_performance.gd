# Measurement (not a pass/fail check beyond sanity): what one simulated game day costs in the real scene with 5 rivals and the map at maximum
# zoom, and what the rival planner costs per day, headless (cases RP-01..RP-03).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/rivals_performance.gd"
# These are wall-clock numbers of THIS host with the dummy renderer: nothing is rasterised, so they are NOT device figures and say nothing about
# frame rate on a phone. They show relative cost: the game logic of a day, the map redraw bookkeeping (UpdateDisplay, cached layers), and the planner.
extends SceneTree

const DAYS := 365
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames(n: int = 3) -> void:
	for i in n:
		await process_frame

func start_game(enemies: int, seed: int) -> Node:
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	current_scene.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	var s := current_scene
	s.TypeSeed(str(seed))
	s.SetEnemies(enemies)
	s.SetRecruits(4)   # written for four starting characters per guild; the New Game default is 2 since 2027-01-01
	s.TypeGold("10000", true)
	await frames()
	s.find_child("StartButton", true, false).emit_signal("pressed")
	await frames()
	return current_scene

# Plays days with one frame after each; returns [mean us, median us, p99 us, worst us].
func play(scene: Node, days: int) -> Array:
	scene.SetSpeed(2)
	var per_day := []
	for i in days:
		var t := Time.get_ticks_usec()
		scene.AdvanceClock(0.5)
		await process_frame
		per_day.append(Time.get_ticks_usec() - t)
	per_day.sort()
	var mean := 0.0
	for v in per_day:
		mean += v
	return [mean / days, per_day[days / 2], per_day[int(days * 0.99)], per_day[days - 1]]

func _initialize() -> void:
	root.size = Vector2i(390, 844)
	# RP-00: a first game warms up the C# JIT (the numbers below are for the second game, the first is reported once).
	var warm := await start_game(5, 99)
	var cold: Array = await play(warm, 120)
	print("RP-00: first game (cold JIT), 120 days: mean %.0f us, median %d, p99 %d, worst %d us per simulated day; planner: %s" % [cold[0], cold[1], cold[2], cold[3], warm.find_child("RivalDebug", true, false).PlannerStats()])
	var scene := await start_game(5, 3)
	var map: Control = scene.get_node("%MapArea")
	var panel := scene.find_child("RivalDebug", true, false)
	map.FocusMap(Vector2(700, 600), 1000.0)   # clamped to the camera's maximum zoom
	await frames()
	var zoom_max = map.get("ZoomScale")
	scene.SetSpeed(2)

	# RP-01: DAYS days, one clock step per day (2x: 0.5 real seconds is one game day) and one frame after each, so the map's redraw runs too.
	var per_day := []
	var t_all := Time.get_ticks_usec()
	for i in DAYS:
		var t := Time.get_ticks_usec()
		scene.AdvanceClock(0.5)
		await process_frame
		per_day.append(Time.get_ticks_usec() - t)
	var total_ms: float = (Time.get_ticks_usec() - t_all) / 1000.0
	per_day.sort()
	var mean_us := 0.0
	for v in per_day:
		mean_us += v
	mean_us /= per_day.size()
	check("RP-01", scene.GameOver == false and per_day.size() == DAYS,
		"5 rivals, map at max zoom (%s): %d days in %.0f ms: mean %.0f us per simulated day, median %d us, 99th percentile %d us, worst %d us (clock step + one frame, headless dummy renderer)" % [str(zoom_max), DAYS, total_ms, mean_us, per_day[DAYS / 2], per_day[int(DAYS * 0.99)], per_day[DAYS - 1]])

	# RP-02: the planner's own counters over those days (days handled, runner cost per day, worst frame of planning, its budget).
	print("RP-02: planner counters: %s" % panel.PlannerStats())
	check("RP-02", int(panel.PlannerStats().get_slice("days=", 1).get_slice(" ", 0)) >= DAYS, "planner handled the days")

	# RP-03: the same without frames in between (pure game logic: clock, missions, planner, month end, map display model).
	scene = await start_game(5, 4)
	map = scene.get_node("%MapArea")
	map.FocusMap(Vector2(700, 600), 1000.0)
	await frames()
	scene.SetSpeed(2)
	var t1 := Time.get_ticks_usec()
	for i in DAYS / 2:
		scene.AdvanceClock(1.0)
	var logic_ms: float = (Time.get_ticks_usec() - t1) / 1000.0
	check("RP-03", logic_ms < 20000, "365 days, no frames in between: %.0f ms total, %.0f us per simulated day; planner: %s" % [logic_ms, logic_ms * 1000.0 / DAYS, scene.find_child("RivalDebug", true, false).PlannerStats()])

	# RP-04: the real per-frame work: Main._process is called directly 30 times per game day (a 60 Hz frame at 2x is 1/30 of a day), as the
	# engine would, without waiting for the headless frame pacing (which is about 7 ms per frame whatever the game does and would hide the cost).
	# Each call = pump of the rivals' queued planning (budget 2 ms) + clock tick + the day's UI/model updates when a day passes.
	scene = await start_game(5, 6)
	map = scene.get_node("%MapArea")
	map.FocusMap(Vector2(700, 600), 1000.0)
	await frames()
	scene.SetSpeed(2)
	var d0: String = scene.DateText
	var calls := []
	var guard := 0
	while calls.size() < DAYS * 30 + 600 and guard < 400000:
		var t := Time.get_ticks_usec()
		scene.call("_process", 1.0 / 60.0)
		calls.append(Time.get_ticks_usec() - t)
		guard += 1
		if calls.size() % 2000 == 0:
			var parts: PackedStringArray = scene.DateText.split(" ")
			if int(parts[2]) >= 1313 and parts[1] == "January" and int(parts[0]) >= 1:
				break
	var sorted_calls := calls.duplicate()
	sorted_calls.sort()
	var n := sorted_calls.size()
	var over4 := 0
	var over2 := 0
	var mean := 0.0
	for v in calls:
		mean += v
		if v > 4000:
			over4 += 1
		if v > 2000:
			over2 += 1
	check("RP-04", n > DAYS * 25 and not scene.GameOver,
		"5 rivals, max zoom, Main._process x %d (until %s, from %s): mean %.0f us per call, median %d, p99 %d, p99.9 %d, worst %d us; calls over 2 ms: %d, over 4 ms: %d; planner: %s" % [n, scene.DateText, d0, mean / n, sorted_calls[n / 2], sorted_calls[int(n * 0.99)], sorted_calls[int(n * 0.999)], sorted_calls[n - 1], over2, over4, scene.find_child("RivalDebug", true, false).PlannerStats()])

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
