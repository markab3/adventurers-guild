# Integration check: tap an unlocked mission, the agent-selection dialog opens (cases MD-01..MD-09).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/mission_dialog.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Expected names, skills, reasons and team sizes are MOCK placeholders (game/scripts/mock/MockData.cs and
# src/AdventurersGuild.Core/Data/mock_missions.json); the real rules are in Core (MissionCoverage, MissionRunner).
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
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
	# Scroll the node into view first when it sits in a ScrollContainer (the pane and the dialog list scroll).
	var p := n.get_parent()
	while p != null and not (p is ScrollContainer):
		p = p.get_parent()
	if p != null:
		(p as ScrollContainer).ensure_control_visible(n)
		await process_frame
		await process_frame
	await tap(vpc, n.get_global_rect().get_center())

func _initialize() -> void:
	var districts: Array = JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]
	var market := {}
	for d in districts:
		if d["id"] == "market":
			market = d
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()   # whole city in view so every label point is on screen
	var pane: Control = scene.get_node("%ActionContent")
	var origin := map.get_global_rect().position
	await tap(vpc, origin + map.MapToLocal(Vector2(market["label"][0], market["label"][1])))

	var rows := pane.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("mission_row"))
	var by_name := {}
	for r in rows:
		by_name[r.get_meta("mission")] = r

	# MD-01: no dialog before a mission is tapped.
	check("MD-01", scene.find_child("MissionDialog", true, false) == null, "no dialog at start")

	# MD-02: a locked mission does nothing.
	await tap_node(vpc, by_name["Shakedown"])
	check("MD-02", scene.find_child("MissionDialog", true, false) == null, "locked mission (Shakedown) does not open the dialog")

	# MD-03: an unlocked mission opens the dialog with title, district and team line.
	await tap_node(vpc, by_name["Pickpocket"])
	var dlg: Control = scene.find_child("MissionDialog", true, false)
	check("MD-03", dlg != null, "dialog opened")
	if dlg == null:
		print("RESULT: FAIL")
		quit(1)
		return
	check("MD-03", dlg.find_child("MissionTitle", true, false).text == "Pickpocket", "title")
	check("MD-03", dlg.find_child("DistrictLabel", true, false).text.begins_with("Market"), "district '%s'" % dlg.find_child("DistrictLabel", true, false).text)
	var team: String = dlg.find_child("TeamLabel", true, false).text
	check("MD-03", team == "1 to 4 agents. Extra agents may improve success or yield.", "team line (MOCK): '%s'" % team)
	check("MD-03", dlg.find_child("CharacterScroll", true, false) is ScrollContainer, "character list is scrollable")

	# MD-04: one row per mock character; each has portrait, name, role and skill line.
	var crow := dlg.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("character_row"))
	check("MD-04", crow.size() == 6, "%d character rows" % crow.size())
	var mira: Button = dlg.find_child("Row_mira", true, false)
	check("MD-04", mira.find_child("Portrait", true, false) != null and mira.find_child("NameLabel", true, false).text.strip_edges() != "" and mira.find_child("Portrait", true, false).PortraitId >= 1, "portrait and name (random MOCK name)")
	check("MD-04", mira.find_child("DetailLabel", true, false).text == "Pickpocket \u00b7 Thievery 3", "detail '%s'" % mira.find_child("DetailLabel", true, false).text)

	# MD-05: unavailable rows: Sela is Busy (MOCK starting mission), Jory Wounded (MOCK 24 days). Reason laid over, row disabled.
	# Brakk has no Thievery but is still selectable (an extra pair of hands; only the checklist cares about skills).
	var expect := {
		"sela": "Busy: Burglary in Pearl",
		"jory": "Wounded, 24 days left",
	}
	for id in expect:
		var r: Button = dlg.find_child("Row_" + id, true, false)
		var band := r.find_child("ReasonLabel", true, false)
		check("MD-05 " + id, r.disabled and band != null and band.text == expect[id], "disabled, reason '%s'" % (band.text if band else "<none>"))
	for id in ["mira", "doran", "pim", "brakk"]:
		var r: Button = dlg.find_child("Row_" + id, true, false)
		check("MD-05 " + id, not r.disabled and r.find_child("ReasonLabel", true, false) == null, "available, enabled, no reason")
	check("MD-05", dlg.find_child("Row_brakk", true, false).find_child("DetailLabel", true, false).text == "Strong-arm", "a character without the skill shows no contributing skill")

	# MD-06: the checklist has one line (Thievery 1), not covered; Start is disabled and says what is missing.
	var send: Button = dlg.find_child("StartButton", true, false)
	var req0: Control = dlg.find_child("Req_0", true, false)
	check("MD-06", req0 != null and req0.find_child("ReqLabel", true, false).text == "Thievery 1" and dlg.find_child("Req_1", true, false) == null, "one requirement line 'Thievery 1'")
	check("MD-06", not req0.find_child("Tick", true, false).Checked and req0.find_child("CoveredByLabel", true, false).text == "not covered", "not covered at the start")
	check("MD-06", send.disabled and send.find_child("StartLabel", true, false).text == "Needs at least 1 agent \u00b7 Missing Thievery 1", "Start disabled, shows '%s'" % send.find_child("StartLabel", true, false).text)
	# Brakk alone does not cover it (no Thievery).
	var brakk: Button = dlg.find_child("Row_brakk", true, false)
	await tap_node(vpc, brakk)
	check("MD-06", brakk.button_pressed and send.disabled and send.find_child("StartLabel", true, false).text == "Missing Thievery 1" and not req0.find_child("Tick", true, false).Checked, "Brakk picked: team size fine, requirement still missing ('%s')" % send.find_child("StartLabel", true, false).text)
	await tap_node(vpc, brakk)
	# Mira covers it: the tick shows, her name is on the line, Start is enabled.
	await tap_node(vpc, mira)
	check("MD-06", mira.button_pressed and mira.find_child("Tick", true, false).Checked and not send.disabled, "Mira ticked, Start enabled")
	check("MD-06", req0.find_child("Tick", true, false).Checked and req0.find_child("CoveredByLabel", true, false).text == mira.find_child("NameLabel", true, false).text, "checklist ticked, covered by '%s'" % req0.find_child("CoveredByLabel", true, false).text)

	# MD-07: Pickpocket takes 1 to 4 agents (teamMin + 3 by rule): a second pick is added, a third is an extra, a tap on a ticked row clears it.
	var doran: Button = dlg.find_child("Row_doran", true, false)
	await tap_node(vpc, doran)
	check("MD-07", doran.button_pressed and mira.button_pressed, "second pick added, both ticked")
	check("MD-07", req0.find_child("CoveredByLabel", true, false).text.contains(","), "both cover Thievery 1: '%s'" % req0.find_child("CoveredByLabel", true, false).text)
	await tap_node(vpc, brakk)
	check("MD-07", brakk.button_pressed and selected_count(dlg) == 3, "third pick accepted as an extra (team of up to 4)")
	await tap_node(vpc, brakk)
	await tap_node(vpc, doran)
	check("MD-07", not doran.button_pressed and not doran.find_child("Tick", true, false).Checked and mira.button_pressed, "tapping a ticked row unticks it")

	# MD-08: Cancel closes with no state change (reopened, Mira is still selectable, nothing selected).
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))
	check("MD-08", scene.find_child("MissionDialog", true, false) == null, "dialog closed by Cancel")
	await tap_node(vpc, by_name["Pickpocket"])
	dlg = scene.find_child("MissionDialog", true, false)
	check("MD-08", not dlg.find_child("Row_mira", true, false).disabled and selected_count(dlg) == 0 and scene.get_node("%RunningMissions").find_child("RunningToggle", true, false).text.begins_with("Missions in progress (1)"), "after Cancel nobody is busy (only Sela's MOCK mission runs) and the selection is empty")
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))

	# MD-09: Start closes the dialog and makes the character Busy; reopening shows them greyed with the mission and district.
	await tap_node(vpc, by_name["Pickpocket"])
	dlg = scene.find_child("MissionDialog", true, false)
	await tap_node(vpc, dlg.find_child("Row_mira", true, false))
	await tap_node(vpc, dlg.find_child("StartButton", true, false))
	check("MD-09", scene.find_child("MissionDialog", true, false) == null, "dialog closed by Start")
	await tap_node(vpc, by_name["Pickpocket"])
	dlg = scene.find_child("MissionDialog", true, false)
	var mr: Button = dlg.find_child("Row_mira", true, false)
	var reason: String = mr.find_child("ReasonLabel", true, false).text
	check("MD-09", mr.disabled and reason == "Busy: Pickpocket in Market", "reopened: Mira greyed, '%s'" % reason)
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))

	# MD-10: Gather Intel (MOCK 1 agent, so up to 4 by rule) takes extra picks; a team mission (Bribe Guards, MOCK 2 to 5) needs two.
	await tap_node(vpc, by_name["Gather Intel"])
	dlg = scene.find_child("MissionDialog", true, false)
	check("MD-10", dlg.find_child("TeamLabel", true, false).text == "1 to 4 agents. Extra agents may improve success or yield.", "team line (teamMin 1): '%s'" % dlg.find_child("TeamLabel", true, false).text)
	await tap_node(vpc, dlg.find_child("Row_doran", true, false))
	await tap_node(vpc, dlg.find_child("Row_pim", true, false))
	check("MD-10", dlg.find_child("Row_pim", true, false).button_pressed and dlg.find_child("Row_doran", true, false).button_pressed, "both picks held (extras allowed)")
	check("MD-10", dlg.find_child("StartButton", true, false).disabled and dlg.find_child("StartLabel", true, false).text == "Missing Gather Information 1", "no character has Gather Information (MOCK): Start says '%s'" % dlg.find_child("StartLabel", true, false).text)
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))
	# Bribe Guards is locked in the market now (Control 10+ and the player has none there), so open it as the list would.
	scene.get_node("%MapScreen").OpenMissionDialog("Bribe Guards", "market")
	await process_frame
	dlg = scene.find_child("MissionDialog", true, false)
	check("MD-10", dlg.find_child("TeamLabel", true, false).text == "2 to 5 agents. Extra agents may improve success or yield.", "team line '%s'" % dlg.find_child("TeamLabel", true, false).text)
	await tap_node(vpc, dlg.find_child("Row_pim", true, false))
	check("MD-10", dlg.find_child("StartButton", true, false).disabled and dlg.find_child("StartLabel", true, false).text == "Needs at least 2 agents", "Start disabled with 1 of 2: '%s'" % dlg.find_child("StartLabel", true, false).text)
	await tap_node(vpc, dlg.find_child("Row_doran", true, false))
	check("MD-10", not dlg.find_child("StartButton", true, false).disabled and selected_count(dlg) == 2, "2 picked (Pim covers Persuasion 1): Start enabled")
	await tap_node(vpc, dlg.find_child("Row_brakk", true, false))
	check("MD-10", not dlg.find_child("StartButton", true, false).disabled and selected_count(dlg) == 3, "extra agent allowed up to 3 (%d selected)" % selected_count(dlg))

	# MD-11: a mission with two requirements (Heist: Lockpicking 2 and Intimidation 1, MOCK; the owner's example). Two characters
	# cover one line each; one character alone covers only his line; the levels are not added up. Heist is not listed in the
	# market, so the dialog is opened through the same call the district list uses.
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))
	scene.get_node("%MapScreen").OpenMissionDialog("Heist", "pearl")
	await process_frame
	dlg = scene.find_child("MissionDialog", true, false)
	check("MD-11", dlg.find_child("Req_0", true, false).find_child("ReqLabel", true, false).text == "Lockpicking 2" and dlg.find_child("Req_1", true, false).find_child("ReqLabel", true, false).text == "Intimidation 1", "two lines, Lockpicking 2 and Intimidation 1")
	var heist_start: Button = dlg.find_child("StartButton", true, false)
	await tap_node(vpc, dlg.find_child("Row_doran", true, false))
	check("MD-11", dlg.find_child("Req_0", true, false).find_child("Tick", true, false).Checked and not dlg.find_child("Req_1", true, false).find_child("Tick", true, false).Checked and heist_start.disabled, "Doran (Lockpicking 3) covers line 1 only; Start disabled ('%s')" % heist_start.find_child("StartLabel", true, false).text)
	await tap_node(vpc, dlg.find_child("Row_brakk", true, false))
	check("MD-11", dlg.find_child("Req_1", true, false).find_child("CoveredByLabel", true, false).text == dlg.find_child("Row_brakk", true, false).find_child("NameLabel", true, false).text and not heist_start.disabled, "Brakk (Intimidation 3) covers line 2, two characters cover both lines: Start enabled")

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)



func selected_count(dlg: Control) -> int:
	return dlg.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("character_row") and b.button_pressed).size()
