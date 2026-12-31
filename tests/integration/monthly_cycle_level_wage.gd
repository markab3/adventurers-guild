# Integration check: a level gained in a real mission raises the wage (case MC-03b), pass 2026-12-31 #3.
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/monthly_cycle_level_wage.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# REQ-054: a character's wage is 20 + 5 per level past 1, computed from the current level. Doran (legacy MOCK roster, 2 successes = level 2)
# succeeds a forced Pickpocket: his third success total is level 3. The status bar bracket must rise by 5 as soon as the result card is in,
# the Guild header must agree, and the next month end must pay it. Scaffolding copied from infamy_flow.gd. Headless: dummy renderer.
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

# Forces the roll, plays one Pickpocket in the Market with the given characters, advances 10 days, returns the one result card (or null).
func play(chance: int, score: int, ids: Array) -> Control:
	mapscreen().DebugForceChance(chance)
	mapscreen().DebugForceScore(score)
	var ok := await start_mission("Pickpocket", "market", ids)
	if not ok:
		return null
	run_days(10)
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
	return cards()[0] if cards().size() == 1 else null

func has_infamy_line(c: Control) -> bool:
	return c.find_child("InfamyLabel", true, false) != null

func card_text(c: Control, node_name: String) -> String:
	return label(c, node_name) if c != null else "no card"


func num(s: String) -> int:
	return int(s.replace(",", ""))

func status_wages() -> int:
	return num(scene.get_node("%WagesLabel").text.trim_prefix("(-").trim_suffix(")"))

func status_gold() -> int:
	return num(scene.get_node("%GoldLabel").text.trim_prefix("GOLD "))

func guild_rows() -> Array:
	scene.ShowScreen(1)
	await process_frame
	await process_frame
	return scene.get_node("%GuildScreen").find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Row_") and not c.is_queued_for_deletion())

func level_of(id: String) -> int:
	for r in await guild_rows():
		if r.name == "Row_" + id:
			return int(r.find_child("ProgressLabel", true, false).text.split(" ")[1])
	return -1

func header_wages() -> int:
	scene.ShowScreen(1)
	await process_frame
	await process_frame
	for l in scene.get_node("%GuildScreen").find_children("*", "Label", true, false):
		if " gold per month" in l.text:
			return num(l.text.get_slice(", ", 1).get_slice(" ", 0))
	return -1

func _initialize() -> void:
	vpc = SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	await new_scene()
	await settle_start()
	await set_gold(100000)
	var lvl0: int = await level_of("doran")
	var w0 := status_wages()
	var h0: int = await header_wages()
	check("MC-03b", w0 == h0 and lvl0 >= 1, "start: doran level %d, status wages %d = Guild header %d" % [lvl0, w0, h0])
	# Doran is level 2 at the start; two forced successes in a row reach level 3 (the first success is not yet a level, the second is).
	var c := await play(100, 0, ["doran"])
	await dismiss_all()
	check("MC-03b", await level_of("doran") == lvl0 and status_wages() == w0, "one success is not a level: doran level %d, wages %d" % [await level_of("doran"), status_wages()])
	c = await play(100, 0, ["doran"])
	var ok_card: bool = c != null and label(c, "ResultTitle") == "Pickpocket: success"
	await dismiss_all()
	var lvl1: int = await level_of("doran")
	var w1 := status_wages()
	var h1: int = await header_wages()
	check("MC-03b", ok_card and lvl1 == lvl0 + 1 and w1 == w0 + 5 and h1 == w1, "success card %s: doran level %d -> %d, status wages %d -> %d (+5), Guild header %d" % [ok_card, lvl0, lvl1, w0, w1, h1])
	# run to the next month end: the card pays the new total
	var g := status_gold()
	var paid := -1
	for day in 70:
		run_days(1)
		await process_frame
		var mc := scene.get_tree().get_nodes_in_group("month_end_toast").filter(func(x): return scene.is_ancestor_of(x) and not x.is_queued_for_deletion())
		if mc.size() > 0:
			for t in mc[0].find_children("*", "Label", true, false).map(func(l): return l.text):
				if String(t).begins_with("Wages paid for "):
					paid = num(String(t).get_slice(": ", 1))
			break
		await dismiss_all_results()
	check("MC-03b", paid == w1, "the month end pays %d (status bracket before it: %d)" % [paid, w1])
	print("RESULT: %s (%d failure(s))" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)

# Result cards of missions queue the month card behind them: dismiss them only.
func dismiss_all_results() -> void:
	for c in cards():
		c.find_child("DismissButton", true, false).emit_signal("pressed")
	await process_frame
