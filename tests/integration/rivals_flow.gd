# Integration check: the rivals in the running game (cases RV-01..RV-14), card "Rival debug view, month-end income card and simulation check".
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/rivals_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case. Godot prints SCRIPT ERROR / ERROR lines on any
# error in the game code: the run must have none ("finishes without errors" is checked by grepping the output, see docs/integration-tests/rival-ai.md).
# Uses the REAL flow: title scene -> New Game -> settings screen (enemy guilds, gold, seed typed through the screen's own methods) -> Start.
# Time is advanced with Main.AdvanceClock (what Main._Process calls, plus finishing the rivals' planning), no real time leaks into the game clock.
# Owner statements asserted (2026-12-30, docs/features/rival-ai.md): rivals have a goal that is "not revealed to the player"; a lost
# district shows only what intel allows; the player still loses (dissolved popover). Everything else is chosen behaviour, see rival-ai.md.
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const MESSAGE := "You no longer have any more characters and your guild is dissolved."
const GOALS := ["territory", "domination", "income", "influence"]
var failures := 0
var district_ids := []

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
	current_scene.find_child("DebugToggle", true, false).button_pressed = true   # open the DEBUG panel as a tester would
	current_scene.SetAutoPause(false)   # this script fast-forwards months with cards left up; auto pause has its own script (auto_pause.gd)
	await frames()
	return current_scene

# 1 January 1312 is day 0; months and the missing leap years as in GameDate.
func day_number(text: String) -> int:
	var parts := text.split(" ")
	var lengths := [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
	var names := ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"]
	var m: int = names.find(parts[1])
	var d := int(parts[0]) - 1
	for i in m:
		d += lengths[i]
	return d + (int(parts[2]) - 1312) * 365

func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(2)   # the top speed: 2 game days per real second
	for i in days / 2:
		scene.AdvanceClock(1.0)
	if days % 2 == 1:
		scene.AdvanceClock(0.5)
	scene.SetSpeed(0)

func rival_blocks(scene: Node) -> Array:
	return scene.find_child("DebugRivalList", true, false).get_children().filter(func(c): return c.name.begins_with("DebugRival_") and not c.is_queued_for_deletion())

func block_texts(scene: Node) -> Array:
	return rival_blocks(scene).map(func(l): return l.text)

# The number in "missions (N)" / "districts held (N)" / "characters (N)" of a rival block.
func count_of(block: String, what: String) -> int:
	return int(block.get_slice(what + " (", 1).get_slice(")", 0))

# Every text a player could read: label, button, line edit and rich text content, placeholders and tooltips of every Control under the
# scene, EXCEPT the DEBUG panel (debug builds only, marked for removal), which is the one place that shows a rival goal.
func ui_texts(root_node: Node, out: Array, skip_debug: bool = true) -> void:
	for c in root_node.get_children():
		if skip_debug and c.name == "DebugPanel":
			continue
		if c is Control:
			if c.tooltip_text != "":
				out.append(c.tooltip_text)
			if c is Label or c is Button or c is LinkButton:
				out.append(c.text)
			if c is LineEdit:
				out.append(c.text)
				out.append(c.placeholder_text)
			if c is RichTextLabel:
				out.append(c.get_parsed_text())
			if c is OptionButton:
				for i in c.item_count:
					out.append(c.get_item_text(i))
		ui_texts(c, out, skip_debug)

# Existing player-facing sentences that use an ordinary word that is also a goal name (they say nothing about any rival).
const ALLOWED := ["Refreshes next month. Three candidates each month, plus more from territory you control."]

func goal_words_in(texts: Array) -> Array:
	var hits := []
	for t in texts:
		if str(t) in ALLOWED or (str(t).begins_with("Control ") and str(t).ends_with("(territory)")):
			continue   # the control bar of a district: "Control 60  (territory)" is the player's own rule text
		var low: String = str(t).to_lower()
		for g in GOALS:
			if low.contains(g):
				hits.append("%s in '%s'" % [g, t])
		if low.contains("goal"):
			hits.append("goal in '%s'" % t)
	return hits

func select(scene: Node, id: String) -> void:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	scene.get_node("%MapArea").Select(id)
	await process_frame

func cards_now(scene: Node, group: String) -> Array:
	return scene.get_tree().get_nodes_in_group(group).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func _initialize() -> void:
	root.size = Vector2i(360, 640)   # a phone-sized screen
	for d in JSON.parse_string(FileAccess.get_file_as_string("res://data/maps/tor_caelis.json"))["districts"]:
		district_ids.append(d["id"])

	# RV-01: a New Game with 3 rivals: the DEBUG panel lists each rival with goal, gold, characters, districts held and missions.
	var scene := await start_game(3, 10000, 7)
	var panel := scene.find_child("RivalDebug", true, false)
	var blocks := block_texts(scene)
	var ok := blocks.size() == 3
	for b in blocks:
		var has_goal := false
		for g in ["Territory", "Domination", "Income", "Influence"]:
			if (": goal " + g + ",") in b:
				has_goal = true
		ok = ok and has_goal and "gold 10,000" in b and count_of(b, "characters") == 4 and count_of(b, "districts held") == 1 and count_of(b, "missions") == 0
	check("RV-01", panel != null and ok, "%d rival blocks: %s" % [blocks.size(), blocks.map(func(b): return b.get_slice("\n", 0))])

	# RV-02: the rivals start playing on day 1: every rival has missions running and the characters are busy.
	run_days(scene, 1)
	await frames()
	blocks = block_texts(scene)
	ok = true
	for b in blocks:
		ok = ok and count_of(b, "missions") >= 1 and b.count("(Busy)") == 4
	check("RV-02", ok, "after one day: %s" % [blocks.map(func(b): return "%d missions, %d busy" % [count_of(b, "missions"), b.count("(Busy)")])])

	# RV-03: the DEBUG controls exist: rivals toggle (default on), fast-forward with a days box.
	var toggle: Button = scene.find_child("DebugRivalsToggle", true, false)
	check("RV-03", toggle != null and toggle.button_pressed and "ON" in toggle.text and scene.find_child("DebugFastForward", true, false) != null and scene.find_child("DebugFastForwardDays", true, false) != null,
		"toggle '%s' pressed=%s, fast-forward button and days box present" % [toggle.text if toggle else "", toggle.button_pressed if toggle else false])

	# RV-04: no goal anywhere in the UI text, tooltips included (map, action pane with districts open, Guild, Hires, Holdings, cards, status bar),
	# while the DEBUG panel does show them (so the scan is not blind).
	var texts := []
	for id in ["market", "docks", "pearl"]:
		await select(scene, id)
		ui_texts(scene, texts)
	for i in 4:
		scene.ShowScreen(i)
		await frames()
		ui_texts(scene, texts)
	scene.ShowScreen(0)
	var debug_texts := []
	ui_texts(scene.find_child("DebugPanel", true, false), debug_texts, false)
	var in_debug := goal_words_in(debug_texts)
	var hits := goal_words_in(texts)
	check("RV-04", texts.size() > 60 and hits.is_empty() and in_debug.size() >= 3, "%d texts scanned outside the DEBUG panel, goal words found: %s; inside the DEBUG panel: %d" % [texts.size(), hits, in_debug.size()])

	# RV-05: 200 days at 2x (the top speed) with 3 rivals: no error, no game over, the date is 200 days later, rivals still play.
	var start_day := day_number(scene.DateText)
	var t0 := Time.get_ticks_usec()
	run_days(scene, 200)
	var took := (Time.get_ticks_usec() - t0) / 1000.0
	await frames()
	blocks = block_texts(scene)
	var chars := 0
	var missions := 0
	var held := 0
	for b in blocks:
		chars += count_of(b, "characters")
		missions += count_of(b, "missions")
		held += count_of(b, "districts held")
	check("RV-05", day_number(scene.DateText) - start_day == 200 and not scene.GameOver and scene.get_node("%TimeControls").SpeedValue == 0,
		"200 days at 2x in %.0f ms (headless), date '%s', game over %s" % [took, scene.DateText, scene.GameOver])
	check("RV-05", blocks.size() == 3 and chars > 0 and missions > 0, "rivals after 200 days: %d characters, %d missions running, %d districts held between them" % [chars, missions, held])

	# RV-06: still no goal in any UI text after 200 days (month-end cards, toasts, every screen).
	texts = []
	ui_texts(scene, texts)
	for i in 4:
		scene.ShowScreen(i)
		await frames()
		ui_texts(scene, texts)
	scene.ShowScreen(0)
	hits = goal_words_in(texts)
	check("RV-06", hits.is_empty() and cards_now(scene, "month_end_toast").size() + scene.get_node("%ResultToasts").QueuedMonthCardCount() >= 1, "%d texts scanned after 200 days, goal words: %s" % [texts.size(), hits])

	# RV-07: the month-end card lists each held district with its amount; with many districts the list scrolls (4 lines high) and the card
	# still fits a 360 px wide phone: its minimum width (what the layout needs) is under 360 minus the 2 x 6 px margins.
	var card: Control = cards_now(scene, "month_end_toast")[0]
	var lines := card.find_child("RewardList", true, false).get_children()
	var scroll: ScrollContainer = card.find_child("RewardScroll", true, false)
	check("RV-07", scroll != null and lines.size() >= 1 and card.get_combined_minimum_size().x <= 348.0,
		"%d district line(s) %s, card minimum size %s" % [lines.size(), lines.map(func(l): return l.text), card.get_combined_minimum_size()])

	# RV-08: the rivals toggle: off, no new missions (running ones finish, so after 40 days none is left); on again, they play on the next day.
	scene = await start_game(3, 10000, 11)
	toggle = scene.find_child("DebugRivalsToggle", true, false)
	run_days(scene, 1)
	toggle.button_pressed = false   # emits "toggled": the planner is switched off
	run_days(scene, 40)
	await frames()
	blocks = block_texts(scene)
	var none := blocks.all(func(b): return count_of(b, "missions") == 0)
	check("RV-08", none and "OFF" in toggle.text, "rivals off for 40 days: missions %s, toggle '%s'" % [blocks.map(func(b): return count_of(b, "missions")), toggle.text])
	toggle.button_pressed = true
	run_days(scene, 1)
	await frames()
	blocks = block_texts(scene)
	var again := blocks.any(func(b): return count_of(b, "missions") >= 1)
	check("RV-08", again and "ON" in toggle.text, "rivals on again: missions %s" % [blocks.map(func(b): return count_of(b, "missions"))])

	# RV-09: fast-forward 30 days at max speed: the date moves exactly 30 days, the speed before (paused) comes back, frames are not blocked.
	var d0 := day_number(scene.DateText)
	scene.find_child("DebugFastForwardDays", true, false).text = "30"
	scene.find_child("DebugFastForward", true, false).emit_signal("pressed")
	var fast_speed: int = scene.get_node("%TimeControls").SpeedValue
	var n_frames := 0
	while n_frames < 600 and not "done" in scene.find_child("DebugFastForwardStatus", true, false).text:
		await process_frame
		n_frames += 1
	var moved := day_number(scene.DateText) - d0
	check("RV-09", fast_speed == 2 and moved == 30 and scene.get_node("%TimeControls").SpeedValue == 0 and n_frames < 600,
		"speed while running %d (max 2), date moved %d days over %d frames, status '%s', speed after %d" % [fast_speed, moved, n_frames, scene.find_child("DebugFastForwardStatus", true, false).text, scene.get_node("%TimeControls").SpeedValue])

	# RV-09b (changed 2027-01-02, card "payout by district"): the player takes 12 districts and holds the Docks; only the Headquarters and the Docks pay gold
	# now, so the month-end card lists exactly those two income lines, stays compact (a box two lines high).
	scene = await start_game(3, 10000, 62)
	var taken := 0
	for id in district_ids:
		if taken < 12 and id != "docks":
			await select(scene, id)
			scene.find_child("RivalDebug", true, false).DebugPlayerTakes(id)
			taken += 1
	run_days(scene, 31)
	await frames()
	var big: Control = cards_now(scene, "month_end_toast")[0]
	var big_lines := big.find_child("RewardList", true, false).get_children()
	var big_scroll: ScrollContainer = big.find_child("RewardScroll", true, false)
	var shown_amounts := big_lines.map(func(l): return l.text)
	var bar := big_scroll.get_v_scroll_bar()
	check("RV-09", shown_amounts.size() == 2 and shown_amounts.has("Docks: +30 gold") and shown_amounts.has("Headquarters: +80 gold") and big.get_combined_minimum_size().x <= 348.0 and big.get_combined_minimum_size().y <= 320.0 and big_scroll.custom_minimum_size.y == 48.0,
		"%d income lines %s, scroll box %s (size %s, two lines of 24 px: the box is sized to its lines, no empty space), card minimum %s" % [big_lines.size(), shown_amounts, big_scroll.custom_minimum_size.y, big_scroll.size, big.get_combined_minimum_size()])

	# RV-10: what the map shows when a rival takes districts (cards: owner statement "to know who holds a district the player needs intel there").
	scene = await start_game(3, 10000, 62)
	var map: Control = scene.get_node("%MapArea")
	var ms: Control = scene.get_node("%MapScreen")
	var hq := ""
	for id in district_ids:
		if map.DisplayIsHeadquarters(id):
			hq = id
	check("RV-10", hq != "" and map.DisplayOwnerOf(hq) == "You", "headquarters %s drawn as '%s'" % [hq, map.DisplayOwnerOf(hq)])
	# A neutral district with intel: its snapshot says Neutral. A rival then takes it. Until the next day's refresh the map still shows the
	# last known information (Neutral): it DIVERGES from the true holder. After the day it shows the truth (intel gives a daily picture).
	var target := ""
	for id in district_ids:
		ms.DebugSetIntel(id)
	await frames()
	for id in district_ids:
		if target == "" and map.DisplayOwnerOf(id) == "Neutral" and id != hq:
			target = id
	await select(scene, target)
	panel = scene.find_child("RivalDebug", true, false)
	panel.DebugRivalTakes(target)
	await frames()
	check("RV-10", target != "" and map.DisplayOwnerOf(target) == "Neutral", "%s: a rival took it, the map still shows the last known '%s' (not yet refreshed)" % [target, map.DisplayOwnerOf(target)])
	run_days(scene, 1)
	await frames()
	check("RV-10", map.DisplayOwnerOf(target) == "Rival", "after the next day the map shows '%s'" % map.DisplayOwnerOf(target))

	# RV-11: the player's own district taken by a rival: at once Unknown without intel there (no day passes), the panel says so.
	scene = await start_game(3, 10000, 62)
	map = scene.get_node("%MapArea")
	ms = scene.get_node("%MapScreen")
	hq = ""
	for id in district_ids:
		if map.DisplayIsHeadquarters(id):
			hq = id
	await select(scene, hq)
	panel = scene.find_child("RivalDebug", true, false)
	panel.DebugRivalTakes(hq)
	await frames()
	var pane: Node = scene.get_node("%ActionContent")
	check("RV-11", map.DisplayOwnerOf(hq) == "Unknown" and pane.find_child("UnknownNote", true, false) != null and map.DisplayIsHeadquarters(hq),
		"headquarters %s after a rival took it, no intel: drawn '%s', panel shows the unknown note %s (still marked as the headquarters)" % [hq, map.DisplayOwnerOf(hq), pane.find_child("UnknownNote", true, false) != null])
	# With intel there the player sees who holds it now.
	ms.DebugSetIntel(hq)
	await frames()
	check("RV-11", map.DisplayOwnerOf(hq) == "Rival", "with intel 1 the map shows '%s'" % map.DisplayOwnerOf(hq))

	# RV-12: the player can still lose characters and see the dissolved popover while rivals play: one character, no gold, month end.
	scene = await start_game(3, 10000, 5)
	scene.ShowScreen(2)
	await frames()
	var hires: Control = scene.get_node("%HiresScreen")
	hires.find_child("DebugRosterOne", true, false).emit_signal("pressed")
	await frames()
	hires.find_child("DebugGoldInput", true, false).text = "0"
	hires.find_child("DebugGoldSet", true, false).emit_signal("pressed")
	await frames()
	scene.get_node("%MapScreen").DebugLoseHeadquarters()   # the Headquarters income (80 a month) would pay the lone character
	run_days(scene, 31)
	await frames()
	check("RV-12", scene.GameOver and scene.DateText == "1 February 1312" and scene.get_node_or_null("DissolvedPopover") == null, "date '%s', game over %s, popover waits behind the month-end card" % [scene.DateText, scene.GameOver])
	cards_now(scene, "month_end_toast")[0].find_child("DismissButton", true, false).emit_signal("pressed")
	await frames()
	var pop := scene.get_node_or_null("DissolvedPopover")
	check("RV-12", pop != null and pop.find_child("MessageLabel", true, false).text == MESSAGE, "popover text: '%s'" % (pop.find_child("MessageLabel", true, false).text if pop else ""))
	# The rivals' panel still reads fine after game over.
	check("RV-12", block_texts(scene).size() == 3, "the DEBUG rival list still has %d blocks" % block_texts(scene).size())

	# RV-13: New Game with 1 rival and with 5 rivals works; 120 days run; 5 rivals have 4 characters each at the start.
	for n in [1, 5]:
		scene = await start_game(n, 1240, 100 + n)
		blocks = block_texts(scene)
		var start_ok: bool = blocks.size() == n and blocks.all(func(b): return count_of(b, "characters") == 4 and count_of(b, "districts held") == 1)
		run_days(scene, 120)
		await frames()
		blocks = block_texts(scene)
		check("RV-13", start_ok and blocks.size() == n, "%d rival(s): blocks at start ok %s, after 120 days: %s, game over %s" % [n, start_ok, blocks.map(func(b): return "%d chars %d missions" % [count_of(b, "characters"), count_of(b, "missions")]), scene.GameOver])

	# RV-14: the legacy start (scene run without New Game) is not part of this card; the title still opens.
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	check("RV-14", current_scene.find_child("NewGameButton", true, false) != null, "title scene opens after the games")

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
