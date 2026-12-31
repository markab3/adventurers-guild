# Long soak (finding F-1 regression, cases SOAK-01..SOAK-05): a real New Game with 3 rivals, played headless for 5 game years
# (1826 days) at maximum speed (2x ticks, one frame's worth per call) over 10 seeds, in the real main scene with the real clock,
# runner, month end and rival planner. The player runs a 10 day Gather Intel in their Headquarters district whenever someone is free
# and dismisses every card. Per seed it asserts that nothing froze while the game was still in progress:
#   the date reaches the last day, month ends are paid (a month-end card or a gold change each month), the player's missions resolve
#   (result cards), the rival planner handles every day and the rivals keep starting missions, and the world is over only when
#   the main scene knows it (GameOver), the stall of F-1 being exactly "the world is over, the scene is not".
# It also reports the number of day handler exceptions logged (the clock's HandlerFailures), zero expected.
# A game that ends early on its own (the player's guild falls, or every rival falls) is a legitimate end: it is reported and its
# counters are judged only up to that day.
#   godot --headless --path game --script "$PWD/tests/integration/long_soak.gd"          (all 10 seeds, a few minutes)
#   AG_SOAK_SEEDS=3 godot --headless --path game --script "$PWD/tests/integration/long_soak.gd"   (fewer seeds)
extends SceneTree

const DAYS := 1826
const ENEMIES := 3

var failures := 0
var total_handler_failures := 0
var scene: Node

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames(n: int = 3) -> void:
	for i in n:
		await process_frame

func start_game(seed: int) -> Node:
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	current_scene.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	var s := current_scene
	s.TypeSeed(str(seed))
	s.SetEnemies(ENEMIES)
	s.TypeGold("100000", true)
	await frames()
	s.find_child("StartButton", true, false).emit_signal("pressed")
	await frames()
	return current_scene

func stats() -> Dictionary:
	var out := {}
	var text: String = scene.find_child("RivalDebug", true, false).SoakStats()
	for pair in text.split(" "):
		var kv := pair.split("=")
		out[kv[0]] = kv[1] if kv[0] == "hq" else int(kv[1])
	return out

func live(group: String) -> Array:
	return scene.get_tree().get_nodes_in_group(group).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

# Dismisses every card; returns [result cards, month end cards, loss cards] dismissed.
func dismiss_cards() -> Array:
	var counts := [0, 0, 0]
	for round in 6:
		var any := false
		for i in 3:
			for c in live(["result_toast", "month_end_toast", "loss_toast"][i]):
				counts[i] += 1
				any = true
				c.find_child("DismissButton", true, false).emit_signal("pressed")
		if not any:
			break
		await process_frame
	return counts

# Tries to send one free character on Gather Intel in the Headquarters district. Returns true when a mission started.
func start_player_mission(hq: String) -> bool:
	var map := scene.get_node("%MapScreen")
	map.OpenMissionDialog("Gather Intel", hq)
	await frames(2)
	var d: Control = scene.find_child("MissionDialog", true, false)
	if d == null:
		return false
	var started := false
	for row in d.find_children("Row_*", "", true, false):
		if row.disabled:
			continue
		row.button_pressed = true   # the same toggle a tap makes (the window here is not phone sized, so no taps)
		var start: Button = d.find_child("StartButton", true, false)
		if not start.disabled:
			start.emit_signal("pressed")
			started = scene.find_child("MissionDialog", true, false) == null
			break
		row.button_pressed = false   # not eligible: deselect and try the next
	var left: Control = scene.find_child("MissionDialog", true, false)
	if left != null:
		var cancel := left.find_child("CancelButton", true, false)
		if cancel != null:
			cancel.emit_signal("pressed")
		await process_frame
	return started

func play_seed(seed: int) -> void:
	scene = await start_game(seed)
	var tag := "seed %d" % seed
	scene.SetSpeed(2)
	var s0 := stats()
	var player_results := 0
	var month_cards := 0
	var loss_cards := 0
	var started_missions := 0
	var last_gold: int = s0["gold"]
	var gold_changes := 0
	var last_day: int = s0["day"]
	var date_stalls := 0
	var day := 0
	var iter := 0
	var end_reason := "ran the full %d days" % DAYS
	while day < DAYS:
		if scene.GameOver or scene.PopoverShowing:
			end_reason = "game over on day %d (a legitimate end: the guild fell or every rival fell)" % day
			break
		scene.SetSpeed(2)
		# 2x: one call of 0.5 real seconds is exactly one game day.
		scene.AdvanceClock(0.5)
		iter += 1
		var st := stats()
		day = int(st["day"]) - int(s0["day"])
		if int(st["day"]) <= last_day:
			if st["over"] == 0 and not scene.GameOver:
				date_stalls += 1
		last_day = st["day"]
		if st["gold"] != last_gold:
			gold_changes += 1
			last_gold = st["gold"]
		var c: Array = await dismiss_cards()
		player_results += c[0]
		month_cards += c[1]
		loss_cards += c[2]
		if iter % 10 == 0 and st["hq"] != "" and st["over"] == 0:
			if await start_player_mission(st["hq"]):
				started_missions += 1
		if st["over"] == 1 and not scene.GameOver:
			# One more frame for a deferred popover before calling it a silent stop.
			await frames(2)
			if not scene.GameOver and not scene.PopoverShowing:
				check("SOAK-04", false, "%s: the world is over on day %d but the scene does not know it (the F-1 stall)" % [tag, day])
				break
	var s1 := stats()
	var failed_handlers: int = s1["handler_failures"]
	total_handler_failures += failed_handlers
	var elapsed := int(s1["day"]) - int(s0["day"])
	var months := int(elapsed / 30.4)
	print("INFO %s: %s; date +%d days, planner days %d, rival missions started %d, player missions started %d, result cards %d, month-end cards %d, gold changes %d, loss cards %d, standing guilds %d, handler failures %d" % [tag, end_reason, int(s1["day"]) - int(s0["day"]), s1["planner_days"], s1["rival_started"], started_missions, player_results, month_cards, gold_changes, loss_cards, s1["standing"], failed_handlers])
	check("SOAK-01", elapsed >= day and date_stalls == 0 and (elapsed >= DAYS or scene.GameOver), "%s: the date advanced every day (%d days, %d stalled ticks) and reached the last day or a real game over" % [tag, elapsed, date_stalls])
	check("SOAK-01", int(s1["planner_days"]) >= elapsed, "%s: the rival planner handled every day (%d of %d)" % [tag, s1["planner_days"], elapsed])
	check("SOAK-02", gold_changes >= int(months * 0.5) and (month_cards >= int(months * 0.9) or elapsed < 60), "%s: month ends kept being paid (%d gold changes, %d month-end cards over about %d months)" % [tag, gold_changes, month_cards, months])
	check("SOAK-03", player_results >= started_missions - 1 and (started_missions >= int(day / 40) or day < 120 or loss_cards > 0), "%s: the player's missions resolved (%d started, %d result cards)" % [tag, started_missions, player_results])
	check("SOAK-03", int(s1["rival_started"]) >= int(day / 60) or int(s1["standing"]) <= 1, "%s: the rivals kept starting missions (%d started)" % [tag, s1["rival_started"]])
	check("SOAK-05", failed_handlers == 0, "%s: day handler exceptions logged: %d" % [tag, failed_handlers])

func _initialize() -> void:
	root.size = Vector2i(390, 844)
	var seeds := 10
	if OS.get_environment("AG_SOAK_SEEDS") != "":
		seeds = int(OS.get_environment("AG_SOAK_SEEDS"))
	for seed in range(1, seeds + 1):
		await play_seed(seed)
	print("INFO total day handler exceptions logged over %d seeds: %d" % [seeds, total_handler_failures])
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
