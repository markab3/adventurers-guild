# Integration check: the district perks of costs, wages, recruits and the level-up fee show in the UI (cases PB-01..PB-12).
# Run from the repo root (after `godot --headless --path game --import` and `dotnet build game`):
#   godot --headless --path game --script "$PWD/tests/integration/perk_costs_ui.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Card "Perk engine B" (docs/features/district-rewards.md): a perk belongs to the district HELD. Held with the DEBUG control setter (debug builds):
#   PB-01..PB-03 the Academy: the level-up screen shows 10 gold per level with the perk line (20 without), the draft costs 10 and Save charges 10
#   PB-04..PB-05 South Shore: every Guild row and the status bar wages are 90 percent rounded down per character
#   PB-06..PB-07 the Warehouse: the Establish Storehouse row and dialog show 25 gold (50 without) and the perk line
#   PB-08..PB-12 the month-end hire list: perk candidates are marked with the district name, The Stretch's is level 2 at 25 gold a month, Basin's has a
#         Combat skill, Northreach's and Main Gate's add one candidate each, the price labels show the South Shore discount
# Numbers are MOCK. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames() -> void:
	for i in 3:
		await process_frame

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
	await process_frame

func num(s: String) -> int:
	return int(s.replace(",", ""))

func gold(scene: Node) -> int:
	return num(scene.get_node("%GoldLabel").text.trim_prefix("GOLD "))

func wages(scene: Node) -> int:
	return num(scene.get_node("%WagesLabel").text.trim_prefix("(-").trim_suffix(")"))

func guild_rows(scene: Node) -> Array:
	return scene.get_node("%GuildScreen").find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Row_") and not c.is_queued_for_deletion())

func level_of(r: Node) -> int:
	return int(r.find_child("ProgressLabel", true, false).text.split(" ")[1])

func hire_rows(scene: Node) -> Array:
	return scene.get_node("%HiresScreen").find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Hire_") and not c.is_queued_for_deletion())

func tag_of(row: Node) -> String:
	for t in row.find_children("Tag", "PanelContainer", true, false):
		for l in t.get_children():
			if l is Label:
				return l.text
	return ""

func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(1)
	for i in days:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)

func dismiss_cards(scene: Node) -> void:
	for round in 4:
		var cards := scene.get_tree().get_nodes_in_group("result_toast") + scene.get_tree().get_nodes_in_group("month_end_toast")
		cards = cards.filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())
		if cards.is_empty():
			break
		for c in cards:
			c.find_child("DismissButton", true, false).emit_signal("pressed")
		await frames()

func open_level_up(vpc: SubViewport, scene: Control) -> Node:
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var guild: Control = scene.get_node("%GuildScreen")
	for r in guild_rows(scene):
		var b: Node = r.find_child("LevelUpButton", true, false)
		if b != null:
			await tap_node(vpc, b)
			return guild.find_child("LevelUpScreen", true, false)
	return null

func mission_row(pane: Control, mission: String) -> Button:
	for r in pane.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("mission_row")):
		if r.get_meta("mission") == mission:
			return r
	return null

func select_district(vpc: SubViewport, scene: Control, map: Control, districts: Array, id: String) -> void:
	for d in districts:
		if d["id"] == id:
			await tap(vpc, map.get_global_rect().position + map.MapToLocal(Vector2(d["label"][0], d["label"][1])))
	await frames()

func _initialize() -> void:
	var districts: Array = JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await frames()
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	var screen: Node = scene.get_node("%MapScreen")

	# PB-01: without the Academy the fee is 20 gold a level and there is no perk line.
	var lu: Node = await open_level_up(vpc, scene)
	check("PB-01", lu != null, "a level-up screen opened (the MOCK roster has characters with a pending level-up)")
	if lu == null:
		print("RESULT: FAIL")
		quit(1)
		return
	var cost: String = lu.find_child("CostLabel", true, false).text
	check("PB-01", cost == "Cost: 20 gold per level", "no Academy: '%s'" % cost)
	await tap_node(vpc, lu.find_child("CancelButton", true, false))

	# PB-02: holding the Academy: 10 gold a level, the perk line and the normal price.
	screen.DebugSetControl("academy", 60)
	await frames()
	lu = await open_level_up(vpc, scene)
	cost = lu.find_child("CostLabel", true, false).text
	check("PB-02", cost == "Cost: 10 gold per level \u00b7 Perk: Academy x0.5 (normally 20)", "Academy held: '%s'" % cost)

	# PB-03: a staged level costs 10 in the draft and Save charges 10.
	var staged := false
	for b in lu.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("skill_row")):
		if not b.disabled:
			await tap_node(vpc, b)
			staged = true
			break
	check("PB-03", staged, "a skill level was staged")
	check("PB-03", lu.find_child("DraftCostLabel", true, false).text == "Draft cost: 10 gold", "draft: '%s'" % lu.find_child("DraftCostLabel", true, false).text)
	var g0 := gold(scene)
	await tap_node(vpc, lu.find_child("SaveButton", true, false))
	await frames()
	check("PB-03", g0 - gold(scene) == 10, "Save charged %d gold (10)" % (g0 - gold(scene)))
	screen.DebugSetControl("academy", 0)

	# PB-04: South Shore: each wage is 90 percent rounded down, per character; the status bar shows the same total.
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var base_total := 0
	for r in guild_rows(scene):
		base_total += 20 + 5 * (level_of(r) - 1)
	check("PB-04", wages(scene) == base_total, "without South Shore the status bar wages %d are the level wages %d" % [wages(scene), base_total])
	screen.DebugSetControl("south_shore", 60)
	await frames()
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var want := 0
	var rows_ok := true
	for r in guild_rows(scene):
		var base := 20 + 5 * (level_of(r) - 1)
		var shown: String = r.find_child("WageLabel", true, false).text
		want += base * 9 / 10
		if shown != "%dg/mo" % (base * 9 / 10):
			rows_ok = false
	check("PB-04", rows_ok, "every Guild row shows its wage x 0.9 rounded down")
	check("PB-05", wages(scene) == want and want < base_total, "status bar wages %d = sum of the discounted wages %d (were %d)" % [wages(scene), want, base_total])

	# PB-06: the Warehouse halves Establish Storehouse in the list and the dialog.
	scene.get_node("%MapTab").button_pressed = true
	await frames()
	screen.DebugSetIntel("warehouse")
	await select_district(vpc, scene, map, districts, "warehouse")
	var pane: Control = scene.get_node("%ActionContent")
	var row := mission_row(pane, "Establish Storehouse")
	check("PB-06", row != null, "the Establish Storehouse row is listed in the Warehouse")
	if row == null:
		print("RESULT: FAIL")
		quit(1)
		return
	var reason: String = row.find_child("MissionReason", true, false).text
	check("PB-06", reason.ends_with("50 gold"), "Warehouse not held: '%s'" % reason)
	screen.DebugSetControl("warehouse", 60)
	await frames()
	row = mission_row(scene.get_node("%ActionContent"), "Establish Storehouse")
	reason = row.find_child("MissionReason", true, false).text
	check("PB-06", reason.ends_with("25 gold"), "Warehouse held: '%s'" % reason)

	# PB-07: the dialog says 25, shows the perk line, and the gold check uses 25.
	await tap_node(vpc, row)
	var dlg: Control = scene.find_child("MissionDialog", true, false)
	check("PB-07", dlg != null, "the dialog opened")
	if dlg != null:
		var head: String = dlg.find_child("DistrictLabel", true, false).text
		check("PB-07", head.ends_with("costs 25 gold"), "header: '%s'" % head)
		var perk: Node = dlg.find_child("CostPerkLabel", true, false)
		check("PB-07", perk != null and perk.text == "Perk: Warehouse x0.5 (normally 50)", "perk line: '%s'" % (perk.text if perk != null else "<none>"))
		await tap_node(vpc, dlg.find_child("CancelButton", true, false))
	screen.DebugSetControl("warehouse", 0)

	# PB-08..PB-12: a month end with the recruit districts held: the next hire list has the perk candidates.
	for id in ["the_stretch", "northreach", "basin", "main_gate"]:
		screen.DebugSetControl(id, 60)
	var date0: String = scene.DateText
	# The clock moves one day per tick only when the speed allows it (the first tick of each speed change may not): tick until 1 February.
	for i in 120:
		if scene.DateText.begins_with("1 February"):
			break
		scene.SetSpeed(1)   # an auto pause (a notice, a finished mission) stops the clock: dismiss what is showing and go on
		scene.AdvanceClock(1.0)
		if i % 5 == 4:
			await dismiss_cards(scene)
	scene.SetSpeed(0)
	await frames()
	print("INFO: date %s -> %s" % [date0, scene.DateText])
	await dismiss_cards(scene)
	await tap_node(vpc, scene.get_node("%HiresTab"))
	var rows := hire_rows(scene)
	var tags := rows.map(func(r): return tag_of(r))
	check("PB-08", tags.count("PERK: THE STRETCH") == 1 and tags.count("PERK: NORTHREACH") == 1 and tags.count("PERK: BASIN") == 1 and tags.count("PERK: MAIN GATE") == 1,
		"perk candidates are marked with the district name: %s" % [tags])
	check("PB-08", tags.count("CITY") == 3, "three base candidates: %s" % [tags])
	var by_tag := {}
	for r in rows:
		by_tag[tag_of(r)] = r
	if not by_tag.has("PERK: THE STRETCH"):
		print("RESULT: FAIL")
		quit(1)
		return
	var stretch: Node = by_tag["PERK: THE STRETCH"]
	var stretch_cost: String = stretch.find_child("CostLabel", true, false).text
	check("PB-09", "25g/month" not in stretch_cost and "22g/month" in stretch_cost and stretch_cost.ends_with("level 2"), "The Stretch level 2 with South Shore held (25 x 0.9 = 22): '%s'" % stretch_cost)
	var stretch_skills: int = stretch.find_child("Skills", true, false).get_child_count() if stretch.find_child("Skills", true, false) != null else -1
	var chips: Array = stretch.find_children("*", "Label", true, false).filter(func(l): return l.get_parent() != null and String(l.get_parent().name).begins_with("Chip"))
	check("PB-09", stretch_skills == 2 or chips.size() >= 2, "The Stretch candidate lists two skills (%d chips)" % maxi(stretch_skills, chips.size()))
	var city_cost: String = by_tag["CITY"].find_child("CostLabel", true, false).text if by_tag.has("CITY") else ""
	check("PB-10", "18g/month" in city_cost, "a level 1 candidate shows the discounted wage (20 x 0.9 = 18): '%s'" % city_cost)
	var basin_text := ""
	for l in by_tag["PERK: BASIN"].find_children("*", "Label", true, false):
		basin_text += l.text + "|"
	check("PB-11", "Combat" in basin_text, "Basin's candidate has a Combat skill: %s" % basin_text)
	screen.DebugSetControl("south_shore", 0)
	await frames()
	await tap_node(vpc, scene.get_node("%GuildTab"))
	await tap_node(vpc, scene.get_node("%HiresTab"))
	rows = hire_rows(scene)
	by_tag = {}
	for r in rows:
		by_tag[tag_of(r)] = r
	var plain_cost: String = by_tag["PERK: THE STRETCH"].find_child("CostLabel", true, false).text if by_tag.has("PERK: THE STRETCH") else ""
	check("PB-12", "25g/month" in plain_cost and plain_cost.ends_with("level 2"), "South Shore lost: The Stretch shows the full 25: '%s'" % plain_cost)

	print("RESULT: %s" % ("PASS" if failures == 0 else "FAIL"))
	quit(0 if failures == 0 else 1)
