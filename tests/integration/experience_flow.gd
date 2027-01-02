# Integration check: experience points shared among mission participants and the level-up fee (cases XP-01..XP-10).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/experience_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner statements (2027-01-01, verbatim in docs/features/character-progression.md): split experience across all characters that
# took part; 4 characters on a patrol get 0.25 each; "Round up instead of down so that if I send 3 characters on patrol 3 times, they
# all level up"; "Add a gold charge for leveling up - 20 gold". Chosen (owner may change): the fee is per skill level taken, charged on
# Save; the shares are rounded up to hundredths; the display wording. Mission numbers are MOCK. Missions are forced to succeed or fail
# with the DEBUG roll controls (debug builds). Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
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
	await process_frame

func run_days(days: int) -> void:
	scene.SetSpeed(1)
	for i in days:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)

func mapscreen() -> Node:
	return scene.get_node("%MapScreen")

func dlg() -> Control:
	return scene.find_child("MissionDialog", true, false)

func cards() -> Array:
	return scene.get_tree().get_nodes_in_group("result_toast").filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func lines_of(c: Node) -> Array:
	return c.find_children("*", "Label", true, false).map(func(l): return l.text)

func dismiss_all() -> void:
	for round in 40:
		var shown: Array = cards() + ["month_end_toast", "loss_toast"].reduce(func(acc, g): return acc + scene.get_tree().get_nodes_in_group(g).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion()), [])
		if shown.is_empty():
			break
		for c in shown:
			c.find_child("DismissButton", true, false).emit_signal("pressed")
		await process_frame
	await process_frame

func gold() -> int:
	return int(scene.get_node("%GoldLabel").text.trim_prefix("GOLD ").replace(",", ""))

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

func new_scene() -> void:
	if scene != null:
		vpc.remove_child(scene)
		scene.queue_free()
		await process_frame
	scene = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	scene.SetAutoPause(false)
	var rivals_toggle: Button = scene.find_child("DebugRivalsToggle", true, false)
	if rivals_toggle != null:
		rivals_toggle.button_pressed = false

# The legacy MOCK start has Sela on a 20 day Burglary; finish it first (forced success) so it does not take a forced roll meant for a test mission.
func fresh_game() -> void:
	await new_scene()
	mapscreen().DebugForceChance(100)
	run_days(20)
	await process_frame
	await dismiss_all()
	await set_gold(5000)

func start_mission(mission: String, district: String, ids: Array) -> bool:
	mapscreen().OpenMissionDialog(mission, district)
	await process_frame
	await process_frame
	for id in ids:
		await tap_node(dlg().find_child("Row_" + id, true, false))
	var start: Button = dlg().find_child("StartButton", true, false)
	if start.disabled:
		return false
	await tap_node(start)
	return dlg() == null

# Forces the roll, plays one Patrol (20 days), returns the result card lines.
func patrol(ids: Array, chance: int, score: int = 100) -> Array:
	mapscreen().DebugForceChance(chance)
	mapscreen().DebugForceScore(score)
	if not await start_mission("Patrol", "slums", ids):
		return []
	run_days(20)
	await process_frame
	await process_frame
	var cs := cards()
	var out: Array = lines_of(cs[0]) if cs.size() == 1 else []
	await dismiss_all()
	return out

func guild() -> Control:
	return scene.get_node("%GuildScreen")

func show_guild() -> void:
	scene.get_node("%MapTab").button_pressed = true   # so the Guild tab press below is a real change even when the tab button is already down
	await process_frame
	scene.get_node("%GuildTab").button_pressed = true
	await process_frame
	await process_frame

func row(id: String) -> Node:
	for r in guild().find_children("Row_*", "PanelContainer", true, false):
		if String(r.name) == "Row_" + id:
			return r
	return null

func name_of(id: String) -> String:
	return row(id).find_child("NameLabel", true, false).text

func text_of(id: String, label: String) -> String:
	var r := row(id)
	return r.find_child(label, true, false).text if r != null else "<no row %s>" % id

func open_level_up(id: String) -> Node:
	await show_guild()
	var b: Button = row(id).find_child("LevelUpButton", true, false) if row(id) != null else null
	if b == null:
		print("INFO no level-up button on row %s (row present: %s, progress '%s')" % [id, row(id) != null, text_of(id, "ProgressLabel")])
		return null
	await tap_node(b)
	var lu: Node = guild().find_child("LevelUpScreen", true, false)
	if lu == null:
		await process_frame
		await process_frame
		lu = guild().find_child("LevelUpScreen", true, false)
		print("INFO level-up screen for %s after extra frames: %s (button rect %s, disabled %s, visible %s)" % [id, lu, b.get_global_rect(), b.disabled, b.is_visible_in_tree()])
	return lu

func skill_row(lu: Node, skill: String) -> Button:
	for b in lu.find_children("*", "Button", true, false):
		if b.is_in_group("skill_row") and b.get_meta("skill") == skill:
			return b
	return null

func states(b: Node) -> Array:
	return b.find_child("Circles", true, false).get_children().map(func(c): return c.get_meta("state"))

func _initialize() -> void:
	vpc = SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	await fresh_game()

	# XP-01: the mission dialog shows the XP value, required items only (Patrol 1, Heist 3).
	mapscreen().OpenMissionDialog("Patrol", "slums")
	await process_frame
	await process_frame
	var t1: String = dlg().find_child("XpValueLabel", true, false).text
	await tap_node(dlg().find_child("CancelButton", true, false))
	mapscreen().OpenMissionDialog("Heist", "pearl")
	await process_frame
	await process_frame
	var t2: String = dlg().find_child("XpValueLabel", true, false).text
	await tap_node(dlg().find_child("CancelButton", true, false))
	check("XP-01", t1 == "XP value: 1 (shared among the team)" and t2 == "XP value: 3 (shared among the team)", "Patrol '%s', Heist '%s'" % [t1, t2])

	# XP-02: four characters on a 1-point Patrol get 0.25 each (owner example): result card lists each share, the Guild rows show the XP.
	await show_guild()
	var ids := ["brakk", "doran", "pim", "mira"]
	var names := {}
	for id in ids:
		names[id] = name_of(id)
	var lines: Array = await patrol(ids, 100)
	var all_quarters: bool = lines.size() > 0 and lines[0] == "Patrol: success"
	for id in ids:
		all_quarters = all_quarters and ("%s +0.25 XP" % names[id]) in lines
	check("XP-02", all_quarters, "card lines: %s" % [lines])
	await show_guild()
	check("XP-02", text_of("brakk", "XpLabel") == "XP 0.25 of 1" and text_of("doran", "XpLabel") == "XP 0.25 of 2", "Brakk '%s', Doran '%s'" % [text_of("brakk", "XpLabel"), text_of("doran", "XpLabel")])
	check("XP-02", text_of("pim", "XpLabel") == "XP 1.25 of 2" and text_of("mira", "XpLabel") == "XP 1.25 of 3", "Pim '%s' (level 2, had 1), Mira '%s' (level 3, had 1)" % [text_of("pim", "XpLabel"), text_of("mira", "XpLabel")])
	check("XP-02", text_of("brakk", "ProgressLabel") == "Level 1 \u00b7 Missions: 1 attempted, 1 succeeded", "counts stay whole missions: '%s'" % text_of("brakk", "ProgressLabel"))

	# XP-03: 3 characters on Patrol three times: 0.34 each (1/3 rounded up), 1.02 in total, and Brakk (level 1) levels up (owner example).
	await fresh_game()
	await show_guild()
	var trio := ["brakk", "doran", "pim"]
	var third: Array = []
	var shares_ok := true
	var after_two := ""
	for i in 3:
		var l: Array = await patrol(trio, 100)
		shares_ok = shares_ok and ("%s +0.34 XP" % name_of("brakk")) in l
		third = l
		await show_guild()
		if i == 1:
			after_two = text_of("brakk", "XpLabel")
	check("XP-03", shares_ok, "Brakk got +0.34 XP on each of the three patrols")
	check("XP-03", after_two == "XP 0.68 of 1" and text_of("brakk", "XpLabel") == "XP 0.02 of 2" and text_of("brakk", "ProgressLabel").begins_with("Level 2 "), "after two '%s', after three '%s' '%s'" % [after_two, text_of("brakk", "XpLabel"), text_of("brakk", "ProgressLabel")])
	check("XP-03", ("%s can level up (Guild screen)" % name_of("brakk")) in third and row("brakk").find_child("LevelUpButton", true, false) != null, "third card and the green arrow show the level-up")

	# XP-04: a failure gives no experience (the attempt still counts).
	var before_xp: String = text_of("brakk", "XpLabel")
	var fail_lines: Array = await patrol(["brakk"], 0, 100)
	var any_xp := fail_lines.any(func(l): return " XP" in l)
	await show_guild()
	check("XP-04", fail_lines.size() > 0 and fail_lines[0] == "Patrol: failure" and not any_xp and text_of("brakk", "XpLabel") == before_xp, "failure card has no XP line; Brakk '%s' -> '%s'" % [before_xp, text_of("brakk", "XpLabel")])
	check("XP-04", "4 attempted, 3 succeeded" in text_of("brakk", "ProgressLabel"), "counts: '%s'" % text_of("brakk", "ProgressLabel"))

	# XP-05: the level-up screen header shows the same XP line, the fee and the draft cost.
	var lu: Node = await open_level_up("brakk")
	check("XP-05", lu != null and lu.find_child("InfoCard", true, false).find_child("XpLabel", true, false).text == text_of("brakk", "XpLabel"), "header XP '%s'" % (lu.find_child("InfoCard", true, false).find_child("XpLabel", true, false).text if lu != null else "<no screen>"))
	check("XP-05", lu.find_child("CostLabel", true, false).text == "Cost: 20 gold per level" and lu.find_child("DraftCostLabel", true, false).text == "Draft cost: 0 gold", "'%s', '%s'" % [lu.find_child("CostLabel", true, false).text, lu.find_child("DraftCostLabel", true, false).text])
	await tap_node(lu.find_child("CancelButton", true, false))

	# XP-06: Save charges 20 gold per skill level taken, once, and the arrow goes away; tapping alone charges nothing.
	await set_gold(1000)
	lu = await open_level_up("mira")
	var acro := skill_row(lu, "Acrobatics")
	await tap_node(acro)
	check("XP-06", lu.find_child("DraftCostLabel", true, false).text == "Draft cost: 20 gold" and gold() == 1000, "after the tap: '%s', gold still %d" % [lu.find_child("DraftCostLabel", true, false).text, gold()])
	await tap_node(lu.find_child("SaveButton", true, false))
	check("XP-06", guild().find_child("LevelUpScreen", true, false) == null and gold() == 980, "saved: gold %d (1000 - 20)" % gold())
	await show_guild()
	check("XP-06", row("mira").find_child("LevelUpButton", true, false) == null, "Mira's arrow is gone after spending her level-up")

	# XP-07: Cancel charges nothing and keeps the level-up pending (Brakk still has his).
	lu = await open_level_up("brakk")
	var first_open: Button = null
	for b in lu.find_children("*", "Button", true, false):
		if b.is_in_group("skill_row") and not b.disabled:
			first_open = b
			break
	await tap_node(first_open)
	await tap_node(lu.find_child("CancelButton", true, false))
	await show_guild()
	check("XP-07", gold() == 980 and row("brakk").find_child("LevelUpButton", true, false) != null, "gold %d, arrow still on Brakk" % gold())

	# XP-08: with too little gold a tap is refused with the reason, the level-up stays pending, Save charges nothing.
	await set_gold(10)
	lu = await open_level_up("brakk")
	var target: Button = null
	for b in lu.find_children("*", "Button", true, false):
		if b.is_in_group("skill_row") and b.find_child("ReasonLabel", true, false).text == "Not enough gold (need 20)":
			target = b
			break
	check("XP-08", target != null and target.disabled, "a skill row shows 'Not enough gold (need 20)'")
	if target != null:
		await tap_node(target)
	check("XP-08", lu.find_child("PendingLabel", true, false).text == "Level-ups to spend: 1" and lu.find_child("DraftCostLabel", true, false).text == "Draft cost: 0 gold", "pending '%s', draft '%s'" % [lu.find_child("PendingLabel", true, false).text, lu.find_child("DraftCostLabel", true, false).text])
	await tap_node(lu.find_child("SaveButton", true, false))
	await show_guild()
	check("XP-08", gold() == 10 and row("brakk").find_child("LevelUpButton", true, false) != null, "gold stays %d, Brakk keeps the level-up" % gold())

	# XP-09: the draft cost is 20 per level taken and Save takes exactly that (Pim has one pending level-up; the 2 and 3 level totals are in xUnit).
	await set_gold(500)
	lu = await open_level_up("pim")
	var taken := 0
	if lu != null:
		for b in lu.find_children("*", "Button", true, false):
			if b.is_in_group("skill_row") and not b.disabled and taken < 1:
				await tap_node(b)
				taken += 1
		check("XP-09", lu.find_child("DraftCostLabel", true, false).text == "Draft cost: %d gold" % (20 * taken), "draft '%s' for %d level(s)" % [lu.find_child("DraftCostLabel", true, false).text, taken])
		await tap_node(lu.find_child("SaveButton", true, false))
		check("XP-09", gold() == 500 - 20 * taken, "gold %d after saving %d level(s)" % [gold(), taken])
	else:
		check("XP-09", false, "Pim has no pending level-up")

	# XP-10: DEBUG success button awards 1 point and says so.
	await show_guild()
	var dbg: Button = row("doran").find_child("DebugSuccessButton", true, false)
	check("XP-10", dbg != null and dbg.text == "+1 attempt, success (1 XP)", "debug button '%s'" % (dbg.text if dbg != null else "<none>"))

	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
