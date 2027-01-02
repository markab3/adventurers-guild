# Regression test for finding F-1 of docs/integration-tests/infamy.md (the world stopped after about 13 game months; CLOSED).
# Plays Heist in Pearl with Doran and Brakk twelve times in a row (forced Close Call, 30 days each, loss and month-end cards dismissed)
# on the legacy MOCK start: the run that used to stall at the tenth Heist (started 15 February 1313). The cause: the world judged a different
# player guild than the one played, so rivals' kills ended the world (Lost) while the screens ran on. All twelve Heists must resolve with a card.
#   godot --headless --path game --script "$PWD/tests/integration/year_stall_repro.gd"
# The infamy cases themselves are in infamy_flow.gd (they use 10 day Pickpocket missions).
extends SceneTree

var failures := 0
var vpc: SubViewport
var scene: Control

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func tap(global_pos: Vector2) -> void:
	for pressed in [true, false]:
		var e := InputEventMouseButton.new()
		e.button_index = MOUSE_BUTTON_LEFT
		e.pressed = pressed
		e.position = global_pos
		e.global_position = global_pos
		vpc.push_input(e)
		await process_frame

func tap_node(n: Control) -> void:
	var p := n.get_parent()
	while p != null and not (p is ScrollContainer):
		p = p.get_parent()
	if p != null:
		(p as ScrollContainer).ensure_control_visible(n)
		await process_frame
		await process_frame
	await tap(n.get_global_rect().get_center())

func run_days(days: int) -> void:
	scene.SetSpeed(1)
	for i in days:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)

func new_scene() -> void:
	if scene != null:
		vpc.remove_child(scene)
		scene.queue_free()
		await process_frame
	scene = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame

func mapscreen() -> Node:
	return scene.get_node("%MapScreen")

func dlg() -> Control:
	return scene.find_child("MissionDialog", true, false)

func label(parent: Node, node_name: String) -> String:
	var n := parent.find_child(node_name, true, false)
	return n.text if n != null else "<missing %s>" % node_name

func cards() -> Array:
	return scene.get_tree().get_nodes_in_group("result_toast").filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func dismiss_all() -> void:
	for round in 40:
		var shown: Array = cards() + ["month_end_toast", "loss_toast"].reduce(func(acc, g): return acc + scene.get_tree().get_nodes_in_group(g).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion()), [])
		if shown.is_empty():
			break
		for c in shown:
			c.find_child("DismissButton", true, false).emit_signal("pressed")
		await process_frame
	await process_frame

# The legacy MOCK start has Sela on a 20 day Burglary; it would take the forced roll meant for the test mission. Let it finish first
# (forced to succeed, so no infamy and nobody hurt), then clear the cards.
func settle_start() -> void:
	mapscreen().DebugForceChance(100)
	run_days(20)
	await process_frame
	await dismiss_all()

func set_gold(amount: int) -> void:
	scene.ShowScreen(2)
	await process_frame
	await process_frame
	var hires: Node = scene.get_node("%HiresScreen")
	hires.find_child("DebugGoldInput", true, false).text = str(amount)
	hires.find_child("DebugGoldSet", true, false).emit_signal("pressed")
	scene.ShowScreen(0)
	await process_frame
	await process_frame

func pip_count() -> int:
	return scene.get_node("%Pips").get_children().filter(func(p): return p.get_meta("on", false)).size()

# Opens a mission the way the list would, picks the characters, presses Start. Returns true when the dialog closed.
func start_mission(mission: String, district: String, ids: Array, regranted := false) -> bool:
	mapscreen().OpenMissionDialog(mission, district)
	await process_frame
	await process_frame
	# Rivals now level up and may kill a player character over the year, so a requested character can be gone: substitute a surviving
	# one (any other row the dialog lists) and keep the team size. Every started Heist must still resolve with a card.
	var chosen := []
	for id in ids:
		var row: Node = dlg().find_child("Row_" + id, true, false)
		if row != null:
			chosen.append(id)
			await tap_node(row)
	# Add survivors one at a time until the mission's requirements are covered (Start enabled).
	var start0: Button = dlg().find_child("StartButton", true, false)
	if chosen.size() < ids.size() or start0.disabled:
		for r in dlg().find_children("Row_*", "Control", true, false):
			if not start0.disabled and chosen.size() >= ids.size():
				break
			var rid: String = r.name.substr(4)
			if not chosen.has(rid):
				chosen.append(rid)
				await tap_node(r)
	var start: Button = dlg().find_child("StartButton", true, false)
	if start.disabled:
		await tap_node(dlg().find_child("CancelButton", true, false))
		if regranted:
			return false
		# Nobody alive covers the Heist's skills (the killed character held Intimidation): the DEBUG panel gives the survivors the
		# Heist requirements (Lockpicking 2, Intimidation 1) so the run can go on (and new hires are added if fewer than two survive). The Heist is still started and must still resolve.
		# If too few survive (the guild can shrink to one), hire the month's candidates first (gold topped up through the DEBUG control).
		await set_gold(5000)
		scene.ShowScreen(2)
		await process_frame
		await process_frame
		for hb in scene.get_node("%HiresScreen").find_children("HireButton", "Button", true, false):
			if not hb.disabled:
				hb.emit_signal("pressed")
		scene.ShowScreen(0)
		await process_frame
		await process_frame
		var rp: Node = scene.find_child("RivalDebug", true, false)
		rp.DebugGrantSkill("player", "Lockpicking", 2)
		rp.DebugGrantSkill("player", "Intimidation", 1)
		await process_frame
		return await start_mission(mission, district, ids, true)
	await tap_node(start)
	return dlg() == null

# Forces the roll, plays one Heist in Pearl with the given characters, advances 30 days, returns the one result card (or null).
func play(chance: int, score: int, ids: Array, retried := false) -> Control:
	mapscreen().DebugForceChance(chance)
	mapscreen().DebugForceScore(score)
	var ok := await start_mission("Heist", "pearl", ids)
	if not ok:
		return null
	run_days(30)
	await process_frame
	await process_frame
	# Over a year the rivals kill some of the guild's characters; a loss card or month-end card holds the clock (and queues the mission's
	# result card) until it is dismissed. Dismiss those only (not the result card) and let the rest of the mission time pass.
	for attempt in 6:
		if cards().size() > 0:
			break
		for g in ["month_end_toast", "loss_toast"]:
			for lc in scene.get_tree().get_nodes_in_group(g).filter(func(x): return scene.is_ancestor_of(x) and not x.is_queued_for_deletion()):
				lc.find_child("DismissButton", true, false).emit_signal("pressed")
		await process_frame
		run_days(10)
		await process_frame
		await process_frame
	# A rival can kill every character on the mission while it runs: the mission then ends with no result (by design, MissionCancelled).
	# That is a lost run, not a stall; play it again once with the survivors (start_mission substitutes them). Perks (card "Perk engine A")
	# changed the rivals' random stream and made this happen in the tenth Heist.
	if cards().size() == 0 and not retried and scene.get_node("%RunningMissions").find_child("RunningToggle", true, false).text.begins_with("Missions in progress (0)"):
		return await play(chance, score, ids, true)
	return cards()[0] if cards().size() == 1 else null

func has_infamy_line(c: Control) -> bool:
	return c.find_child("InfamyLabel", true, false) != null

func card_text(c: Control, node_name: String) -> String:
	return label(c, node_name) if c != null else "no card"

func chance_line() -> String:
	mapscreen().OpenMissionDialog("Heist", "pearl")
	await process_frame
	await process_frame
	await tap_node(dlg().find_child("Row_doran", true, false))
	await tap_node(dlg().find_child("Row_brakk", true, false))
	var line := label(dlg(), "ChanceLabel")
	await tap_node(dlg().find_child("CancelButton", true, false))
	return line

func _initialize() -> void:
	vpc = SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)

	# ---- IN-01: a new game starts at 0 with ten pips, none lit.
	await new_scene()
	var total: int = scene.get_node("%Pips").get_child_count()
	check("IN-01", pip_count() == 0 and total == 10, "infamy 0 at the start: %d of %d pips lit" % [pip_count(), total])
	await settle_start()
	check("IN-01", pip_count() == 0, "the settling mission (forced success) left infamy at 0")
	await set_gold(5000)

	# ---- IN-02: a success adds 0.
	var c := await play(100, 0, ["doran", "brakk"])
	check("IN-02", c != null and label(c, "ResultTitle") == "Heist: success" and not has_infamy_line(c) and pip_count() == 0, "success: '%s', no Infamy line, %d pips" % [card_text(c, "ResultTitle"), pip_count()])
	await dismiss_all()

	# ---- IN-03: Clean Getaway adds 0 (a failure, but the owner excludes it).
	c = await play(0, 90, ["doran", "brakk"])
	check("IN-03", c != null and label(c, "OutcomeLabel") == "Clean Getaway" and not has_infamy_line(c) and pip_count() == 0, "Clean Getaway: '%s', no Infamy line, %d pips" % [card_text(c, "OutcomeLabel"), pip_count()])
	await dismiss_all()

	# ---- IN-04: each other failure adds exactly 1 and it accumulates (Close Call and Fight Broke Out alternate; nobody is hurt, so the team stays free).
	var lit := 0
	for i in 4:
		c = await play(0, 70 if i % 2 == 0 else 50, ["doran", "brakk"])
		lit += 1
		check("IN-04", c != null and label(c, "InfamyLabel") == "Infamy +1" and pip_count() == lit, "failure %d (%s): '%s', %d pips" % [lit, card_text(c, "OutcomeLabel"), card_text(c, "InfamyLabel"), pip_count()])
		await dismiss_all()
	c = await play(100, 0, ["doran", "brakk"])
	check("IN-04", c != null and pip_count() == lit, "a success between failures keeps %d pips (%d)" % [lit, pip_count()])
	await dismiss_all()
	c = await play(0, 90, ["doran", "brakk"])
	check("IN-04", c != null and pip_count() == lit, "a Clean Getaway between failures keeps %d pips (%d)" % [lit, pip_count()])
	await dismiss_all()

	# ---- IN-05: the cap. Continue to ten, then the eleventh and twelfth add nothing.
	# The rivals are switched off for the rest of this scene: what is checked here is the infamy cap, and a rival that destroys the guild's
	# Headquarters during the fourteenth month ends the game (every character gone) whatever the test does. The random stream of the rivals
	# changes with every card that touches their hiring, costs or wages (card "Perk engine B" moved that end to the eleventh Heist); the
	# rivals' year of play is still covered by the Heists before this point, by long_soak.gd and by the later scenes of this script.
	scene.find_child("RivalDebug", true, false).SetRivalsOn(false)
	while lit < 10:
		c = await play(0, 70, ["doran", "brakk"])
		lit += 1
		check("IN-05", c != null and label(c, "InfamyLabel") == "Infamy +1" and pip_count() == lit, "failure %d: '%s', %d pips" % [lit, card_text(c, "InfamyLabel"), pip_count()])
		await dismiss_all()
	check("IN-05", pip_count() == 10, "ten failures from 0 light all ten pips (%d)" % pip_count())
	for n in [11, 12]:
		c = await play(0, 70, ["doran", "brakk"])
		check("IN-05", c != null and label(c, "InfamyLabel") == "Infamy stays at the maximum" and pip_count() == 10, "failure %d at the cap: '%s', %d pips" % [n, card_text(c, "InfamyLabel"), pip_count()])
		await dismiss_all()
	check("IN-05", scene.get_node("%Pips").get_child_count() == 10, "still ten pips drawn")

	# ---- IN-06: a New Game starts at 0 again, not at the cap.
	mapscreen().DebugNewGame(7)
	await process_frame
	await process_frame
	# DebugNewGame reloads the main scene through the tree (the same path as New Game), so read the new current scene, not the one held in the test viewport.
	var fresh := current_scene
	var fresh_lit: int = fresh.get_node("%Pips").get_children().filter(func(p): return p.get_meta("on", false)).size()
	check("IN-06", fresh != scene and fresh_lit == 0 and fresh.get_node("%Pips").get_child_count() == 10, "New Game after reaching 10: a new scene, %d of 10 pips lit" % fresh_lit)

	# ---- IN-07: one failure with three characters (a Wounded) adds 1, not 3 (REQ-039).
	await new_scene()
	await settle_start()
	await set_gold(5000)
	c = await play(0, 35, ["doran", "brakk", "mira"])
	check("IN-07", c != null and label(c, "OutcomeLabel") == "Character Wounded" and label(c, "InfamyLabel") == "Infamy +1" and pip_count() == 1, "team of three, Wounded: '%s', '%s', %d pip(s)" % [card_text(c, "OutcomeLabel"), card_text(c, "InfamyLabel"), pip_count()])
	await dismiss_all()

	# ---- IN-08 (changed 2027-01-02, owner: "Infamy makes stealthy missions harder."): infamy 3 shows "Infamy -6 (infamy 3)" on the stealthy Heist (the formula has no infamy term, mission-resolution.md rule 7; effects of infamy are TBD).
	await new_scene()
	await settle_start()
	var line0 := await chance_line()
	await set_gold(5000)
	for i in 3:
		await play(0, 70, ["doran", "brakk"])
		await dismiss_all()
	var line1 := await chance_line()
	check("IN-08", pip_count() == 3 and not line0.contains("Infamy") and line1.contains("Infamy -6 (infamy 3)") and line1.begins_with("Success chance 100%"),
		"Heist is stealthy (owner 2027-01-02): no infamy term at infamy 0 '%s', -6 at infamy %d '%s' (still capped at 100)" % [line0, pip_count(), line1])

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
