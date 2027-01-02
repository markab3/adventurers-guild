# Integration check: victory and no-holdings popovers, the target picker, result and loss cards, rival-vs-rival silence, a year of play (cases VT-01..VT-14).
# Run from the repo root (after `godot --headless --path game --import`):
#   godot --headless --path game --script "$PWD/tests/integration/victory_and_targets.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case. Godot prints SCRIPT ERROR / ERROR lines on any error in
# the game code: the run must have none (see docs/integration-tests/victory-and-rivals.md).
# Real flow: title scene -> New Game -> settings screen -> Start; the DEBUG panel's buttons and hooks (debug builds only, marked for removal) set up
# the situations (rivals off so they do not use their characters; skills, intel and holdings granted; forced 100 chance). Time is advanced with
# Main.AdvanceClock, no real time leaks into the game clock.
# Owner statements asserted: "Add the win condition for only 1 guild standing."; "Lose when you have no characters OR no holdings (buildings)";
# Goal "is not revealed to the player". Everything else (texts, picker layout, cards) is chosen, owner may change; see docs/features/victory-and-rivals.md.
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn. Not covered: a device.
extends SceneTree

const VICTORY := "Every rival guild has fallen. Tor-Caelis is yours."
const NO_HOLDINGS := "You no longer have any holdings and your guild is dissolved."
const NO_CHARACTERS := "You no longer have any more characters and your guild is dissolved."
const GOALS := ["territory", "domination", "income", "influence"]
const NAMES := {"crimson": "Crimson Hand", "serpent": "Silver Serpents", "syndic": "Iron Syndicate", "lantern": "Ashen Lanterns", "knives": "Gilded Knives"}
const COLOURS := {"crimson": "c0392b", "serpent": "3f9a52", "syndic": "3d78b8", "lantern": "e0a030", "knives": "2aa3a3"}
const ROOT_OUT := "root_out_enemy_holding"
const HIT := "call_in_hit"
const MELEE := "Combat: Melee Weapons"
const RANGED := "Combat: Ranged Weapons"
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames(n: int = 3) -> void:
	for i in n:
		await process_frame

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
	current_scene.find_child("DebugToggle", true, false).button_pressed = true   # open the DEBUG panel as a tester would
	current_scene.SetAutoPause(false)   # this script runs days with cards left up; auto pause has its own script (auto_pause.gd)
	await frames()
	return current_scene

func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(2)   # the top speed: 2 game days per real second
	for i in days / 2:
		scene.AdvanceClock(1.0)
	if days % 2 == 1:
		scene.AdvanceClock(0.5)
	scene.SetSpeed(0)

func cards_now(scene: Node, group: String) -> Array:
	return scene.get_tree().get_nodes_in_group(group).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func card_texts(card: Node) -> Array:
	return card.find_children("*", "Label", true, false).map(func(l): return l.text)

func dismiss_all(scene: Node) -> void:
	for g in ["result_toast", "loss_toast", "month_end_toast"]:
		for c in cards_now(scene, g):
			c.find_child("DismissButton", true, false).emit_signal("pressed")
			await process_frame
	await frames(2)

func rivals_off(scene: Node) -> Node:
	var panel := scene.find_child("RivalDebug", true, false)
	panel.SetRivalsOn(false)
	return panel

func select(scene: Node, id: String) -> void:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	scene.get_node("%MapArea").Select(id)
	await frames(2)

func mission_row(scene: Node, mission_name: String) -> Button:
	for b in scene.get_node("%ActionContent").find_children("*", "Button", true, false):
		if b.is_in_group("mission_row") and b.get_meta("mission") == mission_name:
			return b
	return null

func row_reason(row: Button) -> String:
	return row.find_child("MissionReason", true, false).text

func rival_name(scene: Node, rid: String) -> String:
	for l in scene.find_child("DebugRivalList", true, false).get_children():
		if l.name == "DebugRival_" + rid:
			return l.text.get_slice(":", 0)
	return ""

func rival_block(scene: Node, rid: String) -> String:
	for l in scene.find_child("DebugRivalList", true, false).get_children():
		if l.name == "DebugRival_" + rid and not l.is_queued_for_deletion():
			return l.text
	return ""

func count_of(block: String, what: String) -> int:
	return int(block.get_slice(what + " (", 1).get_slice(")", 0))

func guild_count(scene: Node) -> int:
	scene.ShowScreen(1)
	await frames(2)
	var n: int = scene.get_node("%GuildScreen").find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Row_") and not c.is_queued_for_deletion()).size()
	scene.ShowScreen(0)
	return n

func popover_named(scene: Node, node_name: String) -> Node:
	return scene.get_node_or_null(node_name)

func any_popover(scene: Node) -> Node:
	for n in ["VictoryPopover", "NoHoldingsPopover", "DissolvedPopover"]:
		if scene.get_node_or_null(n) != null:
			return scene.get_node(n)
	return null

func ui_texts(root_node: Node, out: Array) -> void:
	for c in root_node.get_children():
		if c.name == "DebugPanel":
			continue   # the one place that shows a rival goal (debug builds only, marked for removal)
		if c is Control:
			if c.tooltip_text != "":
				out.append(c.tooltip_text)
			if c is Label or c is Button or c is LinkButton:
				out.append(c.text)
			if c is LineEdit:
				out.append(c.text)
				out.append(c.placeholder_text)
		ui_texts(c, out)

const ALLOWED := ["Refreshes next month. Three candidates each month, plus more from territory you control."]

func goal_words_in(texts: Array) -> Array:
	var hits := []
	for t in texts:
		if str(t) in ALLOWED or (str(t).begins_with("Control ") and str(t).ends_with("(territory)")):
			continue
		var low: String = str(t).to_lower()
		for g in GOALS:
			if low.contains(g):
				hits.append("%s in '%s'" % [g, t])
		if low.contains("goal"):
			hits.append("goal in '%s'" % t)
	return hits

# Opens the mission dialog of a mission in a district, with the rivals' characters left alone.
func open_dialog(scene: Node, district: String, mission_name: String) -> Node:
	await select(scene, district)
	var row := mission_row(scene, mission_name)
	if row == null or row.disabled:
		return null
	row.emit_signal("pressed")
	await frames(2)
	return scene.find_child("MissionDialog", true, false)

# Picks the first n available character rows of the open dialog.
func pick_team(dlg: Node, n: int) -> void:
	var picked := 0
	for b in dlg.find_children("*", "Button", true, false):
		if picked < n and b.is_in_group("character_row") and not b.disabled:
			b.button_pressed = true
			picked += 1
	await frames(2)

func start_label(dlg: Node) -> String:
	return dlg.find_child("StartLabel", true, false).text

func target_rows(dlg: Node) -> Array:
	return dlg.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("target_row"))

func ready_for_target_missions(scene: Node, panel: Node) -> void:
	panel.DebugGrantSkill("player", MELEE, 2)
	panel.DebugGrantSkill("player", RANGED, 2)
	await frames()

func _initialize() -> void:
	root.size = Vector2i(390, 844)   # a phone-sized screen so the UI has room

	# ---- Root Out picker with 0, 1 and 2 targets, result cards ----
	var scene := await start_game(3, 10000, 7)
	var panel := rivals_off(scene)
	var ids: Array = Array(panel.DebugRivalIds())
	var rid: String = ids[0]
	var hq: String = panel.DebugHeadquartersOf(rid)
	var my_hq: String = panel.DebugHeadquartersOf("player")
	await ready_for_target_missions(scene, panel)
	var rname := rival_name(scene, rid)

	# VT-01: 0 targets. With intel 0 the Root Out Enemy Holding and Call in Hit rows are locked "Need intel 5 here"; at intel 5 where no rival holds anything: locked "No target here".
	await select(scene, hq)
	var row := mission_row(scene, "Root Out Enemy Holding")
	var hit := mission_row(scene, "Call in Hit")
	check("VT-01", row != null and row.disabled and row_reason(row) == "Need intel 5 here" and hit != null and hit.disabled and row_reason(hit) == "Need intel 5 here",
		"rival district, intel 0: Root Out '%s', Call in Hit '%s', both locked" % [row_reason(row) if row else "?", row_reason(hit) if hit else "?"])
	panel.DebugSetPlayerIntel(my_hq, 5)
	await select(scene, my_hq)
	row = mission_row(scene, "Root Out Enemy Holding")
	check("VT-01", row != null and row.disabled and row_reason(row) == "No target here", "own district, intel 5, no rival holding: Root Out '%s' (locked)" % (row_reason(row) if row else "?"))

	# VT-02: 1 target. Intel 5 in the rival's district: one holding (its Headquarters), shown with guild name and colour and the kind, preselected; the chance line and checklist are as before.
	panel.DebugSetPlayerIntel(hq, 5)
	var dlg := await open_dialog(scene, hq, "Root Out Enemy Holding")
	check("VT-02", dlg != null, "Root Out opens its dialog at intel 5 next to a rival Headquarters")
	var rows := target_rows(dlg)
	var swatch: ColorRect = rows[0].find_child("GuildColour", true, false) if rows.size() > 0 else null
	check("VT-02", rows.size() == 1 and rows[0].button_pressed and dlg.SelectedTargetGuild() == rid, "%d target row, preselected, guild %s" % [rows.size(), dlg.SelectedTargetGuild()])
	check("VT-02", rows[0].find_child("TargetName", true, false).text == NAMES[rid] and rows[0].find_child("TargetDetail", true, false).text == "Headquarters" and swatch != null and swatch.color.to_html(false) == COLOURS[rid],
		"row shows '%s' / '%s', colour %s" % [rows[0].find_child("TargetName", true, false).text, rows[0].find_child("TargetDetail", true, false).text, swatch.color.to_html(false) if swatch else "?"])
	check("VT-02", dlg.find_child("ChanceLabel", true, false).text.begins_with("Success chance") and dlg.find_child("Req_0", true, false) != null and dlg.find_child("Req_0", true, false).find_child("ReqLabel", true, false).text == MELEE + " 1",
		"chance line '%s' and the requirement checklist are still there" % dlg.find_child("ChanceLabel", true, false).text)
	var send: Button = dlg.find_child("StartButton", true, false)
	check("VT-02", send.disabled and "Needs at least 3 agents" in start_label(dlg), "Start waits for the team: '%s'" % start_label(dlg))
	var texts := []
	ui_texts(scene, texts)
	check("VT-02", goal_words_in(texts).is_empty(), "no goal word in the %d UI texts with the picker open" % texts.size())
	dlg.find_child("CancelButton", true, false).emit_signal("pressed")
	await frames(2)

	# VT-03: 2 targets: add a rival Safehouse in the same district. Two rows, nothing preselected, Start says "Choose a target"; picking the second enables Start.
	panel.DebugAddRivalHolding(rid, "Safehouse", hq)
	dlg = await open_dialog(scene, hq, "Root Out Enemy Holding")
	rows = target_rows(dlg)
	send = dlg.find_child("StartButton", true, false)
	await pick_team(dlg, 3)
	check("VT-03", rows.size() == 2 and not rows[0].button_pressed and not rows[1].button_pressed and dlg.SelectedTargetGuild() == "" and send.disabled and "Choose a target" in start_label(dlg),
		"%d rows, none preselected, Start disabled: '%s'" % [rows.size(), start_label(dlg)])
	check("VT-03", rows[0].find_child("TargetDetail", true, false).text == "Headquarters" and rows[1].find_child("TargetDetail", true, false).text == "Safehouse", "rows: %s, %s" % [rows[0].find_child("TargetDetail", true, false).text, rows[1].find_child("TargetDetail", true, false).text])
	rows[1].button_pressed = true
	await frames(2)
	check("VT-03", not send.disabled and dlg.SelectedTargetGuild() == rid and start_label(dlg).begins_with("Start with"), "second row picked: Start enabled ('%s')" % start_label(dlg))

	# VT-04: the Safehouse is destroyed: the result card says so; the rival stands (still has its Headquarters), no "has fallen" line.
	scene.get_node("%MapScreen").DebugForceChance(100)
	send.emit_signal("pressed")
	await frames(2)
	check("VT-04", scene.find_child("MissionDialog", true, false) == null, "the dialog closed after Start")
	run_days(scene, 31)
	await frames()
	var results := cards_now(scene, "result_toast")
	var lines: Array = card_texts(results[0]) if results.size() > 0 else []
	check("VT-04", results.size() == 1 and ("Safehouse of the %s destroyed" % NAMES[rid]) in lines and lines.filter(func(t): return "has fallen" in t).is_empty(),
		"result card lines: %s" % [lines])
	check("VT-04", count_of(rival_block(scene, rid), "holdings") == 1 and "ELIMINATED" not in rival_block(scene, rid), "the rival has 1 holding left and still stands")
	await dismiss_all(scene)

	# VT-05: Call in Hit: the picker lists the rival's characters located in the district (its four start here), chosen one by one; the result card names the guild.
	dlg = await open_dialog(scene, hq, "Call in Hit")
	rows = target_rows(dlg)
	send = dlg.find_child("StartButton", true, false)
	check("VT-05", dlg != null and rows.size() == 4 and rows.all(func(r): return not r.button_pressed) and send.disabled, "%d agent rows, none preselected, Start disabled" % rows.size())
	check("VT-05", rows[0].find_child("TargetDetail", true, false).text == NAMES[rid] and rows[0].find_child("Portrait", true, false) != null, "row shows portrait, name and '%s'" % rows[0].find_child("TargetDetail", true, false).text)
	rows[2].button_pressed = true
	await pick_team(dlg, 1)
	check("VT-05", not send.disabled and dlg.SelectedTargetGuild() == rid, "agent picked and one character chosen: Start enabled")
	scene.get_node("%MapScreen").DebugForceChance(100)
	send.emit_signal("pressed")
	await frames(2)
	run_days(scene, 31)
	await frames()
	results = cards_now(scene, "result_toast")
	lines = card_texts(results[0]) if results.size() > 0 else []
	check("VT-05", results.size() == 1 and ("A %s agent was eliminated" % NAMES[rid]) in lines, "result card lines: %s" % [lines])
	check("VT-05", count_of(rival_block(scene, rid), "characters") == 3, "the rival has 3 characters left")
	await dismiss_all(scene)

	# VT-06: the rival's last holding is rooted out by the player's own mission: the card says the guild has fallen (only the player's own mission shows this).
	dlg = await open_dialog(scene, hq, "Root Out Enemy Holding")
	rows = target_rows(dlg)
	check("VT-06", dlg != null and rows.size() == 1 and rows[0].button_pressed, "one target (the Headquarters) preselected")
	await pick_team(dlg, 3)
	scene.get_node("%MapScreen").DebugForceChance(100)
	dlg.find_child("StartButton", true, false).emit_signal("pressed")
	await frames(2)
	run_days(scene, 31)
	await frames()
	results = cards_now(scene, "result_toast")
	lines = card_texts(results[0]) if results.size() > 0 else []
	check("VT-06", ("Headquarters of the %s destroyed" % NAMES[rid]) in lines and ("The %s has fallen" % NAMES[rid]) in lines, "result card lines: %s" % [lines])
	check("VT-06", "ELIMINATED" in rival_block(scene, rid) and not scene.GameOver, "the rival is eliminated, two rivals still stand: no game over")
	await dismiss_all(scene)

	# ---- Victory ----
	# VT-07: one rival, the player's own last Root Out ends it: victory popover waits behind the mission result card, then shows the chosen text with one OK; OK to the title; New Game is fresh.
	scene = await start_game(1, 10000, 31)
	panel = rivals_off(scene)
	rid = panel.DebugRivalIds()[0]
	hq = panel.DebugHeadquartersOf(rid)
	await ready_for_target_missions(scene, panel)
	panel.DebugSetPlayerIntel(hq, 5)
	dlg = await open_dialog(scene, hq, "Root Out Enemy Holding")
	await pick_team(dlg, 3)
	scene.get_node("%MapScreen").DebugForceChance(100)
	dlg.find_child("StartButton", true, false).emit_signal("pressed")
	await frames(2)
	run_days(scene, 31)
	await frames()
	check("VT-07", scene.GameOver and cards_now(scene, "result_toast").size() == 1 and any_popover(scene) == null, "the mission eliminated the last rival: game over, the result card shows, the popover waits")
	await dismiss_all(scene)
	var pop := any_popover(scene)
	check("VT-07", pop != null and pop.name == "VictoryPopover" and pop.find_child("MessageLabel", true, false).text == VICTORY and pop.find_children("*", "Button", true, false).size() == 1 and pop.find_child("OkButton", true, false).text == "OK",
		"victory popover '%s' with one OK button" % (pop.find_child("MessageLabel", true, false).text if pop else "<none>"))
	var tc := scene.get_node("%TimeControls")
	var date_before: String = scene.DateText
	scene.SetSpeed(2)
	scene.AdvanceClock(1.0)
	check("VT-07", tc.SpeedValue == 0 and scene.DateText == date_before and pop.get_global_rect() == scene.get_global_rect() and pop.find_child("Scrim", true, false).mouse_filter == Control.MOUSE_FILTER_STOP,
		"game over: clock paused and locked (speed %d, date '%s'), the scrim covers everything and stops touches" % [tc.SpeedValue, scene.DateText])
	pop.find_child("OkButton", true, false).emit_signal("pressed")
	await frames()
	check("VT-07", current_scene.name == "Title", "OK returns to the title screen")
	scene = await start_game(3, 1240, 32)
	check("VT-07", scene.name == "Main" and not scene.GameOver and any_popover(scene) == null and scene.DateText == "1 January 1312" and await guild_count(scene) == 4,
		"New Game after a victory is fresh: date '%s', %d characters, no popover" % [scene.DateText, await guild_count(scene)])

	# VT-08: a scripted run: eliminate the rivals one by one through the DEBUG button; the win comes only with the last one.
	panel = rivals_off(scene)
	ids = Array(panel.DebugRivalIds())
	var gone := 0
	var early_over := false
	for i in ids:
		panel.SelectRival(i)
		scene.find_child("DebugEliminateRival", true, false).emit_signal("pressed")
		await frames(2)
		gone += 1
		if gone < ids.size() and (scene.GameOver or any_popover(scene) != null):
			early_over = true
	check("VT-08", ids.size() == 3 and not early_over and scene.GameOver and any_popover(scene) != null and any_popover(scene).name == "VictoryPopover", "3 rivals eliminated one by one: no popover before the last, then the victory popover")
	check("VT-08", ids.all(func(i): return "ELIMINATED" in rival_block(scene, i)), "every rival block says ELIMINATED")

	# VT-09: force a win while a month-end card shows: the popover waits for the card.
	scene = await start_game(3, 10000, 33)
	panel = rivals_off(scene)
	run_days(scene, 31)
	await frames()
	check("VT-09", cards_now(scene, "month_end_toast").size() == 1, "a month-end card is showing")
	scene.find_child("DebugForceWin", true, false).emit_signal("pressed")
	await frames(2)
	check("VT-09", scene.GameOver and any_popover(scene) == null and cards_now(scene, "month_end_toast").size() == 1, "forced win: game over, the popover waits behind the month-end card")
	await dismiss_all(scene)
	check("VT-09", any_popover(scene) != null and any_popover(scene).name == "VictoryPopover" and any_popover(scene).find_child("MessageLabel", true, false).text == VICTORY, "after the card the victory popover shows")
	any_popover(scene).find_child("OkButton", true, false).emit_signal("pressed")
	await frames()
	check("VT-09", current_scene.name == "Title", "OK returns to the title")

	# ---- No holdings ----
	# VT-10: force the no-holdings loss with a month-end card showing: the text is the chosen sentence, one OK, the popover waits, OK to the title, New Game fresh.
	scene = await start_game(3, 10000, 34)
	panel = rivals_off(scene)
	run_days(scene, 31)
	await frames()
	scene.find_child("DebugForceNoHoldings", true, false).emit_signal("pressed")
	await frames(2)
	check("VT-10", scene.GameOver and any_popover(scene) == null and cards_now(scene, "month_end_toast").size() == 1, "forced loss: game over, the popover waits behind the month-end card")
	await dismiss_all(scene)
	pop = any_popover(scene)
	check("VT-10", pop != null and pop.name == "NoHoldingsPopover" and pop.find_child("MessageLabel", true, false).text == NO_HOLDINGS and pop.find_children("*", "Button", true, false).size() == 1,
		"popover '%s' with one OK button" % (pop.find_child("MessageLabel", true, false).text if pop else "<none>"))
	check("VT-10", scene.get_tree().root.get_node_or_null("DissolvedPopover") == null and scene.get_node_or_null("VictoryPopover") == null, "only the no-holdings popover is shown")
	pop.find_child("OkButton", true, false).emit_signal("pressed")
	await frames()
	check("VT-10", current_scene.name == "Title", "OK returns to the title")
	scene = await start_game(3, 1240, 35)
	check("VT-10", not scene.GameOver and any_popover(scene) == null and scene.DateText == "1 January 1312", "New Game after the loss is fresh")

	# VT-11: the no-holdings loss through a rival's Root Out on the player's last holding (the Headquarters): loss card first, then the popover.
	panel = rivals_off(scene)
	ids = Array(panel.DebugRivalIds())
	my_hq = panel.DebugHeadquartersOf("player")
	check("VT-11", panel.DebugRivalAttacks(ids[0], ROOT_OUT, "player", my_hq, ""), "a rival starts Root Out Enemy Holding on the player's Headquarters")
	run_days(scene, 31)
	await frames()
	var losses := cards_now(scene, "loss_toast")
	check("VT-11", scene.GameOver and losses.size() == 1 and any_popover(scene) == null and card_texts(losses[0])[0].begins_with("Your Headquarters in ") and card_texts(losses[0])[0].ends_with(" was destroyed"),
		"the player was told: %s; the popover waits" % [card_texts(losses[0]) if losses.size() > 0 else "no card"])
	await dismiss_all(scene)
	check("VT-11", any_popover(scene) != null and any_popover(scene).name == "NoHoldingsPopover", "the no-holdings popover shows after the loss card")

	# ---- Loss notices, rival-vs-rival silence, the map ----
	# VT-12: a rival destroys the player's Safehouse and kills a character: stone cards, the map and the guild list follow at once.
	scene = await start_game(3, 10000, 36)
	panel = rivals_off(scene)
	ids = Array(panel.DebugRivalIds())
	my_hq = panel.DebugHeadquartersOf("player")
	var ms := scene.get_node("%MapScreen")
	var map := scene.get_node("%MapArea")
	ms.DebugAddHolding("Safehouse", my_hq)
	await frames()
	check("VT-12", map.DisplayHasSafehouse(my_hq), "the player's Safehouse is drawn on the map")
	check("VT-12", panel.DebugRivalAttacks(ids[0], ROOT_OUT, "player", my_hq, "Safehouse"), "a rival starts Root Out Enemy Holding on the Safehouse")
	run_days(scene, 31)
	await frames()
	losses = cards_now(scene, "loss_toast")
	var loss_lines: Array = card_texts(losses[0]) if losses.size() > 0 else []
	check("VT-12", losses.size() == 1 and loss_lines.size() > 0 and loss_lines[0].begins_with("Your Safehouse in ") and loss_lines[0].ends_with(" was destroyed") and cards_now(scene, "result_toast").is_empty(),
		"loss card: %s" % [loss_lines])
	check("VT-12", not map.DisplayHasSafehouse(my_hq) and map.DisplayIsHeadquarters(my_hq) and map.DisplayOwnerOf(my_hq) == "You", "the map shows the Safehouse gone at once, the Headquarters and the territory still yours")
	var hold_texts := []
	ui_texts(scene.get_node("%HoldingsScreen"), hold_texts)
	check("VT-12", hold_texts.filter(func(t): return "Safehouse" in str(t)).is_empty(), "the Holdings screen no longer lists a Safehouse")
	await dismiss_all(scene)
	var before := await guild_count(scene)
	check("VT-12", panel.DebugRivalAttacks(ids[0], HIT, "player", my_hq, ""), "the rival starts Call in Hit on a character of the player")
	run_days(scene, 31)
	await frames()
	losses = cards_now(scene, "loss_toast")
	loss_lines = card_texts(losses[0]) if losses.size() > 0 else []
	check("VT-12", losses.size() == 1 and loss_lines.size() > 0 and loss_lines[0].ends_with(" was killed by %s" % NAMES[ids[0]]) and await guild_count(scene) == before - 1, "loss card: %s; the roster has %d (was %d)" % [loss_lines, await guild_count(scene), before])
	await dismiss_all(scene)

	# VT-13: rival-vs-rival events are never reported: one rival roots out another's Headquarters (the target guild falls) and a third is hit; no result card, no loss card, no text names them.
	scene = await start_game(3, 10000, 37)
	panel = rivals_off(scene)
	ids = Array(panel.DebugRivalIds())
	var b_hq: String = panel.DebugHeadquartersOf(ids[1])
	check("VT-13", panel.DebugRivalAttacks(ids[0], ROOT_OUT, ids[1], b_hq, ""), "rival A starts Root Out Enemy Holding on rival B's Headquarters")
	var c_hq: String = panel.DebugHeadquartersOf(ids[2])
	check("VT-13", panel.DebugRivalAttacks(ids[2], HIT, ids[0], panel.DebugHeadquartersOf(ids[0]), ""), "rival C starts Call in Hit on a character of rival A")
	run_days(scene, 31)
	await frames()
	await select(scene, b_hq)
	var all_texts := []
	ui_texts(scene, all_texts)
	var leak := all_texts.filter(func(t): return "has fallen" in str(t) or "was destroyed" in str(t) or "destroyed" in str(t) or "eliminated" in str(t) or "was killed" in str(t))
	check("VT-13", "ELIMINATED" in rival_block(scene, ids[1]) and cards_now(scene, "result_toast").is_empty() and cards_now(scene, "loss_toast").is_empty() and leak.is_empty() and not scene.GameOver,
		"rival B fell (DEBUG panel only); result cards %d, loss cards %d, texts mentioning an event: %s" % [cards_now(scene, "result_toast").size(), cards_now(scene, "loss_toast").size(), leak])

	# ---- A year of play ----
	# VT-14: 365 days at 2x with 3 rivals playing: ends in a win, a loss or day 365, no error; at the end no UI text shows a rival goal.
	scene = await start_game(3, 10000, 21)
	var day := 0
	while day < 365 and not scene.GameOver:
		run_days(scene, 1)
		day += 1
		if day % 10 == 0:
			await frames()
	await frames()
	await dismiss_all(scene)
	await frames(2)
	var outcome := "day %d reached" % day
	if scene.GameOver:
		pop = any_popover(scene)
		outcome = "game over on %s: %s" % [scene.DateText, pop.name if pop else "no popover"]
	check("VT-14", (scene.GameOver and any_popover(scene) != null) or (not scene.GameOver and day == 365), "365-day run at 2x with 3 rivals: %s" % outcome)
	texts = []
	ui_texts(scene, texts)
	var hits := goal_words_in(texts)
	check("VT-14", texts.size() > 20 and hits.is_empty(), "%d UI texts scanned outside the DEBUG panel, goal words: %s" % [texts.size(), hits])

	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(0 if failures == 0 else 1)
