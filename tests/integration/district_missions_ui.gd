# Integration check: the district missions and Bribe Officials through the UI (cases DM-01..DM-09; card "Unique district missions and Bribe Officials", 2027-01-02).
# Run from the repo root (after `godot --headless --path game --import` and `dotnet build game`):
#   godot --headless --path game --script "$PWD/tests/integration/district_missions_ui.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner 2027-01-02: "Lowering infamy is done by bribing officials in administrative districts. Need control to do that." and
# "Washer reward lowering infamy is good too". Chosen readings, MOCK numbers (docs/features/missions.md, district-rewards.md, infamy.md):
# Bribe Officials (Citadel, Old Guard) and Launder the Evidence (Washer District) are offered only to a guild that holds the district, cost 40 and 20 gold at start
# and lower infamy by 1 (floor 0); Jailbreak is locked "Nobody to free"; Steal Archive Records asks for a district to give +2 intel in.
# The roll is forced with the DEBUG controls (debug builds only), control and infamy with the DEBUG setters. Headless uses the dummy renderer: nodes, text and state are real.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
var failures := 0
var vpc: SubViewport
var scene: Control
var districts := {}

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


# Runs the days a mission takes. A month-end or loss card stops the clock (auto pause) until it is dismissed, so those are dismissed (never the result card) and the time goes on until the result card shows.
func finish_mission(days: int) -> void:
	run_days(days)
	await process_frame
	await process_frame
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

func pip_count() -> int:
	return scene.get_node("%Pips").get_children().filter(func(p): return p.get_meta("on", false)).size()

func new_scene() -> void:
	if scene != null:
		vpc.remove_child(scene)
		scene.queue_free()
		await process_frame
	scene = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame

# The legacy MOCK start has Sela on a 20 day Burglary: let it finish (forced to succeed) and clear the cards.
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

# Taps the district on the map and returns the mission rows of the action pane by mission name: {name: [locked, reason text]}.
func pane_rows(district_id: String) -> Dictionary:
	var map: Control = scene.get_node("%MapArea")
	var origin := map.get_global_rect().position
	var d: Dictionary = districts[district_id]
	await tap(origin + map.MapToLocal(Vector2(d["label"][0], d["label"][1])))
	await process_frame
	var rows := {}
	var pane: Control = scene.get_node("%ActionContent")
	for r in pane.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("mission_row")):
		rows[r.get_meta("mission")] = [r.get_meta("locked"), label(r, "MissionReason")]
	return rows

func open_dialog(mission: String, district: String) -> void:
	mapscreen().OpenMissionDialog(mission, district)
	await process_frame
	await process_frame

func close_dialog() -> void:
	if dlg() != null:
		await tap_node(dlg().find_child("CancelButton", true, false))

func _initialize() -> void:
	for d in JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]:
		districts[d["id"]] = d
	vpc = SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	await new_scene()
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	await settle_start()
	await set_gold(5000)
	var screen: Node = mapscreen()
	for id in ["citadel", "old_guard", "washer_district", "pearl", "oerwall", "travellers_hearth"]:
		screen.DebugSetIntelLevel(id, 1)   # intel 1: the missions are listed
	screen.DebugSetInfamy(3)
	await process_frame

	# DM-01: without control the two infamy missions are listed locked "Need control of this district", with their cost; a district mission without a hold rule is open.
	var rows: Dictionary = await pane_rows("citadel")
	check("DM-01", rows.has("Bribe Officials") and rows["Bribe Officials"][0] and rows["Bribe Officials"][1] == "Need control of this district \u00b7 40 gold", "Citadel, no control: Bribe Officials %s" % str(rows.get("Bribe Officials")))
	check("DM-01", rows.has("Steal Archive Records") and not rows["Steal Archive Records"][0], "Citadel lists Steal Archive Records, open: %s" % str(rows.get("Steal Archive Records")))
	check("DM-01", not rows.has("Jailbreak") and not rows.has("Loosen Tongues"), "Citadel does not list Jailbreak or Loosen Tongues (each only in its own district)")
	rows = await pane_rows("washer_district")
	check("DM-01", rows.has("Launder the Evidence") and rows["Launder the Evidence"][0] and rows["Launder the Evidence"][1] == "Need control of this district \u00b7 20 gold", "Washer District, no control: Launder the Evidence %s" % str(rows.get("Launder the Evidence")))
	rows = await pane_rows("old_guard")
	check("DM-01", rows.has("Bribe Officials") and rows["Bribe Officials"][0] and rows.has("Jailbreak"), "Old Guard lists Bribe Officials (locked) and Jailbreak")
	# DM-02: Jailbreak is locked "Nobody to free" while nobody is imprisoned.
	check("DM-02", rows["Jailbreak"][0] and rows["Jailbreak"][1] == "Nobody to free", "Old Guard: Jailbreak %s" % str(rows["Jailbreak"]))
	rows = await pane_rows("pearl")
	check("DM-02", rows.has("Rob a Merchant Prince") and not rows["Rob a Merchant Prince"][0], "Pearl lists Rob a Merchant Prince, open: %s" % str(rows.get("Rob a Merchant Prince")))

	# DM-03: holding Citadel (control 50, the highest) opens Bribe Officials; the dialog shows the cost and the effect line.
	screen.DebugSetControl("citadel", 60)
	await process_frame
	rows = await pane_rows("citadel")
	check("DM-03", rows.has("Bribe Officials") and not rows["Bribe Officials"][0] and rows["Bribe Officials"][1] == "40 gold", "Citadel held: Bribe Officials %s" % str(rows.get("Bribe Officials")))
	await open_dialog("Bribe Officials", "citadel")
	check("DM-03", dlg() != null and label(dlg(), "EffectLabel") == "On success: infamy -1", "dialog effect line: '%s'" % (label(dlg(), "EffectLabel") if dlg() != null else "<no dialog>"))
	check("DM-03", dlg() != null and label(dlg(), "DistrictLabel").contains("costs 40 gold"), "dialog cost: '%s'" % (label(dlg(), "DistrictLabel") if dlg() != null else "<no dialog>"))
	await close_dialog()

	# DM-04: run it to success: the result card says Infamy -1 and the pips follow (3 to 2).
	check("DM-04", pip_count() == 3, "infamy 3 before: %d pips" % pip_count())
	screen.DebugForceChance(100)
	await open_dialog("Bribe Officials", "citadel")
	dlg().find_child("Row_pim", true, false).button_pressed = true   # the same as tapping the row (the toggled signal runs the dialog)
	await process_frame
	var start: Button = dlg().find_child("StartButton", true, false)
	check("DM-04", not start.disabled, "Start is enabled with Pim (Persuasion 3): button says '%s'" % label(dlg(), "StartLabel"))
	await tap_node(start)
	await finish_mission(20)
	await process_frame
	await process_frame
	var cs := cards()
	check("DM-04", cs.size() == 1 and label(cs[0], "ResultTitle") == "Bribe Officials: success", "one result card: '%s'" % (label(cs[0], "ResultTitle") if cs.size() > 0 else "none"))
	check("DM-04", cs.size() == 1 and label(cs[0], "InfamyLabel") == "Infamy -1", "the card says '%s'" % (label(cs[0], "InfamyLabel") if cs.size() > 0 else "none"))
	check("DM-04", pip_count() == 2, "the status bar pips updated: %d lit" % pip_count())
	await dismiss_all()

	# DM-05: infamy 0 floors: the mission still succeeds, the card says so, the pips stay at 0.
	screen.DebugSetInfamy(0)
	screen.DebugForceChance(100)
	await open_dialog("Bribe Officials", "citadel")
	dlg().find_child("Row_pim", true, false).button_pressed = true   # the same as tapping the row (the toggled signal runs the dialog)
	await process_frame
	await tap_node(dlg().find_child("StartButton", true, false))
	await finish_mission(20)
	await process_frame
	await process_frame
	cs = cards()
	check("DM-05", cs.size() == 1 and label(cs[0], "InfamyLabel") == "Infamy is already 0" and pip_count() == 0, "at infamy 0: '%s', %d pips" % [label(cs[0], "InfamyLabel") if cs.size() > 0 else "none", pip_count()])
	await dismiss_all()

	# DM-06: losing the hold locks it again at once.
	screen.DebugSetControl("citadel", 0)
	await process_frame
	rows = await pane_rows("citadel")
	check("DM-06", rows["Bribe Officials"][0] and rows["Bribe Officials"][1].begins_with("Need control of this district"), "control 0: Bribe Officials is locked again: %s" % str(rows["Bribe Officials"]))

	# DM-07: Steal Archive Records asks for a district: the picker is there, Start says "Choose a district" until one is picked.
	await open_dialog("Steal Archive Records", "citadel")
	var d: Control = dlg()
	check("DM-07", d != null and d.find_child("DistrictOptions", true, false) != null, "the district picker is in the dialog")
	check("DM-07", label(d, "EffectLabel") == "On success: intel +2 in a district you choose", "effect line: '%s'" % label(d, "EffectLabel"))
	check("DM-07", d.SelectedDistrictId() == "", "nothing chosen at first")
	check("DM-07", d.SelectDistrict("market") and d.SelectedDistrictId() == "market", "Market chosen in the list")
	var opt: OptionButton = d.find_child("DistrictOptions", true, false)
	check("DM-07", opt.get_item_text(opt.selected).begins_with("Market (intel"), "the list line reads '%s'" % opt.get_item_text(opt.selected))
	await close_dialog()

	# DM-08: other dialogs show their effect line, or none.
	await open_dialog("Loosen Tongues", "travellers_hearth")
	check("DM-08", dlg() != null and label(dlg(), "EffectLabel") == "On success: intel +1 here", "Loosen Tongues: '%s'" % (label(dlg(), "EffectLabel") if dlg() != null else "<no dialog>"))
	await close_dialog()
	await open_dialog("Explore the Tunnels", "oerwall")
	check("DM-08", dlg() != null and label(dlg(), "EffectLabel") == "On success: intel +1 in 2 neighbouring districts", "Explore the Tunnels: '%s'" % (label(dlg(), "EffectLabel") if dlg() != null else "<no dialog>"))
	await close_dialog()
	await open_dialog("Pickpocket", "market")
	check("DM-08", dlg() != null and dlg().find_child("EffectLabel", true, false) == null, "Pickpocket (an older mission) has no effect line")
	await close_dialog()

	# DM-09: the chance line works on a district mission (base 50 for a stealthy mission at intel 1 is 54 with the intel term).
	await open_dialog("Loosen Tongues", "travellers_hearth")
	var chance: String = label(dlg(), "ChanceLabel")
	check("DM-09", chance.begins_with("Success chance ") and chance.contains("base 50"), "chance line: '%s'" % chance)
	await close_dialog()

	print("RESULT: %s" % ("PASS" if failures == 0 else "FAIL (%d)" % failures))
	quit(0 if failures == 0 else 1)
