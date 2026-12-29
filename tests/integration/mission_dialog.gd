# Integration check: tap an unlocked mission, the agent-selection dialog opens (cases MD-01..MD-09).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/mission_dialog.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Expected names, skills, reasons and team sizes are MOCK placeholders from game/scripts/mock/MockData.cs;
# the only real rules are Pickpocket needs Pickpocketing 1+, and away or injured characters are ineligible.
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/mock_city_districts.json"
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
		if d["id"] == "market_square":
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
	check("MD-03", dlg.find_child("DistrictLabel", true, false).text.begins_with("Market Square"), "district '%s'" % dlg.find_child("DistrictLabel", true, false).text)
	var team: String = dlg.find_child("TeamLabel", true, false).text
	check("MD-03", team == "1 agent required. Extra agents may improve success or yield.", "team line (MOCK): '%s'" % team)
	check("MD-03", dlg.find_child("CharacterScroll", true, false) is ScrollContainer, "character list is scrollable")

	# MD-04: one row per mock character; each has portrait, name, role and skill line.
	var crow := dlg.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("character_row"))
	check("MD-04", crow.size() == 6, "%d character rows" % crow.size())
	var mira: Button = dlg.find_child("Row_mira", true, false)
	check("MD-04", mira.find_child("Portrait", true, false) != null and mira.find_child("NameLabel", true, false).text.strip_edges() != "" and mira.find_child("Portrait", true, false).PortraitId >= 1, "portrait and name (random MOCK name)")
	check("MD-04", mira.find_child("DetailLabel", true, false).text == "Pickpocket \u00b7 Pickpocketing 3", "detail '%s'" % mira.find_child("DetailLabel", true, false).text)

	# MD-05: ineligible rows (Pickpocket): Brakk level 0, Sela away, Jory injured. Reason laid over, row disabled.
	var expect := {
		"brakk": "Needs Pickpocketing 1+ (has 0)",
		"sela": "Away on a mission: Burglary, Noble Qtr",
		"jory": "Injured, recovers next month",
	}
	for id in expect:
		var r: Button = dlg.find_child("Row_" + id, true, false)
		var band := r.find_child("ReasonLabel", true, false)
		check("MD-05 " + id, r.disabled and band != null and band.text == expect[id], "disabled, reason '%s'" % (band.text if band else "<none>"))
	for id in ["mira", "doran", "pim"]:
		var r: Button = dlg.find_child("Row_" + id, true, false)
		check("MD-05 " + id, not r.disabled and r.find_child("ReasonLabel", true, false) == null, "eligible, enabled, no reason")

	# MD-06: Send is disabled until someone is selected; the tick shows on the selected row.
	var send: Button = dlg.find_child("SendButton", true, false)
	check("MD-06", send.disabled, "Send disabled with nothing selected")
	await tap_node(vpc, mira)
	check("MD-06", mira.button_pressed and mira.find_child("Tick", true, false).Checked and not send.disabled, "Mira ticked, Send enabled")

	# MD-07: Pickpocket allows extras (MOCK), so a second pick is added, and a tap on a ticked row clears it.
	var doran: Button = dlg.find_child("Row_doran", true, false)
	await tap_node(vpc, doran)
	check("MD-07", doran.button_pressed and mira.button_pressed, "second pick added, both ticked")
	await tap_node(vpc, doran)
	check("MD-07", not doran.button_pressed and not doran.find_child("Tick", true, false).Checked and mira.button_pressed, "tapping a ticked row unticks it")

	# MD-08: Cancel closes with no state change (reopened, Mira is still selectable).
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))
	check("MD-08", scene.find_child("MissionDialog", true, false) == null, "dialog closed by Cancel")
	await tap_node(vpc, by_name["Pickpocket"])
	dlg = scene.find_child("MissionDialog", true, false)
	check("MD-08", not dlg.find_child("Row_mira", true, false).disabled and selected_count(dlg) == 0, "after Cancel nobody is away and the selection is empty")
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))

	# MD-09: Send closes the dialog, marks the character Away; reopening shows them ineligible. No resolution.
	await tap_node(vpc, by_name["Pickpocket"])
	dlg = scene.find_child("MissionDialog", true, false)
	await tap_node(vpc, dlg.find_child("Row_mira", true, false))
	await tap_node(vpc, dlg.find_child("SendButton", true, false))
	check("MD-09", scene.find_child("MissionDialog", true, false) == null, "dialog closed by Send")
	await tap_node(vpc, by_name["Pickpocket"])
	dlg = scene.find_child("MissionDialog", true, false)
	var mr: Button = dlg.find_child("Row_mira", true, false)
	var reason: String = mr.find_child("ReasonLabel", true, false).text
	check("MD-09", mr.disabled and reason == "Away on a mission: Pickpocket, Market Square", "reopened: Mira greyed, '%s'" % reason)
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))

	# MD-10: a single-agent no-extras mission (Gather Intel, MOCK) allows one pick, a team mission (Bribe Guards, MOCK 2+) needs two.
	await tap_node(vpc, by_name["Gather Intel"])
	dlg = scene.find_child("MissionDialog", true, false)
	check("MD-10", dlg.find_child("TeamLabel", true, false).text == "1 agent required.", "single agent, no extras line: '%s'" % dlg.find_child("TeamLabel", true, false).text)
	await tap_node(vpc, dlg.find_child("Row_doran", true, false))
	await tap_node(vpc, dlg.find_child("Row_pim", true, false))
	check("MD-10", dlg.find_child("Row_pim", true, false).button_pressed and not dlg.find_child("Row_doran", true, false).button_pressed, "single pick moves to the last tapped row")
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))
	await tap_node(vpc, by_name["Bribe Guards"])
	dlg = scene.find_child("MissionDialog", true, false)
	check("MD-10", dlg.find_child("TeamLabel", true, false).text == "2 agents required. Extra agents may improve success or yield.", "team line '%s'" % dlg.find_child("TeamLabel", true, false).text)
	await tap_node(vpc, dlg.find_child("Row_doran", true, false))
	check("MD-10", dlg.find_child("SendButton", true, false).disabled, "Send disabled with 1 of 2")
	await tap_node(vpc, dlg.find_child("Row_pim", true, false))
	await tap_node(vpc, dlg.find_child("Row_brakk", true, false))
	check("MD-10", not dlg.find_child("SendButton", true, false).disabled and selected_count(dlg) == 3, "Send enabled, extras allowed (%d selected)" % selected_count(dlg))

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)

func selected_count(dlg: Control) -> int:
	return dlg.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("character_row") and b.button_pressed).size()
