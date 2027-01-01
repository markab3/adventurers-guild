# Integration check: playable missions: start through the dialog, run on the game clock, results (cases MP-01..MP-11).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/mission_play.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Runs the real scene res://scenes/main.tscn in a SubViewport. Time is advanced with Main.AdvanceClock (the call
# Main._Process makes with the frame delta) while no frame is awaited, so real time never leaks into the game clock.
# Mission numbers (durations, chances, rewards, recovery days, control loss) are MOCK (src/AdventurersGuild.Core/Data/mock_missions.json)
# and the runner's random seed is MOCK (MockData.MissionSeed): the test checks the outcome against what the UI itself reports
# (result card vs status vs gold vs control), not against a hard-coded roll, except where the MOCK data fixes the value.
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
var failures := 0
var districts := {}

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

# Advance whole game days at 1x (one real second each), then stop the clock again. No frame is awaited in between.
func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(1)
	for i in days:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)

func select_district(vpc: SubViewport, scene: Control, id: String) -> Dictionary:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	var d: Dictionary = districts[id]
	await tap(vpc, map.get_global_rect().position + map.MapToLocal(Vector2(d["label"][0], d["label"][1])))
	var rows := {}
	for b in scene.get_node("%ActionContent").find_children("*", "Button", true, false):
		if b.is_in_group("mission_row"):
			rows[b.get_meta("mission")] = b
	return rows

# Missions now last 10 to 30 days, so the Patrol loop below spans many months without income (Patrol pays nothing)
# and month-end wages would eventually drop characters and cancel missions. The DEBUG gold control on the Hires
# screen keeps the loop on what it tests (result cards, status, control, level-ups), not on the wage rule.
func top_up_gold(scene: Control) -> void:
	scene.ShowScreen(2)
	await process_frame
	await process_frame
	var hires: Node = scene.get_node("%HiresScreen")
	hires.find_child("DebugGoldInput", true, false).text = "100000"
	hires.find_child("DebugGoldSet", true, false).emit_signal("pressed")
	scene.ShowScreen(0)
	await process_frame
	await process_frame

func dialog(scene: Control) -> Control:
	return scene.find_child("MissionDialog", true, false)

# Name -> {id, status, arrow} for every Guild row. Switches to the Guild tab and back to the map.
func read_guild(scene: Control) -> Dictionary:
	scene.get_node("%GuildTab").button_pressed = true
	await process_frame
	await process_frame
	var out := {}
	for r in scene.get_node("%GuildScreen").find_children("Row_*", "PanelContainer", true, false):
		var nm: String = r.find_child("NameLabel", true, false).text
		var st: String = r.find_child("RoleStatusLabel", true, false).text
		out[nm] = {"id": String(r.name).trim_prefix("Row_"), "status": st.split(" \u00b7 ", true, 1)[1], "arrow": r.find_child("LevelUpButton", true, false) != null}
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	return out

func cards(scene: Control) -> Array:
	return scene.get_tree().get_nodes_in_group("result_toast").filter(func(c): return scene.is_ancestor_of(c))

func card_lines(card: Node) -> Array:
	var lines := []
	for l in card.find_children("*", "Label", true, false):
		lines.append(l.text)
	return lines

func dismiss_all(scene: Control) -> void:
	# Mission result cards, then the month-end card(s) the long play now reaches (a month-end card waits behind mission
	# cards and shows once they are gone; added with the month-end card, 2026-12-29).
	for round in 40:
		var shown: Array = cards(scene) + scene.get_tree().get_nodes_in_group("month_end_toast").filter(func(c): return scene.is_ancestor_of(c))
		if shown.is_empty():
			break
		for c in shown:
			c.find_child("DismissButton", true, false).emit_signal("pressed")
		await process_frame
	await process_frame

func gold(scene: Control) -> int:
	return int(scene.get_node("%GoldLabel").text.trim_prefix("GOLD ").replace(",", ""))

func strip_text(scene: Control) -> String:
	return scene.get_node("%RunningMissions").find_child("RunningToggle", true, false).text

func _initialize() -> void:
	for d in JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]:
		districts[d["id"]] = d
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	scene.SetAutoPause(false)   # this script runs days with result cards left up; auto pause has its own script (auto_pause.gd)
	# The rivals are switched off with the DEBUG toggle (changed 2026-12-30, card "Aggressive rivals"): this script checks the player's own mission cards over
	# some 400 game days, and the Domination rivals would otherwise destroy the player's headquarters or characters within that time and end the game.
	var rivals_toggle: Button = scene.find_child("DebugRivalsToggle", true, false)
	if rivals_toggle != null:
		rivals_toggle.button_pressed = false

	# MP-01: the game starts with Sela on a mission (MOCK start), Jory wounded (MOCK 24 days), the rest idle; one running mission.
	var g: Dictionary = await read_guild(scene)
	var sela_name: String = ""
	var jory_name: String = ""
	var mira_name: String = ""
	for nm in g:
		match g[nm]["id"]:
			"sela": sela_name = nm
			"jory": jory_name = nm
			"mira": mira_name = nm
	check("MP-01", g[sela_name]["status"] == "Busy: Burglary in Pearl" and g[jory_name]["status"] == "Wounded, 24 days left" and g[mira_name]["status"] == "Idle", "Sela '%s', Jory '%s', Mira '%s'" % [g[sela_name]["status"], g[jory_name]["status"], g[mira_name]["status"]])
	check("MP-01", strip_text(scene).begins_with("Missions in progress (1)") and scene.DateText == "1 January 1312" and gold(scene) == 1240, "strip '%s', date '%s', gold %d" % [strip_text(scene), scene.DateText, gold(scene)])

	# MP-02: start Pickpocket in the Market with Mira through the UI. Mira becomes Busy on the Guild screen; the strip counts 2.
	var rows := await select_district(vpc, scene, "market")
	await tap_node(vpc, rows["Pickpocket"])
	var dlg := dialog(scene)
	await tap_node(vpc, dlg.find_child("Row_mira", true, false))
	var start: Button = dlg.find_child("StartButton", true, false)
	check("MP-02", not start.disabled and dlg.find_child("StartLabel", true, false).text == "Start with Agent", "Start enabled: '%s'" % dlg.find_child("StartLabel", true, false).text)
	await tap_node(vpc, start)
	check("MP-02", dialog(scene) == null and strip_text(scene).begins_with("Missions in progress (2)"), "dialog closed, strip '%s'" % strip_text(scene))
	g = await read_guild(scene)
	check("MP-02", g[mira_name]["status"] == "Busy: Pickpocket in Market", "Mira: '%s'" % g[mira_name]["status"])

	# MP-03: the strip lists both missions with name, district, team, 0 progress and days left. Opened by a tap on its row.
	await tap_node(vpc, scene.get_node("%RunningMissions").find_child("RunningToggle", true, false))
	var rm: Control = scene.get_node("%RunningMissions")
	var a1: Control = rm.find_child("Active_1", true, false)
	check("MP-03", rm.find_child("Active_0", true, false).find_child("ActiveName", true, false).text == "Burglary \u00b7 Pearl" and a1.find_child("ActiveName", true, false).text == "Pickpocket \u00b7 Market", "rows: '%s' and '%s'" % [rm.find_child("Active_0", true, false).find_child("ActiveName", true, false).text, a1.find_child("ActiveName", true, false).text])
	check("MP-03", a1.find_child("ActiveTeam", true, false).text == mira_name and a1.find_child("ActiveLeft", true, false).text == "10 days left" and a1.find_child("ActiveBar", true, false).value == 0.0, "team '%s', '%s', bar %s" % [a1.find_child("ActiveTeam", true, false).text, a1.find_child("ActiveLeft", true, false).text, a1.find_child("ActiveBar", true, false).value])
	check("MP-03", rm.find_child("Active_0", true, false).find_child("ActiveLeft", true, false).text == "20 days left", "Burglary '%s' (MOCK 20 days)" % rm.find_child("Active_0", true, false).find_child("ActiveLeft", true, false).text)

	# MP-04: Paused (the default speed): 30 real seconds change nothing.
	scene.SetSpeed(0)
	for i in 30:
		scene.AdvanceClock(1.0)
	await process_frame
	check("MP-04", scene.DateText == "1 January 1312" and a1.find_child("ActiveLeft", true, false).text == "10 days left" and a1.find_child("ActiveBar", true, false).value == 0.0 and cards(scene).size() == 0, "date '%s', '%s', bar %s, no result" % [scene.DateText, a1.find_child("ActiveLeft", true, false).text, a1.find_child("ActiveBar", true, false).value])

	# MP-05: half a game day at 1x fills 5 percent of a 10-day mission; one whole day leaves 9 days.
	scene.SetSpeed(1)
	scene.AdvanceClock(0.5)
	scene.SetSpeed(0)
	await process_frame
	var bar: float = a1.find_child("ActiveBar", true, false).value
	check("MP-05", abs(bar - 0.05) < 0.01 and a1.find_child("ActiveLeft", true, false).text == "10 days left", "after 0.5 day: bar %s (expect 0.05), '%s'" % [bar, a1.find_child("ActiveLeft", true, false).text])
	scene.SetSpeed(1)
	scene.AdvanceClock(0.5)
	scene.SetSpeed(0)
	await process_frame
	rm = scene.get_node("%RunningMissions")
	a1 = rm.find_child("Active_1", true, false)
	check("MP-05", scene.DateText == "2 January 1312" and a1.find_child("ActiveLeft", true, false).text == "9 days left" and abs(a1.find_child("ActiveBar", true, false).value - 0.1) < 0.01 and cards(scene).size() == 0, "after 1 day: '%s', '%s', bar %s" % [scene.DateText, a1.find_child("ActiveLeft", true, false).text, a1.find_child("ActiveBar", true, false).value])

	# MP-06: day 10: Pickpocket finishes. One result card; Mira is Available again unless the card says she was hurt;
	# the gold, status and strip all agree with the card.
	var gold_before := gold(scene)
	run_days(scene, 9)
	await process_frame
	await process_frame
	var cs := cards(scene)
	check("MP-06", cs.size() == 1 and scene.DateText == "11 January 1312", "one result card on '%s'" % scene.DateText)
	var lines: Array = card_lines(cs[0])
	var success: bool = lines[0] == "Pickpocket: success"
	check("MP-06", lines[0] in ["Pickpocket: success", "Pickpocket: failure"] and lines[1] == "Market \u00b7 11 January 1312", "headline '%s', where '%s'" % [lines[0], lines[1]])
	check("MP-06", gold(scene) == gold_before + (40 if success else 0) and (("Reward: 40 gold" in lines) == success), "gold %d -> %d, reward line present: %s" % [gold_before, gold(scene), "Reward: 40 gold" in lines])
	g = await read_guild(scene)
	var hurt := ""
	for l in lines:
		if l.begins_with(mira_name) and (" is wounded, back in " in l or " is imprisoned, back in " in l):
			hurt = l
	var mira_status: String = g[mira_name]["status"]
	if hurt == "":
		check("MP-06", mira_status == "Idle" and strip_text(scene).begins_with("Missions in progress (1)"), "Mira unhurt: '%s', strip '%s'" % [mira_status, strip_text(scene)])
	else:
		var word := "Wounded, 30 days left" if " is wounded" in hurt else "Imprisoned, 50 days left"
		check("MP-06", mira_status == word and hurt.ends_with("(10 February 1312)" if " is wounded" in hurt else "(2 March 1312)"), "Mira hurt: card '%s', Guild '%s' (MOCK 30 / 50 days)" % [hurt, mira_status])
	print("INFO MP-06: Pickpocket result with the MOCK seed: %s" % [lines])
	await dismiss_all(scene)
	check("MP-06", cards(scene).size() == 0, "Dismiss removes the card")

	# MP-07: Burglary (Sela, MOCK 20 days) finishes on day 20: second card, Sela's status follows it.
	run_days(scene, 10)
	await process_frame
	await process_frame
	cs = cards(scene)
	check("MP-07", cs.size() == 1 and scene.DateText == "21 January 1312" and card_lines(cs[0])[0].begins_with("Burglary: "), "Burglary card on '%s': %s" % [scene.DateText, card_lines(cs[0])[0] if cs.size() == 1 else "<none>"])
	lines = card_lines(cs[0])
	g = await read_guild(scene)
	var sela_hurt := false
	for l in lines:
		if l.begins_with(sela_name) and (" is wounded" in l or " is imprisoned" in l):
			sela_hurt = true
	check("MP-07", (g[sela_name]["status"] != "Idle") == sela_hurt and not g[sela_name]["status"].begins_with("Busy"), "Sela no longer Busy: '%s' (card hurt: %s)" % [g[sela_name]["status"], sela_hurt])
	print("INFO MP-07: Burglary result with the MOCK seed: %s" % [lines])
	check("MP-07", g[jory_name]["status"] == "Wounded, 4 days left", "Jory's remaining time counts down on the Guild screen: '%s' (24 - 20 days)" % g[jory_name]["status"])
	await dismiss_all(scene)
	await tap_node(vpc, scene.get_node("%RunningMissions").find_child("RunningToggle", true, false))
	check("MP-07", strip_text(scene).begins_with("Missions in progress (0)"), "nothing running: '%s'" % strip_text(scene))

	# MP-08..MP-11: keep patrolling the Slums (MOCK: Patrol, no skill requirement, 85% success, failure is Wounded or ControlLoss)
	# until a level-up and a control loss were seen (bounded). Each finished mission is checked against what the UI shows.
	var control := 60   # starting control in the player's own district (MOCK, MockData.StartingControl)
	var order := ["brakk", "sela", "jory", "pim", "doran", "mira"]
	var seen_levelup := false
	var seen_control := false
	var seen_wound := false
	var attempts := 0
	var stalls := 0
	while attempts < 150 and not (seen_levelup and seen_control and seen_wound):
		await top_up_gold(scene)
		rows = await select_district(vpc, scene, "slums")
		await tap_node(vpc, rows["Patrol"])
		dlg = dialog(scene)
		var pick: Button = null
		for id in order:
			var r: Button = dlg.find_child("Row_" + id, true, false)
			if r != null and not r.disabled:
				pick = r
				break
		if pick == null:
			await tap_node(vpc, dlg.find_child("CancelButton", true, false))
			stalls += 1
			if stalls > 60:
				break
			run_days(scene, 1)
			await process_frame
			continue
		var picked_name: String = pick.find_child("NameLabel", true, false).text
		await tap_node(vpc, pick)
		await tap_node(vpc, dlg.find_child("StartButton", true, false))
		attempts += 1
		var day_before: String = scene.DateText
		run_days(scene, 20)
		await process_frame
		await process_frame
		cs = cards(scene)
		if cs.size() != 1:
			check("MP-08", false, "attempt %d: expected one result card, got %d" % [attempts, cs.size()])
			break
		lines = card_lines(cs[0])
		var ok: bool = lines[0] == "Patrol: success"
		if not ok:
			ok = lines[0] == "Patrol: failure"
		if not ok:
			check("MP-08", false, "attempt %d: unexpected headline '%s'" % [attempts, lines[0]])
			break
		await select_district(vpc, scene, "slums")
		var ctl_text: String = scene.get_node("%ActionContent").find_child("ControlLabel", true, false).text
		for l in lines:
			if l.begins_with("Control lost in Slums: "):
				var lost := int(l.trim_prefix("Control lost in Slums: "))
				control = max(0, control - lost)
				if not seen_control:
					check("MP-09", lost == 5, "control lost on failure: '%s' (MOCK 5)" % l)
				seen_control = true
		if lines[0] == "Patrol: success":
			control = min(100, control + 5)   # the control missions now really gain control (MOCK Patrol +5, card: rival world rules)
		var expect_ctl := "Control %d  (%s)" % [control, "territory" if control >= 50 else "below threshold"]
		if ctl_text != expect_ctl:
			check("MP-09", false, "attempt %d: district panel says '%s', expected '%s'" % [attempts, ctl_text, expect_ctl])
			break
		g = await read_guild(scene)
		for l in lines:
			if " can level up" in l:
				var nm: String = l.replace(" can level up (Guild screen)", "")
				if not seen_levelup:
					check("MP-10", g[nm]["arrow"], "%s: card says level-up pending, the green arrow is on the Guild row (attempt %d)" % [nm, attempts])
				seen_levelup = true
			for who in g:
				if l.begins_with(who + " is wounded, back in "):
					if not seen_wound:
						var st: String = g[who]["status"]
						check("MP-11", st == "Wounded, 30 days left", "%s: card '%s', Guild '%s' (MOCK 30 days)" % [who, l, st])
						run_days(scene, 1)
						await process_frame
						var g2: Dictionary = await read_guild(scene)
						check("MP-11", g2[who]["status"] == "Wounded, 29 days left", "one day later: '%s'" % g2[who]["status"])
						g = g2
					seen_wound = true
		# Whoever came back unhurt is Idle again (no stuck Busy state).
		var any_busy := false
		for who in g:
			if g[who]["status"].begins_with("Busy"):
				any_busy = true
		if any_busy:
			check("MP-08", false, "attempt %d: someone is still Busy after every mission finished: %s" % [attempts, g])
			break
		await dismiss_all(scene)
	check("MP-08", attempts > 0 and failures == 0, "%d Patrol missions started, resolved, shown and cleared without a stuck Busy state" % attempts)
	check("MP-09", seen_control, "a failed Patrol lowered the Slums control (final panel value %d), shown in the district panel" % control)
	check("MP-10", seen_levelup, "a level-up became pending and the arrow showed on the Guild screen")
	check("MP-11", seen_wound, "a wounded character showed status with remaining days on the Guild screen")

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
