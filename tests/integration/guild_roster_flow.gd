# Integration check: player flow across the Guild, Hires and Holdings screens (cases GR-01..GR-10).
# Complements lists_screens.gd (per-screen layout checks) with end-to-end flows: hire everyone, data carried into the
# roster, roster totals, a hired character in the mission dialog, hire edge cases, storehouse drill down.
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/guild_roster_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Candidates, names, stats, wages, fees, items and slot counts are MOCK placeholders (game/scripts/mock/MockData.cs).
# Only owner statements are asserted: a list of all characters; hires are 3 base candidates plus more from controlled
# areas; holdings list with drill down into storehouses; Pickpocket needs Thievery 1+ (REQ-001).
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/mock_city_districts.json"
var failures := 0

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
	await process_frame

func rows(screen: Node, prefix: String) -> Array:
	return screen.find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with(prefix) and not c.is_queued_for_deletion())

# Reads a row's displayed data: name, role, stats array, skills dict.
func read_row(r: Node) -> Dictionary:
	var stats := []
	for s in r.find_child("Stats", true, false).get_children():
		stats.append(s.find_child("Value", true, false).text)
	var skills := {}
	for c in r.find_child("Skills", true, false).get_children():
		var lab: Label = c.get_child(0)
		var sk := String(c.name).trim_prefix("Chip_")
		skills[sk] = int(lab.text.trim_prefix(sk + " "))
	return {"name": r.find_child("NameLabel", true, false).text, "stats": stats, "skills": skills}

func _initialize() -> void:
	var districts := {}
	for d in JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]:
		districts[d["id"]] = d
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var guild: Control = scene.get_node("%GuildScreen")
	var hires: Control = scene.get_node("%HiresScreen")
	var holdings: Control = scene.get_node("%HoldingsScreen")

	# GR-01: before any hire, the Guild header counts 6 agents.
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var aside0: String = guild.find_child("Aside", true, false).text
	check("GR-01", rows(guild, "Row_").size() == 6 and aside0.begins_with("6 agents"), "start roster: header '%s'" % aside0)
	var wage0 := int(aside0.split(", ")[1].split(" ")[0])

	# Capture every candidate as shown on the Hires screen.
	await tap_node(vpc, scene.get_node("%HiresTab"))
	var cands := []
	for r in rows(hires, "Hire_"):
		var d := read_row(r)
		d["wage"] = int(r.find_child("CostLabel", true, false).text.split("\u00b7")[1].strip_edges().split("g")[0])
		d["fee"] = int(r.find_child("CostLabel", true, false).text.trim_prefix("Fee ").split("g")[0])
		cands.append(d)
	check("GR-02", cands.size() == 4, "%d candidates on offer (3 base + 1 MOCK extra)" % cands.size())
	var names := cands.map(func(c): return c["name"])
	check("GR-02", names.size() == 4 and (names as Array).duplicate().filter(func(n): return names.count(n) > 1).is_empty(), "candidate names are distinct %s" % [names])

	# GR-03: leaving the Hires screen and coming back does not regenerate the list (same month, same candidates).
	await tap_node(vpc, scene.get_node("%GuildTab"))
	await tap_node(vpc, scene.get_node("%HiresTab"))
	var again := rows(hires, "Hire_").map(func(r): return r.find_child("NameLabel", true, false).text)
	check("GR-03", again == names, "candidates unchanged after tab switch %s" % [again])

	# GR-04: hire a candidate twice in the same frame (double tap). Only one character may be added.
	var btn: Button = rows(hires, "Hire_")[0].find_child("HireButton", true, false)
	btn.pressed.emit()
	btn.pressed.emit()
	await process_frame
	await process_frame
	check("GR-04", rows(hires, "Hire_").size() == 3, "%d candidates left after a double press" % rows(hires, "Hire_").size())
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var after_double := rows(guild, "Row_").map(func(r): return r.find_child("NameLabel", true, false).text)
	check("GR-04", after_double.size() == 7 and after_double.count(names[0]) == 1, "roster has %d agents, %s listed %d time(s)" % [after_double.size(), names[0], after_double.count(names[0])])

	# GR-05: hire the rest; the Hires screen then says no candidates are left.
	await tap_node(vpc, scene.get_node("%HiresTab"))
	while rows(hires, "Hire_").size() > 0:
		await tap_node(vpc, rows(hires, "Hire_")[0].find_child("HireButton", true, false))
	var foot: Label = hires.find_child("Footnote", true, false)
	check("GR-05", rows(hires, "Hire_").is_empty() and foot != null and foot.text == "No candidates left this month.", "empty state: '%s'" % (foot.text if foot else "<none>"))

	# GR-21: each hire took its fee from the guild gold exactly once (REQ-016) and the wages total follows the roster (REQ-015).
	var fee_sum := 0
	var hire_wage_sum := 0
	for c in cands:
		fee_sum += c["fee"]
		hire_wage_sum += c["wage"]
	var gold_label: String = scene.get_node("%GoldLabel").text
	var wages_label: String = scene.get_node("%WagesLabel").text
	check("GR-21", gold_label.replace(",", "") == "GOLD %d" % (1240 - fee_sum), "gold label '%s' after fees %d (expected %d)" % [gold_label, fee_sum, 1240 - fee_sum])
	check("GR-21", wages_label == "(-%d)" % (wage0 + hire_wage_sum), "wages label '%s' (expected %d)" % [wages_label, wage0 + hire_wage_sum])

	# GR-06: every hired character is in the Guild list with the data shown on the Hires screen.
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var grows := rows(guild, "Row_")
	check("GR-06", grows.size() == 10, "%d characters in the Guild list (6 + 4 hires)" % grows.size())
	var by_name := {}
	for r in grows:
		var d := read_row(r)
		d["wage"] = int(r.find_child("WageLabel", true, false).text.trim_suffix("g/mo"))
		d["node"] = r
		by_name[d["name"]] = d
	for c in cands:
		var g: Dictionary = by_name.get(c["name"], {})
		check("GR-06 " + c["name"], not g.is_empty() and g["stats"] == c["stats"] and g["skills"] == c["skills"] and g["wage"] == c["wage"], "stats, skills and wage carried over (wage %s)" % [g.get("wage", "?")])

	# GR-07: the Guild header total follows the roster (agents and gold per month).
	var aside1: String = guild.find_child("Aside", true, false).text
	var wage_sum := wage0
	for c in cands:
		wage_sum += c["wage"]
	check("GR-07", aside1 == "10 agents, %d gold per month" % wage_sum, "header '%s' (expected total %d)" % [aside1, wage_sum])

	# GR-08: a hired character is offered in the mission dialog, selectable, and its Thievery level shows only when it counts for Pickpocket.
	var market: Dictionary = districts["market_square"]
	await tap_node(vpc, scene.get_node("%MapTab"))
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()   # whole city in view so every label point is on screen
	await tap(vpc, map.get_global_rect().position + map.MapToLocal(Vector2(market["label"][0], market["label"][1])))
	var pp: Button
	for b in scene.get_node("%ActionContent").find_children("*", "Button", true, false):
		if b.is_in_group("mission_row") and b.get_meta("mission") == "Pickpocket":
			pp = b
	await tap_node(vpc, pp)
	var dlg := scene.find_child("MissionDialog", true, false)
	check("GR-08", dlg != null, "Pickpocket dialog opened")
	var crow: Array = dlg.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("character_row"))
	check("GR-08", crow.size() == 10, "dialog lists %d characters (roster of 10)" % crow.size())
	var elig_ok := true
	var sample_with := ""
	var sample_without := ""
	for c in cands:
		var row: Button = null
		for b in crow:
			if b.find_child("NameLabel", true, false).text == c["name"]:
				row = b
		var has: int = c["skills"].get("Thievery", 0)
		var eligible: bool = row != null and not row.disabled
		var reason := ""
		if row != null and row.find_child("ReasonLabel", true, false) != null:
			reason = row.find_child("ReasonLabel", true, false).text
		var detail: String = row.find_child("DetailLabel", true, false).text if row != null else ""
		var good: bool = row != null and eligible and reason == "" and (("Thievery" in detail) == (has >= 1))
		check("GR-08 " + c["name"], good, "Thievery %d -> %s, detail '%s'" % [has, "selectable" if eligible else "greyed", detail])
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))

	# GR-09: send a hired, eligible character away; the Guild list then shows Busy for them.
	var sendable := ""
	for c in cands:
		if c["skills"].get("Thievery", 0) >= 1:
			sendable = c["name"]
			break
	if sendable == "":
		print("SKIP GR-09: no hired candidate has Thievery 1+ with the MOCK seed")
	else:
		await tap_node(vpc, pp)
		dlg = scene.find_child("MissionDialog", true, false)
		for b in dlg.find_children("*", "Button", true, false):
			if b.is_in_group("character_row") and b.find_child("NameLabel", true, false).text == sendable:
				await tap_node(vpc, b)
		await tap_node(vpc, dlg.find_child("StartButton", true, false))
		await tap_node(vpc, scene.get_node("%GuildTab"))
		var st := ""
		for r in rows(guild, "Row_"):
			if r.find_child("NameLabel", true, false).text == sendable:
				st = r.find_child("RoleStatusLabel", true, false).text
		check("GR-09", "Busy: Pickpocket in Market Square" in st, "%s shows '%s'" % [sendable, st])
		check("GR-09", rows(guild, "Row_").size() == 10, "roster still %d agents after sending" % rows(guild, "Row_").size())

	# GR-10: holdings. HQ tap changes nothing; the second storehouse drills down to its own inventory.
	await tap_node(vpc, scene.get_node("%HoldingsTab"))
	await tap_node(vpc, holdings.find_child("Building_hq", true, false))
	check("GR-10", rows(holdings, "Building_").size() == 3 and holdings.find_child("BackButton", true, false) == null, "tapping the headquarters opens nothing")
	await tap_node(vpc, holdings.find_child("Building_store_warehouse", true, false))
	var inv := holdings.find_child("Inventory", true, false)
	var items := []
	if inv != null:
		items = inv.get_children().map(func(c): return c.find_child("NameLabel", true, false).text + " " + c.find_child("CountLabel", true, false).text)
	check("GR-10", holdings.find_child("Title", true, false).text == "Storehouse: Warehouse Row" and items.size() == 2, "Warehouse Row inventory %s" % [items])
	check("GR-10", holdings.find_child("SlotsLabel", true, false).text == "3 of 40 slots used", "slots '%s' (MOCK)" % holdings.find_child("SlotsLabel", true, false).text)
	await tap_node(vpc, holdings.find_child("BackButton", true, false))
	await tap_node(vpc, holdings.find_child("Building_store_slums", true, false))
	check("GR-10", holdings.find_child("Inventory", true, false).get_child_count() == 6, "Slums storehouse still shows its own 6 items after visiting the other")

	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
