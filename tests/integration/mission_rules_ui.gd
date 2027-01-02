# Integration check: the mission rules in the UI (cases MR-01..MR-30).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/mission_rules_ui.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Covers (docs/features/mission-resolution.md, main-ui.md, guild-assets.md): the live chance line and its breakdown, the optional
# skills checklist, the extra characters counter and its cap of 3, the Establish Storehouse mission in Docks (50 gold at Start,
# refused under 50, holding on success, listed on Holdings, the inventory view, the Already established row, the map mark), the
# Safehouse info card and bonus line, Scry only in the Academy and Temple, and the result card of every failure outcome (name,
# score, Infamy +1 except Clean Getaway, affected character), Killed removing the character, and the dissolved popover after the card.
# Mission numbers are MOCK (src/AdventurersGuild.Core/Data/mock_missions.json). Failures are forced with the DEBUG controls
# (MapScreen.DebugForceChance and DebugForceScore, debug builds only, marked for removal): chance 0 and a chosen failure score.
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
var failures := 0
var districts := {}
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

# The legacy MOCK start has Sela on a 20 day Burglary; it would take the forced roll meant for the test mission. Let it finish first
# (forced to succeed, so no infamy and nobody hurt), then clear the cards.
func settle_start() -> void:
	mapscreen().DebugForceChance(100)
	run_days(20)
	await process_frame
	await dismiss_all()

func card_titled(title: String) -> Control:
	for c in cards():
		if label(c, "ResultTitle") == title:
			return c
	return null

func new_scene() -> void:
	if scene != null:
		vpc.remove_child(scene)
		scene.queue_free()
		await process_frame
	scene = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	scene.SetAutoPause(false)   # this script runs days with result cards left up; auto pause has its own script (auto_pause.gd)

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
		var shown: Array = cards() + scene.get_tree().get_nodes_in_group("month_end_toast").filter(func(c): return scene.is_ancestor_of(c))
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

func select_district(id: String) -> Dictionary:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	await tap(map.get_global_rect().position + map.MapToLocal(Vector2(districts[id]["label"][0], districts[id]["label"][1])))
	var rows := {}
	for b in scene.get_node("%ActionContent").find_children("*", "Button", true, false):
		if b.is_in_group("mission_row"):
			rows[b.get_meta("mission")] = b
	return rows

func pip_count() -> int:
	return scene.get_node("%Pips").get_children().filter(func(p): return p.get_meta("on", false)).size()

func guild_names() -> Array:
	scene.get_node("%GuildTab").button_pressed = true
	await process_frame
	await process_frame
	var out := []
	for r in scene.get_node("%GuildScreen").find_children("Row_*", "PanelContainer", true, false):
		out.append(r.find_child("NameLabel", true, false).text)
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	return out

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

func _initialize() -> void:
	for d in JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]:
		districts[d["id"]] = d
	vpc = SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)

	# ---- The chance line, the optional checklist and the extras counter (Pickpocket in the Market: Thievery 1, optional Stealth, MOCK).
	await new_scene()
	mapscreen().OpenMissionDialog("Pickpocket", "market")
	await process_frame
	await process_frame
	var d := dlg()
	check("MR-01", label(d, "ChanceLabel") == "Success chance 50%: base 50", "empty team: '%s'" % label(d, "ChanceLabel"))
	check("MR-01", label(d, "ExtrasLabel") == "Extra characters 0 of 3", "extras counter '%s'" % label(d, "ExtrasLabel"))
	check("MR-01", d.find_child("OptionalHeading", true, false) != null and label(d, "OptionalHeading") == "Optional", "the optional checklist is labelled Optional")
	var opt0 := d.find_child("Opt_0", true, false)
	check("MR-02", opt0 != null and opt0.find_child("OptLabel", true, false).text == "Stealth" and opt0.find_child("CoveredByLabel", true, false).text == "not covered" and not opt0.find_child("Tick", true, false).Checked, "optional Stealth listed, not covered, unticked")
	await tap_node(d.find_child("Row_mira", true, false))
	var mira_name: String = label(d.find_child("Row_mira", true, false), "NameLabel")
	check("MR-02", opt0.find_child("Tick", true, false).Checked and opt0.find_child("CoveredByLabel", true, false).text == mira_name, "Mira (Stealth 2) covers it: ticked, by '%s'" % opt0.find_child("CoveredByLabel", true, false).text)
	check("MR-03", label(d, "ChanceLabel") == "Success chance 100%: base 50, Thievery level +40, optional Stealth +20 -> capped at 100", "Mira: '%s'" % label(d, "ChanceLabel"))
	check("MR-03", not d.find_child("StartButton", true, false).disabled, "optional skills are not needed, but Start is enabled with the requirement covered")
	await tap_node(d.find_child("Row_mira", true, false))
	await tap_node(d.find_child("Row_doran", true, false))
	check("MR-03", label(d, "ChanceLabel") == "Success chance 70%: base 50, optional Stealth +20", "Doran (Thievery 1 = the minimum, Stealth 2): '%s'" % label(d, "ChanceLabel"))
	await tap_node(d.find_child("Row_brakk", true, false))
	check("MR-04", label(d, "ChanceLabel") == "Success chance 80%: base 50, optional Stealth +20, extras +10" and label(d, "ExtrasLabel") == "Extra characters 1 of 3", "first extra +10: '%s', '%s'" % [label(d, "ChanceLabel"), label(d, "ExtrasLabel")])
	await tap_node(d.find_child("Row_pim", true, false))
	check("MR-04", label(d, "ChanceLabel") == "Success chance 85%: base 50, optional Stealth +20, extras +15" and label(d, "ExtrasLabel") == "Extra characters 2 of 3", "second extra +5: '%s', '%s'" % [label(d, "ChanceLabel"), label(d, "ExtrasLabel")])
	await tap_node(d.find_child("Row_brakk", true, false))
	check("MR-04", label(d, "ChanceLabel") == "Success chance 80%: base 50, optional Stealth +20, extras +10" and label(d, "ExtrasLabel") == "Extra characters 1 of 3", "unticking an extra updates the line live: '%s'" % label(d, "ChanceLabel"))
	await tap_node(d.find_child("CancelButton", true, false))

	# Gather Intel is 80 (owner).
	mapscreen().OpenMissionDialog("Gather Intel", "market")
	await process_frame
	check("MR-05", label(dlg(), "ChanceLabel") == "Success chance 80%: base 80", "Gather Intel base 80: '%s'" % label(dlg(), "ChanceLabel"))
	await tap_node(dlg().find_child("CancelButton", true, false))

	# ---- Extras cap at 3: with Sela and Jory back (25 days), six characters are free; Pickpocket takes 1 + 3.
	mapscreen().DebugForceChance(100)
	run_days(25)
	await process_frame
	await dismiss_all()
	mapscreen().OpenMissionDialog("Pickpocket", "market")
	await process_frame
	await process_frame
	d = dlg()
	for id in ["mira", "doran", "brakk", "pim"]:
		await tap_node(d.find_child("Row_" + id, true, false))
	check("MR-06", label(d, "ExtrasLabel") == "Extra characters 3 of 3" and label(d, "ChanceLabel").contains("extras +20"), "3 extras: '%s', '%s'" % [label(d, "ExtrasLabel"), label(d, "ChanceLabel")])
	var sela: Button = d.find_child("Row_sela", true, false)
	check("MR-06", not sela.disabled, "a fifth character is selectable in the list (Sela is back)")
	await tap_node(sela)
	var picked := d.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("character_row") and b.button_pressed).size()
	check("MR-06", picked == 4 and not sela.button_pressed and label(d, "ExtrasLabel") == "Extra characters 3 of 3", "the fifth tap is refused: %d picked, '%s'" % [picked, label(d, "ExtrasLabel")])
	await tap_node(d.find_child("CancelButton", true, false))

	# ---- Scry: absent from a Residential district, present in the Academy.
	var rows := await select_district("northreach")
	check("MR-07", not rows.has("Scry") and rows.size() > 0 and rows.has("Establish Safehouse"), "Residential (Northreach): Scry absent, %d missions listed" % rows.size())
	rows = await select_district("academy")
	check("MR-07", rows.has("Scry") and not rows["Scry"].get_meta("locked"), "Academy: Scry listed")
	rows = await select_district("temple")
	check("MR-07", rows.has("Scry"), "Temple: Scry listed")
	rows = await select_district("docks")
	check("MR-07", not rows.has("Scry"), "Docks: Scry absent")

	# ---- Establish Storehouse in Docks: refused under 50 gold, 50 gold at Start, holding on success.
	await new_scene()
	await settle_start()
	await set_gold(40)
	# Owner 2026-12-30: control of the district is needed to establish. Not held yet: both rows are locked with the reason.
	rows = await select_district("docks")
	check("MR-08", rows["Establish Storehouse"].get_meta("locked") and rows["Establish Safehouse"].get_meta("locked") and rows["Establish Storehouse"].find_child("MissionReason", true, false).text == "Need control of this district \u00b7 50 gold", "Docks not held: locked '%s'" % rows["Establish Storehouse"].find_child("MissionReason", true, false).text)
	scene.find_child("RivalDebug", true, false).DebugPlayerTakes("docks")
	rows = await select_district("docks")
	check("MR-08", rows.has("Establish Storehouse") and rows.has("Establish Safehouse"), "Docks lists both Establish missions")
	check("MR-08", rows["Establish Storehouse"].find_child("MissionReason", true, false).text == "50 gold", "the list row shows the cost: '%s'" % rows["Establish Storehouse"].find_child("MissionReason", true, false).text)
	await tap_node(rows["Establish Storehouse"])
	d = dlg()
	check("MR-09", d != null and label(d, "DistrictLabel").contains("costs 50 gold"), "the dialog shows the cost: '%s'" % label(d, "DistrictLabel"))
	await tap_node(d.find_child("Row_pim", true, false))
	var start: Button = d.find_child("StartButton", true, false)
	check("MR-09", start.disabled and label(d, "StartLabel") == "Not enough gold (need 50)", "40 gold: Start disabled, '%s'" % label(d, "StartLabel"))
	check("MR-09", label(d, "ChanceLabel") == "Success chance 90%: base 50, Persuasion level +40", "chance with Pim (Persuasion 3 on 1): '%s'" % label(d, "ChanceLabel"))
	await tap_node(d.find_child("CancelButton", true, false))
	check("MR-09", gold() == 40, "nothing was charged by the refusal (gold %d)" % gold())
	await set_gold(1000)
	await tap_node((await select_district("docks"))["Establish Storehouse"])
	await tap_node(dlg().find_child("Row_pim", true, false))
	check("MR-10", not dlg().find_child("StartButton", true, false).disabled, "1000 gold: Start enabled")
	await tap_node(dlg().find_child("StartButton", true, false))
	check("MR-10", dlg() == null and gold() == 950, "50 gold taken at Start (gold %d)" % gold())
	scene.get_node("%MapScreen").DebugForceChance(100)
	run_days(20)
	await process_frame
	await process_frame
	var cs := cards()
	check("MR-11", cs.size() == 1 and label(cs[0], "ResultTitle") == "Establish Storehouse: success", "success card '%s'" % (label(cs[0], "ResultTitle") if cs.size() > 0 else "none"))
	var texts := []
	for l in cs[0].find_children("*", "Label", true, false):
		texts.append(l.text)
	check("MR-11", texts.has("Storehouse established in Docks") and texts.has("Reward: none"), "card names the holding and the district: %s" % str(texts))
	await dismiss_all()
	var map: Control = scene.get_node("%MapArea")
	check("MR-12", map.DisplayHasStorehouse("docks") and not map.DisplayHasSafehouse("docks"), "the map marks Docks with a Storehouse")
	scene.get_node("%HoldingsTab").button_pressed = true
	await process_frame
	await process_frame
	var hs: Control = scene.get_node("%HoldingsScreen")
	var brows := hs.find_children("Building_*", "Button", true, false).filter(func(b): return not b.is_queued_for_deletion())
	check("MR-12", brows.size() == 2, "Holdings lists the Headquarters and the Storehouse (%d rows)" % brows.size())
	var store: Button = null
	for b in brows:
		if b.get_meta("kind") == "Storehouse":
			store = b
	check("MR-12", store != null and label(store, "NameLabel") == "Storehouse" and label(store, "DetailLabel") == "Docks" and store.find_child("Icon", true, false) != null and store.find_child("Tag", true, false).get_child(0).text == "STOREHOUSE", "row: icon, name, kind tag, district '%s'" % (label(store, "DetailLabel") if store else "none"))
	for b in brows:
		if b.get_meta("kind") == "Headquarters":
			check("MR-12", b.find_child("Icon", true, false) != null and b.disabled, "the Headquarters row has its icon and opens nothing")
	await tap_node(store)
	check("MR-13", hs.find_child("InventoryView", true, false) != null and label(hs, "EmptyInventoryLabel") == "Empty" and label(hs, "CapacityLabel") == "0 of 40" and hs.find_child("BackButton", true, false) != null, "inventory view (items exist since card 5 of 7): '%s', capacity '%s' and Back" % [label(hs, "EmptyInventoryLabel"), label(hs, "CapacityLabel")])
	await tap_node(hs.find_child("BackButton", true, false))
	var back_rows := hs.find_children("Building_*", "Button", true, false).filter(func(b): return not b.is_queued_for_deletion())
	check("MR-13", hs.find_child("InventoryView", true, false) == null and back_rows.size() == 2, "Back returns to the list")
	rows = await select_district("docks")
	check("MR-14", rows["Establish Storehouse"].get_meta("locked") and rows["Establish Storehouse"].find_child("MissionReason", true, false).text == "Already established", "Establish Storehouse greyed '%s'" % rows["Establish Storehouse"].find_child("MissionReason", true, false).text)
	check("MR-14", scene.get_node("%ActionContent").find_child("Holding_Storehouse", true, false) != null, "the action pane lists the Storehouse of the selected district")
	check("MR-14", not rows["Establish Safehouse"].get_meta("locked") and rows["Establish Safehouse"].find_child("MissionReason", true, false).text == "50 gold", "Establish Safehouse still offered")
	# Warehouse allows the Storehouse, Citadel does not allow the Safehouse; the district rules are in Core, only a spot check here.
	rows = await select_district("warehouse")
	check("MR-14", rows.has("Establish Storehouse") and rows.has("Establish Safehouse"), "Warehouse lists both")
	rows = await select_district("citadel")
	check("MR-14", not rows.has("Establish Storehouse") and not rows.has("Establish Safehouse"), "Citadel lists neither")

	# ---- Safehouse: info card on Holdings, mark on the map, the bonus line on a failure card.
	mapscreen().DebugAddHolding("Safehouse", "pearl")
	await process_frame
	check("MR-15", map.DisplayHasSafehouse("pearl"), "the map marks Pearl with a Safehouse")
	scene.get_node("%HoldingsTab").button_pressed = true
	await process_frame
	await process_frame
	var safe: Button = null
	for b in hs.find_children("Building_*", "Button", true, false):
		if not b.is_queued_for_deletion() and b.get_meta("kind") == "Safehouse":
			safe = b
	check("MR-15", safe != null, "Holdings lists the Safehouse")
	await tap_node(safe)
	check("MR-15", label(hs, "SafehouseEffectLabel").begins_with("Adds 20 to the failure score of missions in this district") and hs.find_child("BackButton", true, false) != null, "info card '%s'" % label(hs, "SafehouseEffectLabel"))
	await tap_node(hs.find_child("BackButton", true, false))
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	mapscreen().DebugForceChance(0)
	mapscreen().DebugForceScore(22)
	var ok := await start_mission("Heist", "pearl", ["doran", "brakk"])
	check("MR-16", ok, "Heist started in Pearl (Doran Lockpicking 3, Brakk Intimidation 3)")
	run_days(30)
	await process_frame
	await process_frame
	cs = cards()
	check("MR-16", cs.size() == 1 and label(cs[0], "OutcomeLabel") == "Fight Broke Out" and label(cs[0], "ScoreLabel") == "Failure score: 42" and label(cs[0], "SafehouseLabel") == "Safehouse bonus +20", "score 22 + Safehouse 20 = 42: '%s', '%s', '%s'" % [label(cs[0], "OutcomeLabel"), label(cs[0], "ScoreLabel"), label(cs[0], "SafehouseLabel")])
	check("MR-16", label(cs[0], "InfamyLabel") == "Infamy +1" and pip_count() == 1, "Infamy +1, one pip lit (%d)" % pip_count())
	await dismiss_all()

	# ---- Every failure outcome: a fresh game each, Heist (all six outcomes, MOCK bands to 5, 25, 40, 55, 75, 100), chance 0, forced score.
	var expect := [
		[3, "Character Killed"], [20, "Character Captured"], [35, "Character Wounded"],
		[50, "Fight Broke Out"], [70, "Close Call"], [90, "Clean Getaway"],
	]
	var killed_name := ""
	for e in expect:
		await new_scene()
		await settle_start()
		var before := await guild_names()
		mapscreen().DebugForceChance(0)
		mapscreen().DebugForceScore(e[0])
		ok = await start_mission("Heist", "pearl", ["doran", "brakk"])
		run_days(30)
		await process_frame
		await process_frame
		cs = cards()
		var tag: String = "MR-17 " + e[1]
		check(tag, ok and cs.size() == 1 and label(cs[0], "ResultTitle") == "Heist: failure", "failure card")
		if cs.size() != 1:
			continue
		check(tag, label(cs[0], "OutcomeLabel") == e[1], "outcome name '%s'" % label(cs[0], "OutcomeLabel"))
		check(tag, label(cs[0], "ScoreLabel") == "Failure score: %d" % e[0] and cs[0].find_child("SafehouseLabel", true, false) == null, "score line '%s', no Safehouse line" % label(cs[0], "ScoreLabel"))
		var clean: bool = e[1] == "Clean Getaway"
		if clean:
			check(tag, cs[0].find_child("InfamyLabel", true, false) == null and pip_count() == 0, "no Infamy line, no pip")
		else:
			check(tag, label(cs[0], "InfamyLabel") == "Infamy +1" and pip_count() == 1, "Infamy +1, pips lit %d" % pip_count())
		var hit: Node = cs[0].find_child("AffectedRow", true, false)
		if e[1] in ["Character Killed", "Character Captured", "Character Wounded"]:
			check(tag, hit != null and hit.find_child("Portrait", true, false) != null and hit.find_child("Portrait", true, false).PortraitId >= 1, "affected character with a portrait: '%s'" % (label(hit, "AffectedLabel") if hit else "none"))
		else:
			check(tag, hit == null, "no affected character")
		if e[1] == "Character Killed":
			killed_name = label(hit, "AffectedLabel").trim_suffix(" was killed")
		await dismiss_all()
		var after := await guild_names()
		if e[1] == "Character Killed":
			check(tag, after.size() == before.size() - 1 and not after.has(killed_name) and before.has(killed_name), "'%s' is gone from the Guild screen (%d -> %d)" % [killed_name, before.size(), after.size()])
		else:
			check(tag, after.size() == before.size(), "roster unchanged (%d)" % after.size())

	# ---- Killed empties the roster: the card first, then the dissolved popover.
	await new_scene()
	await settle_start()
	scene.ShowScreen(2)
	await process_frame
	await process_frame
	scene.get_node("%HiresScreen").find_child("DebugRosterOne", true, false).emit_signal("pressed")
	await process_frame
	scene.ShowScreen(0)
	await process_frame
	var left := await guild_names()
	check("MR-18", left.size() == 1, "one character left (%s)" % str(left))
	mapscreen().DebugForceChance(0)
	mapscreen().DebugForceScore(0)
	var lone: String = ""
	for id in ["mira", "doran", "brakk", "sela", "pim", "jory"]:
		for r in scene.get_node("%GuildScreen").find_children("Row_" + id, "PanelContainer", true, false):
			lone = id
	ok = await start_mission("Burglary", "pearl", [lone])
	check("MR-18", ok, "Burglary started by the last character (%s)" % lone)
	run_days(20)
	await process_frame
	await process_frame
	cs = cards()
	check("MR-18", cs.size() == 1 and label(cs[0], "OutcomeLabel") == "Character Killed" and scene.get_node_or_null("DissolvedPopover") == null, "the card shows Character Killed and the popover waits")
	await dismiss_all()
	await process_frame
	check("MR-18", scene.get_node_or_null("DissolvedPopover") != null, "the dissolved popover follows the card")

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
