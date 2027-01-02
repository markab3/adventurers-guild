# Integration check: the action pane by intel level, rival operation notices as toast and Events log entry, the Events tab (badge, list, tap to the
# district), character locations on the Guild screen and in the mission dialog, the Call in Hit picker at intel 4 and 5, no rival goal in any UI text
# (cases EI-01..EI-12, docs/integration-tests/intel-levels.md).
# Run from the repo root (after `godot --headless --path game --import`):
#   godot --headless --path game --script "$PWD/tests/integration/events_and_intel_ui.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case. Godot prints SCRIPT ERROR / ERROR lines on any error in the game
# code: the run must have none.
# Real flow: title scene -> New Game -> settings screen -> Start. The DEBUG panel's buttons and hooks (debug builds only, marked for removal) set up the
# situations: intel 0 to 5 in a district, a rival running a mission (it succeeds or fails on demand), rivals off so they do not plan by themselves.
# Time is advanced with Main.AdvanceClock; the toast clock with EventToasts.Advance (no real seconds are waited).
# Owner statements asserted: the five intel levels and "Characters have to be in a district. They start in your HQ district. They move to a district when
# sent on a mission there and stay until the next mission." and "I would rather the notice come at completion. You always get a message if it fails too
# (who and what)". The pane lines, texts, toast and badge are chosen, owner may change (docs/features/intel-levels.md, main-ui.md).
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn. Not covered: a device.
extends SceneTree

const GOALS := ["territory", "domination", "income", "influence"]
const UNKNOWN := "Unknown: you need intel here to see who controls it"
const ALLOWED := ["Refreshes next month. Three candidates each month, plus more from territory you control."]
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames(n: int = 3) -> void:
	for i in n:
		await process_frame

func start_game(enemies: int, gold: int, seed: int) -> Node:
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	current_scene.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	var s := current_scene
	s.TypeSeed(str(seed))
	s.SetEnemies(enemies)
	s.SetRecruits(4)   # written for four starting characters per guild; the New Game default is 2 since 2027-01-01
	s.TypeGold(str(gold), true)
	await frames()
	s.find_child("StartButton", true, false).emit_signal("pressed")
	await frames()
	current_scene.find_child("DebugToggle", true, false).button_pressed = true
	current_scene.SetAutoPause(false)   # this script runs the clock with cards left up; auto pause has its own script (auto_pause.gd)
	await frames()
	return current_scene

func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(2)
	for i in days / 2:
		scene.AdvanceClock(1.0)
	if days % 2 == 1:
		scene.AdvanceClock(0.5)
	scene.SetSpeed(0)

func cards_now(scene: Node, group: String) -> Array:
	return scene.get_tree().get_nodes_in_group(group).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func dismiss_all(scene: Node) -> void:
	for g in ["result_toast", "loss_toast", "month_end_toast"]:
		for c in cards_now(scene, g):
			c.find_child("DismissButton", true, false).emit_signal("pressed")
			await process_frame
	await frames(2)

func select(scene: Node, id: String) -> void:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	scene.get_node("%MapArea").Select(id)
	await frames(2)

func pane(scene: Node) -> Node:
	return scene.get_node("%ActionContent")

func label_text(root_node: Node, node_name: String) -> String:
	var n := root_node.find_child(node_name, true, false)
	return n.text if n != null else "<none>"

func lit_pips(scene: Node) -> int:
	var row := pane(scene).find_child("IntelPips", true, false)
	return row.get_children().filter(func(p): return p.get_meta("on")).size() if row != null else -1

func rival_name(scene: Node, rid: String) -> String:
	for l in scene.find_child("DebugRivalList", true, false).get_children():
		if l.name == "DebugRival_" + rid:
			return l.text.get_slice(":", 0)
	return ""

func mission_row(scene: Node, mission_name: String) -> Button:
	for b in pane(scene).find_children("*", "Button", true, false):
		if b.is_in_group("mission_row") and b.get_meta("mission") == mission_name:
			return b
	return null

func open_dialog(scene: Node, district: String, mission_name: String) -> Node:
	await select(scene, district)
	var row := mission_row(scene, mission_name)
	if row == null or row.disabled:
		return null
	row.emit_signal("pressed")
	await frames(2)
	return scene.find_child("MissionDialog", true, false)

func ui_texts(root_node: Node, out: Array) -> void:
	for c in root_node.get_children():
		if c.name == "DebugPanel":
			continue   # the one place that shows a rival goal (debug builds only, marked for removal)
		if c is Control:
			if c.tooltip_text != "":
				out.append(c.tooltip_text)
			if c is Label or c is Button or c is LinkButton:
				out.append(c.text)
			if c is LineEdit:
				out.append(c.text)
				out.append(c.placeholder_text)
		ui_texts(c, out)

func goal_words_in(texts: Array) -> Array:
	var hits := []
	for t in texts:
		if str(t) in ALLOWED or (str(t).begins_with("Control ") and str(t).ends_with("(territory)")):
			continue
		var low: String = str(t).to_lower()
		for g in GOALS:
			if low.contains(g):
				hits.append("%s in '%s'" % [g, t])
		if low.contains("goal"):
			hits.append("goal in '%s'" % t)
	return hits

func event_rows(scene: Node) -> Array:
	return scene.get_node("%EventsScreen").find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("event_row") and not b.is_queued_for_deletion())

func row_text(row: Node) -> String:
	return row.find_child("EventText", true, false).text

func guild_row_location(scene: Node, char_id: String) -> String:
	var row := scene.get_node("%GuildScreen").find_child("Row_" + char_id, true, false)
	return row.find_child("LocationLabel", true, false).text if row != null else "<no row>"

func _initialize() -> void:
	root.size = Vector2i(390, 844)   # a phone-sized screen so the UI has room

	var scene := await start_game(3, 10000, 7)
	var rp := scene.find_child("RivalDebug", true, false)
	rp.SetRivalsOn(false)
	var ids: Array = Array(rp.DebugRivalIds())
	var rid: String = ids[0]
	var rid2: String = ids[1]
	var rname := rival_name(scene, rid)
	var rname2 := rival_name(scene, rid2)
	var hq: String = rp.DebugHeadquartersOf(rid)
	var my_hq: String = rp.DebugHeadquartersOf("player")
	var ms := scene.get_node("%MapScreen")
	var toasts := scene.get_node("%EventToasts")

	# ---- EI-01: the action pane at each intel level, set with the DEBUG buttons (a rival's headquarters district) ----
	await select(scene, hq)
	var next_texts := {
		0: "Level 1: shows who controls the district",
		1: "Level 2: you get notices that a rival operation took place here",
		2: "Level 3: notices tell you what operation",
		3: "Level 4: notices tell you who ran it",
		4: "Level 5: you see rival holdings, characters and missions here",
		5: "Level 5 is the highest: everything here is known",
	}
	var notice_texts := {2: "Operation notices: level 2 (no details)", 3: "Operation notices: level 3 (what)", 4: "Operation notices: level 4 (what and who)"}
	for level in 6:
		scene.find_child("DebugIntel%d" % level, true, false).emit_signal("pressed")
		await frames(2)
		var p := pane(scene)
		var rivals_here := p.find_child("RivalsHere", true, false)
		var notices := p.find_child("NoticesLabel", true, false)
		var known := p.find_child("UnknownNote", true, false) == null
		var detail := "intel %d: pips lit %d, owner %s, notices '%s', next '%s', rivals section %s" % [level, lit_pips(scene), "shown" if known else "hidden", notices.text if notices else "-", label_text(p, "NextLevelLabel"), "yes" if rivals_here else "no"]
		var ok: bool = lit_pips(scene) == level and label_text(p, "NextLevelLabel") == next_texts[level]
		ok = ok and (known == (level >= 1))
		if level == 0:
			ok = ok and label_text(p, "UnknownNote") == UNKNOWN and notices == null and rivals_here == null and label_text(p, "ControlLabel") == "Unknown: need intel"
		elif level == 1:
			ok = ok and label_text(p, "ControlLabel").begins_with("Control ") and label_text(p, "RivalNote").begins_with("Held by %s" % rname) and notices == null and rivals_here == null
		elif level < 5:
			ok = ok and label_text(p, "ControlLabel").begins_with("Control ") and notices != null and notices.text == notice_texts[level] and rivals_here == null
		else:
			ok = ok and notices != null and notices.text.begins_with("Operation notices: level 5") and rivals_here != null
		check("EI-01", ok, detail)

	# ---- EI-02: the level 5 section lists the rival holdings, characters and running missions ----
	var hq_name := label_text(pane(scene), "NameLabel")
	var rh := pane(scene).find_child("RivalsHere", true, false)
	var hold_rows := rh.get_children().filter(func(c): return c.name.begins_with("RivalHolding_"))
	var char_rows := rh.get_children().filter(func(c): return c.name.begins_with("RivalCharacter_"))
	check("EI-02", label_text(rh, "RivalsHeading") == "Rivals here" and hold_rows.size() == 1 and hold_rows[0].find_child("HoldingKind", true, false).text == "Headquarters"
		and hold_rows[0].find_child("HoldingOwner", true, false).text == rname and hold_rows[0].find_child("GuildColour", true, false) != null,
		"rival holdings: %d row, '%s' of '%s', with the owner colour" % [hold_rows.size(), label_text(rh, "HoldingKind"), label_text(rh, "HoldingOwner")])
	var first_char: Node = char_rows[0] if char_rows.size() > 0 else null
	check("EI-02", char_rows.size() == 4 and first_char != null and first_char.find_child("Portrait", true, false) != null and first_char.find_child("CharacterName", true, false).text != ""
		and first_char.find_child("CharacterGuild", true, false).text == rname,
		"rival characters: %d rows, first '%s' / '%s' with a portrait" % [char_rows.size(), label_text(first_char, "CharacterName") if first_char else "?", label_text(first_char, "CharacterGuild") if first_char else "?"])
	check("EI-02", rh.find_child("NoRivalMissions", true, false) != null, "no rival mission running: '%s'" % label_text(rh, "NoRivalMissions"))
	check("EI-02", rp.DebugRivalRuns(rid, "patrol", hq, true), "the rival starts Patrol in its own district")
	await frames(2)
	rh = pane(scene).find_child("RivalsHere", true, false)
	var mission_rows := rh.get_children().filter(func(c): return c.name.begins_with("RivalMission_"))
	check("EI-02", mission_rows.size() == 1 and mission_rows[0].find_child("RivalMissionText", true, false).text.begins_with("Patrol · %s · until " % rname),
		"the pane follows without a tap: %s" % [mission_rows.map(func(r): return r.find_child("RivalMissionText", true, false).text)])
	check("EI-02", toasts.Queued == 0 and not toasts.Showing and scene.UnreadEvents() == 0, "nothing is raised when the mission STARTS (owner: notices at completion): toast none, unread %d" % scene.UnreadEvents())
	run_days(scene, 21)
	await frames()
	await dismiss_all(scene)
	toasts.Advance(10.0)
	var expected: Array = ["%s ran Patrol in %s." % [rname, hq_name]]   # the one completed above, with intel 5 there: one entry (nothing at the start)

	# ---- EI-03: one rival mission per intel level, the notice per level as toast and log entry (success), the failure message at any level ----
	# Another district than any headquarters, so nobody holds anything there.
	var dist := ""
	for d in ["market", "docks", "temple", "academy", "warehouse", "commons"]:
		if d != hq and d != my_hq and scene.get_node("%MapArea").Select(d):
			dist = d
			break
	await select(scene, dist)
	var dname := label_text(pane(scene), "NameLabel")
	var success_texts := {2: "A rival operation took place in %s." % dname, 3: "A rival ran Patrol in %s." % dname, 4: "%s ran Patrol in %s." % [rname, dname], 5: "%s ran Patrol in %s." % [rname, dname]}
	var failure_text := "The %s failed Patrol in %s." % [rname, dname]
	for level in 6:
		ms.DebugSetIntelLevel(dist, level)
		await frames(2)
		var before: int = toasts.ShownCount
		check("EI-03", rp.DebugRivalRuns(rid, "patrol", dist, true), "intel %d: the rival starts Patrol in %s" % [level, dname])
		run_days(scene, 21)
		await frames()
		var day: String = scene.DateText
		if level < 2:
			check("EI-03", toasts.ShownCount == before and not toasts.Showing, "intel %d: a successful rival operation raises no notice (no toast)" % level)
		else:
			expected.append(success_texts[level])
			check("EI-03", toasts.ShownCount == before + 1 and toasts.Showing and toasts.CurrentText == success_texts[level], "intel %d: toast '%s'" % [level, toasts.CurrentText])
		toasts.Advance(10.0)
		await dismiss_all(scene)
	# Failure: at intel 0 and at intel 3 one entry naming who and what, whatever the level; no outcome and no character in it.
	for level in [0, 3]:
		ms.DebugSetIntelLevel(dist, level)
		await frames(2)
		var before2: int = toasts.ShownCount
		check("EI-03", rp.DebugRivalRuns(rid, "patrol", dist, false), "intel %d: the rival starts Patrol with a forced failure" % level)
		run_days(scene, 21)
		await frames()
		expected.append(failure_text)
		check("EI-03", toasts.ShownCount == before2 + 1 and toasts.CurrentText == failure_text and toasts.Queued == 0, "intel %d: ONE toast, '%s'" % [level, toasts.CurrentText])
		toasts.Advance(10.0)
		await dismiss_all(scene)

	# ---- EI-04: the toast lasts 3 seconds and notices queue: two rivals finish on the same day ----
	ms.DebugSetIntelLevel(dist, 4)
	await frames(2)
	check("EI-04", rp.DebugRivalRuns(rid, "patrol", dist, true) and rp.DebugRivalRuns(rid2, "patrol", dist, true), "two rivals start Patrol in the same district on the same day")
	run_days(scene, 20)
	await frames()
	var done_date: String = scene.DateText
	var t1: String = toasts.CurrentText
	check("EI-04", toasts.Showing and toasts.Queued == 1 and t1.ends_with("ran Patrol in %s." % dname), "one toast shows ('%s'), one waits (queued %d)" % [t1, toasts.Queued])
	toasts.Advance(2.9)
	check("EI-04", toasts.Showing and toasts.CurrentText == t1 and toasts.Queued == 1, "after 2.9 s the same toast still shows")
	toasts.Advance(0.2)
	var t2: String = toasts.CurrentText
	check("EI-04", toasts.Showing and t2 != t1 and t2.ends_with("ran Patrol in %s." % dname) and toasts.Queued == 0 and cards_now(scene, "event_toast").size() == 1, "after 3 s the queued toast shows ('%s'), one panel on screen" % t2)
	toasts.Advance(3.1)
	check("EI-04", not toasts.Showing and toasts.Queued == 0 and cards_now(scene, "event_toast").is_empty(), "after another 3 s no toast is left")
	expected.append(t1)
	expected.append(t2)
	await dismiss_all(scene)

	# ---- EI-05: the Events tab: the badge counts the entries not yet seen; the list is newest first ----
	var badge: String = scene.EventsBadgeText()
	check("EI-05", scene.UnreadEvents() == expected.size() and badge == str(expected.size()) and expected.size() == 9,
		"badge '%s' on the Events tab for %d entries not yet seen" % [badge, scene.UnreadEvents()])
	scene.get_node("%EventsTab").button_pressed = true
	await frames(2)
	var rows := event_rows(scene)
	var texts: Array = rows.map(func(r): return row_text(r))
	var want: Array = expected.duplicate()
	want.reverse()
	check("EI-05", scene.get_node("%EventsScreen").visible and scene.UnreadEvents() == 0 and scene.EventsBadgeText() == "", "the Events screen shows and the badge is gone")
	check("EI-05", texts == want, "%d entries, newest first: first '%s', last '%s'" % [texts.size(), texts[0] if texts.size() > 0 else "-", texts[-1] if texts.size() > 0 else "-"])
	var date_ok: bool = rows.size() > 0 and rows[0].find_child("EventDate", true, false).text == done_date
	check("EI-05", date_ok, "each entry has the game date: newest '%s' (the day it finished '%s')" % [rows[0].find_child("EventDate", true, false).text if rows.size() > 0 else "-", done_date])
	# An entry added while the Events screen shows is read at once.
	check("EI-05", rp.DebugRivalRuns(rid, "patrol", dist, true), "a rival starts Patrol with the Events screen open")
	run_days(scene, 21)
	await frames(2)
	check("EI-05", scene.UnreadEvents() == 0 and scene.EventsBadgeText() == "" and event_rows(scene).size() == texts.size() + 1, "a notice that arrives while the list shows is listed at once and not counted unread (%d entries)" % event_rows(scene).size())
	toasts.Advance(10.0)

	# ---- EI-06: tapping an entry selects and centres its district on the map ----
	scene.get_node("%MapTab").button_pressed = true
	await frames(2)
	await select(scene, hq)   # another district selected first
	scene.get_node("%EventsTab").button_pressed = true
	await frames(2)
	var tap_row: Button = event_rows(scene)[0]
	check("EI-06", tap_row.get_meta("district") == dist, "the newest entry is about '%s'" % tap_row.get_meta("district"))
	tap_row.emit_signal("pressed")
	await frames(3)
	var view := scene.get_node("%MapArea")
	var d_label: Vector2 = view.DistrictLabelLocal(dist)
	var center_ok: bool = d_label.distance_to(view.size / 2.0) < 30.0
	check("EI-06", scene.get_node("%MapScreen").visible and not scene.get_node("%EventsScreen").visible and view.SelectedId == dist and label_text(pane(scene), "NameLabel") == dname,
		"the map shows with '%s' selected and its pane open" % label_text(pane(scene), "NameLabel"))
	check("EI-06", center_ok, "the district label is at %s, the view centre is %s" % [d_label, view.size / 2.0])

	# ---- EI-07: a loss notice (a rival destroys the player's Safehouse) is a toast and a log entry as well as the loss card ----
	ms.DebugAddHolding("Safehouse", my_hq)
	await frames()
	toasts.Advance(10.0)
	var shown_before: int = toasts.ShownCount
	check("EI-07", rp.DebugRivalAttacks(rid2, "root_out_enemy_holding", "player", my_hq, "Safehouse"), "a rival starts Root Out Enemy Holding on the player's Safehouse")
	run_days(scene, 31)
	await frames()
	await select(scene, my_hq)
	var my_hq_name := label_text(pane(scene), "NameLabel")
	var loss_text := "The %s destroyed your Safehouse in %s." % [rname2, my_hq_name]
	var found_loss := false
	scene.ShowScreen(4)   # the list is built when the Events screen is shown
	await frames(2)
	for r in event_rows(scene):
		if row_text(r) == loss_text:
			found_loss = true
	check("EI-07", toasts.ShownCount > shown_before and found_loss and cards_now(scene, "loss_toast").size() == 1,
		"toast count %d -> %d, log entry '%s' %s, the loss card shows too" % [shown_before, toasts.ShownCount, loss_text, "listed" if found_loss else "MISSING"])
	scene.ShowScreen(0)
	await dismiss_all(scene)
	toasts.Advance(10.0)

	# ---- EI-08: the Call in Hit picker at intel 4 (locked) and 5 (the rival characters in the district) ----
	rp.DebugGrantSkill("player", "Combat: Ranged Weapons", 2)
	rp.DebugGrantSkill("player", "Combat: Melee Weapons", 2)
	await frames()
	ms.DebugSetIntelLevel(hq, 4)
	await select(scene, hq)
	var hit := mission_row(scene, "Call in Hit")
	var root_out := mission_row(scene, "Root Out Enemy Holding")
	check("EI-08", hit != null and hit.disabled and hit.find_child("MissionReason", true, false).text == "Need intel 5 here" and root_out != null and root_out.disabled and root_out.find_child("MissionReason", true, false).text == "Need intel 5 here",
		"intel 4: Call in Hit '%s' and Root Out '%s' are locked" % [hit.find_child("MissionReason", true, false).text if hit else "?", root_out.find_child("MissionReason", true, false).text if root_out else "?"])
	ms.DebugSetIntelLevel(hq, 5)
	await frames(2)
	var dlg := await open_dialog(scene, hq, "Call in Hit")
	var trows: Array = dlg.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("target_row")) if dlg != null else []
	var names_here: Array = []
	var cr: Array = pane(scene).find_child("RivalsHere", true, false).get_children().filter(func(c): return c.name.begins_with("RivalCharacter_"))
	for c in cr:
		names_here.append(c.find_child("CharacterName", true, false).text)
	var same_names := trows.size() == names_here.size() and trows.all(func(r): return names_here.has(r.find_child("TargetName", true, false).text))
	# The rival's characters that ran Patrol in another district earlier have MOVED there (owner: they stay until the next mission): fewer than 4 are at home now.
	check("EI-08", dlg != null and trows.size() == names_here.size() and trows.size() > 0 and trows.size() < 4 and same_names,
		"intel 5: the picker lists %d enemy characters in the district (the rest of its 4 are away on earlier missions), the same as the pane's 'Rivals here'" % trows.size())
	dlg.find_child("CancelButton", true, false).emit_signal("pressed")
	await frames(2)

	# ---- EI-09: no rival goal in any UI text, with the pane at level 5, the Events list and a toast ----
	run_days(scene, 1)
	var all_texts := []
	scene.get_node("%MapTab").button_pressed = true
	await frames(2)
	ui_texts(scene, all_texts)
	scene.get_node("%EventsTab").button_pressed = true
	await frames(2)
	ui_texts(scene, all_texts)
	check("EI-09", goal_words_in(all_texts).is_empty(), "no goal word in the %d UI texts (map at intel 5, Events list)" % all_texts.size())
	var guild_texts := []
	scene.ShowScreen(1)
	await frames(2)
	ui_texts(scene.get_node("%GuildScreen"), guild_texts)
	check("EI-09", goal_words_in(guild_texts).is_empty(), "no goal word on the Guild screen (%d texts)" % guild_texts.size())

	# ---- EI-10 and EI-11: new game, characters start in the headquarters district; a mission moves them; the dialog shows where they are ----
	scene = await start_game(3, 10000, 11)
	rp = scene.find_child("RivalDebug", true, false)
	rp.SetRivalsOn(false)
	my_hq = rp.DebugHeadquartersOf("player")
	await select(scene, my_hq)
	var home_name := label_text(pane(scene), "NameLabel")
	scene.ShowScreen(1)
	await frames(2)
	var char_ids: Array = scene.get_node("%GuildScreen").find_children("Row_*", "PanelContainer", true, false).map(func(r): return str(r.name).substr(4))
	var homes: Array = char_ids.map(func(c): return guild_row_location(scene, c))
	check("EI-10", char_ids.size() == 4 and homes.all(func(h): return h == "In " + home_name), "4 characters, all '%s' at the start (the headquarters district) on the Guild screen" % [homes[0] if homes.size() > 0 else "?"])
	scene.ShowScreen(0)
	var other := "market" if my_hq != "market" else "docks"
	await select(scene, other)
	var other_name := label_text(pane(scene), "NameLabel")
	dlg = await open_dialog(scene, other, "Patrol")
	var dlg_rows: Array = dlg.find_children("Row_*", "Button", true, false).filter(func(b): return b.is_in_group("character_row")) if dlg != null else []
	var dlg_locs: Array = dlg_rows.map(func(r): return r.find_child("LocationLabel", true, false).text)
	check("EI-11", dlg != null and dlg_rows.size() == 4 and dlg_locs.all(func(t): return t == "In " + home_name), "the mission dialog shows each character's district: %s" % [dlg_locs])
	dlg_rows[0].button_pressed = true
	await frames(2)
	var sent_id: String = str(dlg_rows[0].get_meta("character"))
	dlg.find_child("StartButton", true, false).emit_signal("pressed")
	await frames(2)
	scene.ShowScreen(1)
	await frames(2)
	var sent_loc := guild_row_location(scene, sent_id)
	var rest_ok: bool = char_ids.filter(func(c): return c != sent_id).all(func(c): return guild_row_location(scene, c) == "In " + home_name)
	check("EI-10", sent_loc == "In %s · Patrol" % other_name and rest_ok, "the character sent on Patrol is '%s' at once, the other three stay '%s'" % [sent_loc, "In " + home_name])
	scene.ShowScreen(0)
	run_days(scene, 21)
	await frames()
	await dismiss_all(scene)
	scene.ShowScreen(1)
	await frames(2)
	check("EI-10", guild_row_location(scene, sent_id) == "In " + other_name, "after the mission the character stays there: '%s' (no mission name)" % guild_row_location(scene, sent_id))
	scene.ShowScreen(0)
	var mdlg := await open_dialog(scene, my_hq, "Patrol")
	var mrows: Array = mdlg.find_children("Row_*", "Button", true, false).filter(func(b): return b.is_in_group("character_row")) if mdlg != null else []
	var moved_ok := false
	for r in mrows:
		if str(r.get_meta("character")) == sent_id:
			moved_ok = r.find_child("LocationLabel", true, false).text == "In " + other_name
	check("EI-11", moved_ok, "the dialog now shows the moved character in '%s'" % other_name)
	mdlg.find_child("CancelButton", true, false).emit_signal("pressed")
	await frames(2)

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
