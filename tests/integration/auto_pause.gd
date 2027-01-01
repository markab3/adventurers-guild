# Integration check: the clock pauses by itself while a result, month-end or loss card waits (cases AP-01..AP-06).
# Run from the repo root (after `godot --headless --path game --import`):
#   godot --headless --path game --script "$PWD/tests/integration/auto_pause.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner statement 2027-01-01 (verbatim): "It should auto pause when your missions finish until you clear the pop up notification"
# Everything beyond that sentence (speed restored afterwards, queue, player choice wins, which cards count) is chosen, owner may change:
# docs/features/game-clock.md. Real scene res://scenes/main.tscn in a SubViewport (AP-01..AP-05), then the real New Game flow (AP-06).
# Time is advanced with Main.AdvanceClock, the call Main._Process makes; the clock is Paused whenever a frame is awaited, so real time never leaks in.
# Headless uses the dummy renderer: nodes, state and text are real, nothing is drawn. Not covered: a device.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
var failures := 0
var districts := {}

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func tap(vpc: SubViewport, global_pos: Vector2) -> void:
	for pressed in [true, false]:
		var e := InputEventMouseButton.new()
		e.button_index = MOUSE_BUTTON_LEFT
		e.pressed = pressed
		e.position = global_pos
		e.global_position = global_pos
		vpc.push_input(e)
		await process_frame

func tap_node(vpc: SubViewport, n: Control) -> void:
	var p := n.get_parent()
	while p != null and not (p is ScrollContainer):
		p = p.get_parent()
	if p != null:
		(p as ScrollContainer).ensure_control_visible(n)
		await process_frame
		await process_frame
	await tap(vpc, n.get_global_rect().get_center())

func make_scene() -> Array:
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	# Rivals off: this script is about the player's own cards, and a Domination rival could end the game during the long runs.
	var toggle: Button = scene.find_child("DebugRivalsToggle", true, false)
	if toggle != null:
		toggle.button_pressed = false
	return [vpc, scene]

func pressed_names(tc: Node) -> Array:
	var names := []
	for n in ["PauseButton", "PlayButton", "FastButton"]:
		if tc.find_child(n, true, false).button_pressed:
			names.append(n)
	return names

func group_now(scene: Node, group: String) -> Array:
	return scene.get_tree().get_nodes_in_group(group).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func all_cards(scene: Node) -> Array:
	return group_now(scene, "result_toast") + group_now(scene, "loss_toast") + group_now(scene, "month_end_toast")

func dismiss_one(scene: Node, group: String) -> void:
	group_now(scene, group)[0].find_child("DismissButton", true, false).emit_signal("pressed")
	await process_frame

func dismiss_everything(scene: Node) -> void:
	for round in 20:
		var shown := all_cards(scene)
		if shown.is_empty():
			break
		shown[0].find_child("DismissButton", true, false).emit_signal("pressed")
		await process_frame

# Advance 1 real second at a time (two game days at 2x) until a card of the group shows; returns the seconds used.
func run_until_card(scene: Node, group: String, max_seconds: int) -> int:
	for i in max_seconds:
		if not group_now(scene, group).is_empty():
			return i
		scene.AdvanceClock(1.0)
	return max_seconds

func select_district(vpc: SubViewport, scene: Control, id: String) -> Dictionary:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	var d: Dictionary = districts[id]
	await tap(vpc, map.get_global_rect().position + map.MapToLocal(Vector2(d["label"][0], d["label"][1])))
	var rows := {}
	for b in scene.get_node("%ActionContent").find_children("*", "Button", true, false):
		if b.is_in_group("mission_row"):
			rows[b.get_meta("mission")] = b
	return rows

func start_pickpocket_with_mira(vpc: SubViewport, scene: Control) -> bool:
	var rows := await select_district(vpc, scene, "market")
	await tap_node(vpc, rows["Pickpocket"])
	var dlg: Control = scene.find_child("MissionDialog", true, false)
	await tap_node(vpc, dlg.find_child("Row_mira", true, false))
	var start: Button = dlg.find_child("StartButton", true, false)
	var ok := not start.disabled
	await tap_node(vpc, start)
	return ok

func _initialize() -> void:
	for d in JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]:
		districts[d["id"]] = d

	# ---- AP-01: a player mission finishes at 2x: the clock pauses at once, before the next game day; dismissing returns it to 2x ----
	# The legacy start has Sela on a 20 day Burglary (started 1 January): it finishes on 21 January. Half a second first, so the finishing
	# day is the FIRST of the two days a whole second brings at 2x: a second day must not be processed after the card appeared.
	var made: Array = await make_scene()
	var vpc: SubViewport = made[0]
	var scene: Control = made[1]
	var tc: Control = scene.get_node("%TimeControls")
	scene.SetSpeed(2)
	scene.AdvanceClock(0.5)   # 2 January
	var seconds := await run_until_card(scene, "result_toast", 30)
	var date_at_card: String = scene.DateText
	check("AP-01", group_now(scene, "result_toast").size() == 1 and date_at_card == "21 January 1312", "Burglary card after %d more seconds, date '%s' (expect 21 January 1312, not 22)" % [seconds, date_at_card])
	check("AP-01", int(tc.SpeedValue) == 0 and pressed_names(tc) == ["PauseButton"] and scene.AutoPauseHolding() and scene.AutoPausePending() == 1,
		"clock paused by the card: speed %d, pressed %s, holding %s, pending %d" % [tc.SpeedValue, pressed_names(tc), scene.AutoPauseHolding(), scene.AutoPausePending()])
	for i in 5:
		scene.AdvanceClock(1.0)
	await process_frame
	check("AP-01", scene.DateText == date_at_card, "5 more real seconds with the card up: date '%s' unchanged" % scene.DateText)
	await dismiss_one(scene, "result_toast")
	check("AP-01", int(tc.SpeedValue) == 2 and pressed_names(tc) == ["FastButton"] and not scene.AutoPauseHolding() and scene.AutoPausePending() == 0,
		"dismissed: speed back to 2x (%d), pressed %s" % [tc.SpeedValue, pressed_names(tc)])
	scene.AdvanceClock(1.0)
	# One game day was still owed when the card paused the clock (the second day of that second); it runs first, nothing is lost: 1 owed + 2.
	check("AP-01", scene.DateText == "24 January 1312", "the clock runs again, the owed day first: '%s'" % scene.DateText)
	scene.SetSpeed(0)
	vpc.queue_free()
	await process_frame

	# ---- AP-02: two missions finish on the same day: one pause, back to the speed only after BOTH cards are dismissed ----
	# Burglary (20 days, from 1 January) and a Pickpocket (10 days) started on 11 January finish on 21 January.
	made = await make_scene()
	vpc = made[0]
	scene = made[1]
	tc = scene.get_node("%TimeControls")
	scene.SetSpeed(2)
	for i in 5:
		scene.AdvanceClock(1.0)   # 10 days: 11 January
	scene.SetSpeed(0)
	check("AP-02", scene.DateText == "11 January 1312" and all_cards(scene).is_empty(), "11 January, no card yet ('%s')" % scene.DateText)
	check("AP-02", await start_pickpocket_with_mira(vpc, scene), "Pickpocket with Mira started through the dialog")
	scene.SetSpeed(2)
	seconds = await run_until_card(scene, "result_toast", 30)
	var two: Array = group_now(scene, "result_toast")
	check("AP-02", two.size() == 2 and scene.DateText == "21 January 1312" and int(tc.SpeedValue) == 0 and scene.AutoPausePending() == 2,
		"two cards on '%s', speed %d, pending %d" % [scene.DateText, tc.SpeedValue, scene.AutoPausePending()])
	await dismiss_one(scene, "result_toast")
	check("AP-02", group_now(scene, "result_toast").size() == 1 and int(tc.SpeedValue) == 0 and scene.AutoPausePending() == 1 and scene.AutoPauseHolding(),
		"one dismissed: still Paused (speed %d), pending %d" % [tc.SpeedValue, scene.AutoPausePending()])
	scene.AdvanceClock(1.0)
	check("AP-02", scene.DateText == "21 January 1312", "still frozen with one card left ('%s')" % scene.DateText)
	await dismiss_one(scene, "result_toast")
	check("AP-02", int(tc.SpeedValue) == 2 and pressed_names(tc) == ["FastButton"] and scene.AutoPausePending() == 0, "both dismissed: back to 2x (speed %d)" % tc.SpeedValue)

	# ---- AP-03: the month-end card pauses too (same scene, 21 January, 2x): month end on 1 February ----
	var gold_input: LineEdit = scene.get_node("%HiresScreen").find_child("DebugGoldInput", true, false)
	gold_input.text = "100000"   # nobody dropped for wages: this case is about the card
	scene.get_node("%HiresScreen").find_child("DebugGoldSet", true, false).emit_signal("pressed")
	seconds = await run_until_card(scene, "month_end_toast", 30)
	var month_date: String = scene.DateText
	check("AP-03", group_now(scene, "month_end_toast").size() == 1 and int(tc.SpeedValue) == 0 and pressed_names(tc) == ["PauseButton"] and scene.AutoPausePending() == 1,
		"month-end card on '%s': speed %d, pressed %s, pending %d" % [month_date, tc.SpeedValue, pressed_names(tc), scene.AutoPausePending()])
	scene.AdvanceClock(1.0)
	check("AP-03", scene.DateText == month_date, "frozen while the month-end card shows ('%s')" % scene.DateText)
	await dismiss_everything(scene)
	check("AP-03", int(tc.SpeedValue) == 2 and scene.AutoPausePending() == 0, "dismissed: back to 2x (speed %d)" % tc.SpeedValue)
	scene.SetSpeed(0)
	vpc.queue_free()
	await process_frame

	# ---- AP-04: the player presses Play while the card is up: the clock runs at Play, the card stays, dismissing changes nothing ----
	made = await make_scene()
	vpc = made[0]
	scene = made[1]
	tc = scene.get_node("%TimeControls")
	scene.SetSpeed(2)
	scene.AdvanceClock(0.5)
	seconds = await run_until_card(scene, "result_toast", 30)
	check("AP-04", group_now(scene, "result_toast").size() == 1 and int(tc.SpeedValue) == 0, "card up, paused (speed %d)" % tc.SpeedValue)
	await tap(vpc, tc.find_child("PlayButton", true, false).get_global_rect().get_center())
	check("AP-04", int(tc.SpeedValue) == 1 and pressed_names(tc) == ["PlayButton"] and not scene.AutoPauseHolding() and group_now(scene, "result_toast").size() == 1,
		"Play pressed: speed %d, pressed %s, card still up" % [tc.SpeedValue, pressed_names(tc)])
	var before_date: String = scene.DateText
	scene.AdvanceClock(1.0)
	check("AP-04", scene.DateText != before_date, "the clock runs at Play with the card up: '%s' -> '%s'" % [before_date, scene.DateText])
	await dismiss_one(scene, "result_toast")
	check("AP-04", int(tc.SpeedValue) == 1 and pressed_names(tc) == ["PlayButton"], "dismissed: stays at Play, not 2x (speed %d)" % tc.SpeedValue)
	scene.SetSpeed(0)
	vpc.queue_free()
	await process_frame

	# ---- AP-05: the player presses Pause while the card is up, then dismisses: the clock stays Paused (nothing is restored over the choice) ----
	made = await make_scene()
	vpc = made[0]
	scene = made[1]
	tc = scene.get_node("%TimeControls")
	scene.SetSpeed(2)
	scene.AdvanceClock(0.5)
	seconds = await run_until_card(scene, "result_toast", 30)
	await tap(vpc, tc.find_child("PauseButton", true, false).get_global_rect().get_center())
	await dismiss_one(scene, "result_toast")
	check("AP-05", int(tc.SpeedValue) == 0 and pressed_names(tc) == ["PauseButton"], "Pause pressed with the card up, dismissed: stays Paused (speed %d)" % tc.SpeedValue)
	vpc.queue_free()
	await process_frame

	# ---- AP-06: a rival operation toast does not pause the clock (owner 2027-01-01: "Don't pause for rivals") ----
	change_scene_to_file("res://scenes/title.tscn")
	for i in 3:
		await process_frame
	current_scene.find_child("NewGameButton", true, false).emit_signal("pressed")
	for i in 3:
		await process_frame
	var ng := current_scene
	ng.TypeSeed("7")
	ng.SetEnemies(3)
	ng.TypeGold("10000", true)
	for i in 3:
		await process_frame
	ng.find_child("StartButton", true, false).emit_signal("pressed")
	for i in 3:
		await process_frame
	var game := current_scene
	game.find_child("DebugToggle", true, false).button_pressed = true
	for i in 3:
		await process_frame
	var rp := game.find_child("RivalDebug", true, false)
	rp.SetRivalsOn(false)
	var rid: String = Array(rp.DebugRivalIds())[0]
	var hq: String = rp.DebugHeadquartersOf(rid)
	var ms := game.get_node("%MapScreen")
	ms.DebugSetIntelLevel(hq, 4)   # notices need intel level 2 or more
	for i in 2:
		await process_frame
	var toasts := game.get_node("%EventToasts")
	var shown_before: int = toasts.ShownCount
	check("AP-06", rp.DebugRivalRuns(rid, "patrol", hq, true), "the rival starts Patrol in its own district")
	var gtc: Control = game.get_node("%TimeControls")
	game.SetSpeed(2)
	var toast_seen := false
	for i in 15:
		game.AdvanceClock(1.0)
		if toasts.Showing:
			toast_seen = true
			break
	check("AP-06", toast_seen and toasts.ShownCount == shown_before + 1, "the rival notice toast showed: '%s'" % toasts.CurrentText)
	check("AP-06", int(gtc.SpeedValue) == 2 and pressed_names(gtc) == ["FastButton"] and game.AutoPausePending() == 0 and not game.AutoPauseHolding() and all_cards(game).is_empty(),
		"the clock keeps running at 2x (speed %d, pending %d, cards %d)" % [gtc.SpeedValue, game.AutoPausePending(), all_cards(game).size()])
	var toast_date: String = game.DateText
	game.AdvanceClock(1.0)
	check("AP-06", game.DateText != toast_date, "and the date still moves: '%s' -> '%s'" % [toast_date, game.DateText])
	game.SetSpeed(0)

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
