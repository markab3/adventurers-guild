# Integration check: Guild, Hires and Holdings screens (cases LS-01..LS-08).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/lists_screens.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Names, stats, wages, fees, items and slot counts are MOCK placeholders from game/scripts/mock/MockData.cs.
# The only owner statements checked: a list of all characters; hires are 3 base candidates plus more from controlled
# areas; holdings list with drill down into storehouses. Headless uses the dummy renderer: nodes, text and state
# are real, nothing is drawn.
extends SceneTree

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func tap(vpc: SubViewport, global_pos: Vector2) -> void:
	var e := InputEventMouseButton.new()
	e.button_index = MOUSE_BUTTON_LEFT
	e.pressed = true
	e.position = global_pos
	e.global_position = global_pos
	vpc.push_input(e)
	await process_frame
	var r := InputEventMouseButton.new()
	r.button_index = MOUSE_BUTTON_LEFT
	r.pressed = false
	r.position = global_pos
	r.global_position = global_pos
	vpc.push_input(r)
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

func _initialize() -> void:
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

	# LS-01: Guild is a plain scrolling list of all characters.
	await tap_node(vpc, scene.get_node("%GuildTab"))
	check("LS-01", guild.visible and not hires.visible and not holdings.visible, "Guild tab shows only the Guild screen")
	check("LS-01", guild.find_child("Scroll", true, false) is ScrollContainer, "list scrolls")
	var grows := rows(guild, "Row_")
	check("LS-01", grows.size() == 6, "%d character rows (MOCK roster of 6)" % grows.size())
	# Owner 2026-12-28: a level-up button (green arrow) on rows with pending level-ups. The DEBUG buttons are temporary (debug builds).
	var guild_buttons: Array = guild.find_children("*", "Button", true, false).filter(func(b): return not (b.name in ["LevelUpButton", "DebugAttemptButton", "DebugSuccessButton"]))
	check("LS-01", guild_buttons.is_empty(), "no buttons except the level-up arrow and DEBUG ones: a list only, no detail screen")

	# LS-02: a row has portrait, name, role and status, wage, six stats in order, skill chips.
	var mira: Control = guild.find_child("Row_mira", true, false)
	check("LS-02", mira.find_child("Portrait", true, false) != null, "portrait")
	check("LS-02", mira.find_child("NameLabel", true, false).text.strip_edges() != "", "name '%s' (random MOCK name, not fixed)" % mira.find_child("NameLabel", true, false).text)
	# LS-09: every roster portrait is a valid, loadable id; all six differ (random, no repeats while unused remain).
	var roster_ids := []
	for r in grows:
		var pid: int = r.find_child("Portrait", true, false).PortraitId
		roster_ids.append(pid)
		check("LS-09 " + r.name, pid >= 1 and pid <= 54 and load("res://assets/portraits/portrait_%02d.png" % pid) is Texture2D, "portrait id %d loads" % pid)
	var uniq := {}
	for p in roster_ids: uniq[p] = true
	check("LS-09", uniq.size() == roster_ids.size(), "%d roster portraits all different" % roster_ids.size())
	check("LS-02", mira.find_child("WageLabel", true, false).text == "60g/mo", "wage '%s' (MOCK)" % mira.find_child("WageLabel", true, false).text)
	var rs: String = mira.find_child("RoleStatusLabel", true, false).text
	check("LS-02", rs.begins_with("Pickpocket") and rs.ends_with("Idle"), "role and status '%s'" % rs)
	var order := []
	for s in mira.find_child("Stats", true, false).get_children():
		order.append(String(s.name))
	check("LS-02", order == ["Stat_STR", "Stat_DEX", "Stat_CON", "Stat_INT", "Stat_WIS", "Stat_CHA"], "six stats in order %s" % [order])
	var chips := mira.find_child("Skills", true, false).get_children().map(func(c): return c.name)
	check("LS-02", chips.has("Chip_Thievery") and chips.has("Chip_Stealth"), "skill chips %s" % [chips])
	var sela_status: String = guild.find_child("Row_sela", true, false).find_child("RoleStatusLabel", true, false).text
	check("LS-02", sela_status.ends_with("Busy: Burglary in Noble Quarter"), "busy status shown '%s'" % sela_status)
	var jory_status: String = guild.find_child("Row_jory", true, false).find_child("RoleStatusLabel", true, false).text
	check("LS-02", jory_status.ends_with("Wounded, 24 days left"), "wounded status shown '%s'" % jory_status)

	# LS-03: Hires shows 3 city candidates plus 1 from the controlled slums (MOCK), each with fee, wage and Hire.
	await tap_node(vpc, scene.get_node("%HiresTab"))
	var hrows := rows(hires, "Hire_")
	check("LS-03", hires.visible and hrows.size() == 4, "%d candidate rows" % hrows.size())
	var city := 0
	var slums := 0
	for r in hrows:
		var tag: String = r.find_child("Tag", true, false).get_child(0).text
		if tag == "CITY": city += 1
		if tag == "SLUMS": slums += 1
		check("LS-03 " + r.name, r.find_child("HireButton", true, false) != null and "Fee" in r.find_child("CostLabel", true, false).text and "/month" in r.find_child("CostLabel", true, false).text, "Hire button, fee and wage: '%s'" % r.find_child("CostLabel", true, false).text)
		check("LS-03 " + r.name, r.find_child("Stats", true, false).get_child_count() == 6 and r.find_child("Skills", true, false).get_child_count() >= 1, "six stats and skill chips")
	check("LS-03", city == 3 and slums == 1, "3 city + 1 slums candidates (city %d, slums %d)" % [city, slums])

	# LS-10: hire cards show a valid portrait, different from every roster portrait and from each other.
	var hire_ids := []
	for r in hrows:
		var hid: int = r.find_child("Portrait", true, false).PortraitId
		hire_ids.append(hid)
		check("LS-10 " + r.name, hid >= 1 and hid <= 54 and not roster_ids.has(hid), "hire portrait id %d valid and not in the roster" % hid)
	var huniq := {}
	for p in hire_ids: huniq[p] = true
	check("LS-10", huniq.size() == hire_ids.size(), "%d hire portraits all different" % hire_ids.size())

	# LS-04: Hire moves the candidate into the Guild list.
	var first: Control = hrows[0]
	var hired_portrait: int = first.find_child("Portrait", true, false).PortraitId
	var hired_name: String = first.find_child("NameLabel", true, false).text
	await tap_node(vpc, first.find_child("HireButton", true, false))
	check("LS-04", rows(hires, "Hire_").size() == 3, "%d candidates left after hiring %s" % [rows(hires, "Hire_").size(), hired_name])
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var names := rows(guild, "Row_").map(func(r): return r.find_child("NameLabel", true, false).text)
	check("LS-04", names.size() == 7 and names.has(hired_name), "Guild lists %d characters including %s" % [names.size(), hired_name])
	var hired_row: Control = rows(guild, "Row_").filter(func(r): return r.find_child("NameLabel", true, false).text == hired_name)[0]
	check("LS-10", hired_row.find_child("Portrait", true, false).PortraitId == hired_portrait, "hiring keeps the portrait (id %d)" % hired_portrait)

	# LS-05: Holdings lists the buildings: HQ not drillable, storehouses drillable.
	await tap_node(vpc, scene.get_node("%HoldingsTab"))
	var brows := rows(holdings, "Building_")
	check("LS-05", holdings.visible and brows.size() == 3, "%d buildings" % brows.size())
	check("LS-05", not holdings.find_child("Building_hq", true, false).get_meta("drill_down"), "headquarters has no drill down")
	check("LS-05", holdings.find_child("Building_store_slums", true, false).get_meta("drill_down"), "storehouse drills down")

	# LS-06: tapping a storehouse shows its inventory with a Back button.
	await tap_node(vpc, holdings.find_child("Building_store_slums", true, false))
	var inv := holdings.find_child("Inventory", true, false)
	check("LS-06", inv != null and inv.get_child_count() == 6, "inventory with %d items (MOCK)" % (inv.get_child_count() if inv else -1))
	check("LS-06", holdings.find_child("BackButton", true, false) != null, "Back button present")
	check("LS-06", holdings.find_child("Title", true, false).text.begins_with("Storehouse"), "title '%s'" % holdings.find_child("Title", true, false).text)

	# LS-07: Back returns to the buildings list.
	await tap_node(vpc, holdings.find_child("BackButton", true, false))
	check("LS-07", rows(holdings, "Building_").size() == 3 and holdings.find_child("Inventory", true, false) == null, "Back shows the buildings list again")

	# LS-08: tabs still switch back to the map.
	await tap_node(vpc, scene.get_node("%MapTab"))
	check("LS-08", scene.get_node("%MapScreen").visible and not holdings.visible, "Map tab shows the map again")

	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
