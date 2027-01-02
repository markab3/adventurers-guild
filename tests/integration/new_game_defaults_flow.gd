# Integration check: a default New Game (2 characters, 160 gold, no roles) played through its first month and its first
# mission, as a player sees it (cases NDF-01..NDF-07, docs/integration-tests/new-game.md, pass 2027-01-02 #1).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/new_game_defaults_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Asserts, from docs/features/new-game.md (owner 2027-01-01: "Default to 2 starting characters - one still has gather info and 160
# starting gold."), docs/features/guild-finances.md (wages 20 a level 1 character, Headquarters +80) and
# docs/features/character-progression.md / mission-resolution.md (REQ-059..REQ-062: XP shared and rounded up, 20 gold level-up fee),
# all on a GENERATED world (DebugNewGame), not the legacy MOCK roster the older scripts use:
#   NDF-01 10 seeds: status bar GOLD 160 and (-40), Guild header "2 agents, 40 gold per month", 2 Guild rows with no role word,
#          3 Hires cards, one Holdings row (Headquarters)
#   NDF-02 the same 10 seeds: at least one of the 2 characters meets Gather Intel (its mission dialog row lists Gather Information)
#   NDF-03 first month end (rivals off): nobody is dropped, gold after = 160 - 40 + 80 + the reward lines of the card, and the card
#          shows the same numbers as the status bar
#   NDF-04 Gather Intel with the capable character alone, forced success: the result card lists "<name> +1 XP" (1 point, 1 character)
#   NDF-05 the Guild row then shows level 2 and a level-up arrow, XP "0 of 2" (1 point, exactly one level)
#   NDF-06 the level-up screen shows the fee, Save takes exactly 20 gold (gold before - 20), the arrow goes
#   NDF-07 both characters on Gather Intel (team of 2, forced success): each share is +0.5 XP
# Forced rolls use the DEBUG controls (debug builds only). Headless uses the dummy renderer: nodes, text and state are real.
extends SceneTree

const ROLE_WORDS := ["Pickpocket", "Burglar", "Strong-arm", "Strong arm", "Lookout", "Fence", "Enforcer"]
const SEEDS := [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]

var failures := 0
var district_names := {}

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames() -> void:
	for i in 3:
		await process_frame

func sc() -> Node:
	return current_scene

func num(s: String) -> int:
	return int(s.replace(",", "").replace("(", "").replace(")", "").replace("-", "").replace("GOLD ", ""))

func new_game(seed: int) -> void:
	sc().get_node("%MapScreen").DebugNewGame(seed)
	await frames()
	sc().SetAutoPause(false)
	var t: Button = sc().find_child("DebugRivalsToggle", true, false)
	if t != null:
		t.button_pressed = false
	await frames()

func tap(pos: Vector2) -> void:
	for pressed in [true, false]:
		var e := InputEventMouseButton.new()
		e.button_index = MOUSE_BUTTON_LEFT
		e.pressed = pressed
		e.position = pos
		e.global_position = pos
		root.push_input(e)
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
	await process_frame

func show_tab(tab: String) -> void:
	sc().get_node("%MapTab").button_pressed = true
	await frames()
	sc().get_node(tab).button_pressed = true
	await frames()

func texts(n: Node) -> Array:
	return n.find_children("*", "Label", true, false).map(func(l): return l.text)

func gold() -> int:
	return num(sc().get_node("%GoldLabel").text)

func run_days(days: int) -> void:
	sc().SetSpeed(1)
	for i in days:
		sc().AdvanceClock(1.0)
	sc().SetSpeed(0)

func groups(names: Array) -> Array:
	var out := []
	for g in names:
		out += sc().get_tree().get_nodes_in_group(g).filter(func(c): return sc().is_ancestor_of(c) and not c.is_queued_for_deletion())
	return out

func dismiss_all() -> void:
	for round in 20:
		var shown := groups(["result_toast", "month_end_toast", "loss_toast"])
		if shown.is_empty():
			break
		for c in shown:
			c.find_child("DismissButton", true, false).emit_signal("pressed")
		await process_frame
	await process_frame

func hq_id() -> String:
	await show_tab("%HoldingsTab")
	var labels: Array = texts(sc().get_node("%HoldingsScreen"))
	var i := labels.find("HEADQUARTERS")
	var name: String = labels[i + 1] if i >= 0 and i + 1 < labels.size() else "?"
	return district_names.get(name, "")

func guild_rows() -> Array:
	return sc().get_node("%GuildScreen").find_children("Row_*", "PanelContainer", true, false)

func role_hits(ts: Array) -> Array:
	var hits := []
	for t in ts:
		for w in ROLE_WORDS:
			var re := RegEx.new()
			re.compile("(?i)(^|[^A-Za-z])" + w + "($|[^A-Za-z])")
			if re.search(t) != null:
				hits.append("'%s' in '%s'" % [w, t])
	return hits

func dlg() -> Control:
	return sc().find_child("MissionDialog", true, false)

# Opens Gather Intel in the district; returns the ids of the dialog rows a player can pick (enabled buttons).
func gather_rows(district: String) -> Array:
	await show_tab("%MapTab")
	sc().get_node("%MapScreen").OpenMissionDialog("Gather Intel", district)
	await frames()
	var ids := []
	if dlg() == null:
		return ids
	# Every character can be picked (as an extra); the capable one is the row that lists Gather Information.
	for r in dlg().find_children("Row_*", "", true, false):
		if texts(r).any(func(t): return String(t).begins_with("Gather Information")):
			ids.append(String(r.name).trim_prefix("Row_"))
	return ids

func close_dialog() -> void:
	if dlg() != null:
		var c = dlg().find_child("CancelButton", true, false)
		if c == null:
			c = dlg().find_child("CloseButton", true, false)
		if c != null:
			c.emit_signal("pressed")
	await frames()

# Starts Gather Intel with the given character ids, forced to succeed; returns the lines of the one result card.
func play_gather(district: String, ids: Array) -> Array:
	sc().get_node("%MapScreen").DebugForceChance(100)
	sc().get_node("%MapScreen").OpenMissionDialog("Gather Intel", district)
	await frames()
	for id in ids:
		dlg().find_child("Row_" + id, true, false).button_pressed = true   # the row is a toggle; the headless window is not phone sized, so no real taps
		await process_frame
	var start: Button = dlg().find_child("StartButton", true, false)
	if start.disabled:
		return ["<Start disabled>"]
	start.emit_signal("pressed")
	await process_frame
	for d in 40:
		run_days(1)
		await process_frame
		if not groups(["result_toast"]).is_empty():
			break
	await frames()
	var cs := groups(["result_toast"])
	var out: Array = texts(cs[0]) if cs.size() == 1 else ["<%d cards>" % cs.size()]
	await dismiss_all()
	return out

func _initialize() -> void:
	root.size = Vector2i(390, 844)
	var json := JSON.new()
	json.parse(FileAccess.get_file_as_string("res://data/maps/tor_caelis.json"))
	for d in json.data["districts"]:
		district_names[d["name"]] = d["id"]
	change_scene_to_file("res://scenes/main.tscn")
	await frames()

	# ---- NDF-01 / NDF-02 over 10 seeds
	var bad1 := []
	var bad2 := []
	var capable_seed := -1
	for seed in SEEDS:
		await new_game(seed)
		var status_ok: bool = sc().get_node("%GoldLabel").text == "GOLD 160" and sc().get_node("%WagesLabel").text.contains("40")
		await show_tab("%GuildTab")
		var rows := guild_rows()
		var header := texts(sc().get_node("%GuildScreen"))
		var head_ok := header.has("2 agents, 40 gold per month")
		var roles := role_hits(texts(sc().get_node("%GuildScreen")))
		await show_tab("%HiresTab")
		var hires: Array = sc().get_node("%HiresScreen").find_children("Hire_*", "PanelContainer", true, false)
		await show_tab("%HoldingsTab")
		var hold: Array = texts(sc().get_node("%HoldingsScreen"))
		var hold_ok := hold.has("HEADQUARTERS")
		if not (status_ok and rows.size() == 2 and head_ok and roles.is_empty() and hires.size() == 3 and hold_ok):
			bad1.append("seed %d: gold '%s' wages '%s', rows %d, header ok %s, roles %s, hires %d, HQ %s" % [seed, sc().get_node("%GoldLabel").text, sc().get_node("%WagesLabel").text, rows.size(), head_ok, roles, hires.size(), hold_ok])
		var hq := await hq_id()
		var ids := await gather_rows(hq)
		await close_dialog()
		if ids.is_empty():
			bad2.append("seed %d (HQ '%s'): no enabled row" % [seed, hq])
		elif capable_seed < 0:
			capable_seed = seed
	check("NDF-01", bad1.is_empty(), "10 seeds, GOLD 160, (-40), 2 agents / 40 gold a month, no role word, 3 hires, Headquarters row%s" % ("" if bad1.is_empty() else ": " + str(bad1)))
	check("NDF-02", bad2.is_empty(), "10 seeds: at least one of the 2 starting characters can start Gather Intel%s" % ("" if bad2.is_empty() else ": " + str(bad2)))
	if capable_seed < 0:
		quit(1)
		return

	# ---- NDF-03: first month end on a fresh game, rivals off (so a rival move cannot change the district rewards)
	await new_game(capable_seed)
	var g0 := gold()
	run_days(31)
	await frames()
	var cards := groups(["month_end_toast"])
	var ctexts: Array = texts(cards[0]) if cards.size() == 1 else []
	var reward := 0
	var re := RegEx.new()
	re.compile(": \\+(\\d+) gold")
	var before_after := ""
	for t in ctexts:
		var m := re.search(t)
		if m != null:
			reward += int(m.get_string(1))
		if String(t).begins_with("Gold before: "):
			before_after = t
	# HQ line is one of the reward lines (Headquarters: +80 gold), so wages are the only deduction.
	var want := 160 - 40 + reward
	check("NDF-03", cards.size() == 1 and gold() == want and before_after == "Gold before: 160, after: %d" % want and not ctexts.any(func(t): return String(t).contains("left the guild")),
		"seed %d: card %s; status bar %d, expected 160 - 40 + rewards %d = %d" % [capable_seed, ctexts, gold(), reward, want])
	await dismiss_all()

	# ---- NDF-04 .. NDF-06: one character alone on Gather Intel, then the level-up
	await new_game(capable_seed)
	var hq := await hq_id()
	var ids := await gather_rows(hq)
	await close_dialog()
	var solo: String = ids[0]
	var lines := await play_gather(hq, [solo])
	var row_name := ""
	await show_tab("%GuildTab")
	var row: Node = null
	for r in guild_rows():
		if String(r.name) == "Row_" + solo:
			row = r
	row_name = row.find_child("NameLabel", true, false).text if row != null else "?"
	check("NDF-04", lines.has("%s +1 XP" % row_name), "card for %s: %s" % [row_name, lines])
	var progress: String = row.find_child("ProgressLabel", true, false).text if row != null else "?"
	var xp: String = row.find_child("XpLabel", true, false).text if row != null else "?"
	var arrow: Button = row.find_child("LevelUpButton", true, false) if row != null else null
	check("NDF-05", progress.begins_with("Level 2 ") and arrow != null and xp.begins_with("XP 0 of "), "'%s', '%s', arrow %s" % [progress, xp, arrow != null])
	if arrow == null:
		quit(1)
		return
	var g_before := gold()
	arrow.emit_signal("pressed")
	await frames()
	var lu: Node = sc().get_node("%GuildScreen").find_child("LevelUpScreen", true, false)
	var fee_txt: String = lu.find_child("CostLabel", true, false).text if lu != null else "<no screen>"
	var takable: Button = null
	if lu != null:
		for b in lu.find_children("*", "Button", true, false):
			if b.is_in_group("skill_row") and not b.disabled and takable == null:
				takable = b
	var staged := takable != null   # the row is freed by Save, so remember it now
	if staged:
		takable.emit_signal("pressed")
		await frames()
		lu.find_child("SaveButton", true, false).emit_signal("pressed")
		await frames()
	await show_tab("%GuildTab")
	var arrow_after := false
	for r in guild_rows():
		if String(r.name) == "Row_" + solo and r.find_child("LevelUpButton", true, false) != null:
			arrow_after = true
	check("NDF-06", fee_txt == "Cost: 20 gold per level" and staged and gold() == g_before - 20 and not arrow_after,
		"fee '%s', skill row found %s, gold %d -> %d, arrow gone %s" % [fee_txt, staged, g_before, gold(), not arrow_after])

	# ---- NDF-07: both characters on Gather Intel: 1 point, 2 characters, 0.5 each
	await new_game(capable_seed)
	hq = await hq_id()
	var all_ids: Array = []
	await show_tab("%GuildTab")
	for r in guild_rows():
		all_ids.append(String(r.name).trim_prefix("Row_"))
	var lines2 := await play_gather(hq, all_ids)
	var halves := lines2.filter(func(t): return String(t).ends_with("+0.5 XP"))
	check("NDF-07", halves.size() == 2, "card: %s" % [lines2])

	print("FAILURES: %d" % failures)
	quit(1 if failures > 0 else 0)
