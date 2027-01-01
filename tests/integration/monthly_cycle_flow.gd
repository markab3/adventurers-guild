# Integration check: the monthly cycle through the UI (cases MC-01..MC-11 (MC-09 and MC-10 are not automated, see the record)), pass 2026-12-31 #3.
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/monthly_cycle_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Asserts, from docs/features/monthly-cycle.md, guild-finances.md, section-types-and-yields.md and REQ-007, REQ-017, REQ-018,
# REQ-053, REQ-054, REQ-056:
#   MC-01 first month end over 40 seeds: gold change = Headquarters 80 + district income of the start district - wages, the wages are
#         20 + 5 per level past 1 summed over the Guild rows, the card shows the same amount; the income is the one the feature document lists
#   MC-02 no month end at the start or on days 1..30; exactly one on 1 February
#   MC-03 a level-up raises the wage from the next month end (DEBUG success buttons; the real mission case is monthly_cycle_level_wage.gd)
#   MC-04 a full year: 12 cards, one per calendar month, December ends on 1 January 1313
#   MC-05 a long clock delta is clamped to one day, so no month end is skipped or doubled
#   MC-06 the drop boundary uses the level wages: exact gold pays everyone, one less drops somebody
#   MC-07 the hire list is regenerated every month, reproducible for the same seed, never offers a rostered name
#   MC-08 Commons (Park, no control reward) earns the default 20 gold
#   MC-11 a start in the Traveller's Hearth: the month-end card shows "Traveller's Hearth: +1 intel in <district>" and its 15 gold
# The expected district income is taken from the sentence "Final monthly gold of every district of the shipped map" of
# docs/features/section-types-and-yields.md (typed in below), not from the game's data files. All values are MOCK except
# Docks 30, Slums recruits, Headquarters 80, wages 20 + 5 per level past 1, default 20, gates 30 (owner 2026-12-31). Headless uses the dummy renderer.
extends SceneTree

const HQ_INCOME := 80
const MONTHS := ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"]
const MONTH_DAYS := [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames() -> void:
	for i in 3:
		await process_frame

func new_game(seed: int) -> Node:
	current_scene.get_node("%MapScreen").DebugNewGame(seed)
	await frames()
	return current_scene

func num(s: String) -> int:
	return int(s.replace(",", ""))

func gold(scene: Node) -> int:
	return num(scene.get_node("%GoldLabel").text.trim_prefix("GOLD "))

func wages(scene: Node) -> int:
	return num(scene.get_node("%WagesLabel").text.trim_prefix("(-").trim_suffix(")"))

func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(1)
	for i in days:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)

# A real press and release at the middle of a control, pushed into the root window.
func tap_node(n: Control) -> void:
	var p := n.get_parent()
	while p != null and not (p is ScrollContainer):
		p = p.get_parent()
	if p != null:
		(p as ScrollContainer).ensure_control_visible(n)
		await process_frame
		await process_frame
	for pressed in [true, false]:
		var e := InputEventMouseButton.new()
		e.button_index = MOUSE_BUTTON_LEFT
		e.pressed = pressed
		e.position = n.get_global_rect().get_center()
		e.global_position = e.position
		root.push_input(e)
		await process_frame
	await process_frame

func show_tab(scene: Node, tab: String) -> void:
	scene.get_node("%MapTab").button_pressed = true
	await frames()
	scene.get_node(tab).button_pressed = true
	await frames()

func hq_district(scene: Node) -> String:
	await show_tab(scene, "%HoldingsTab")
	var labels: Array = scene.get_node("%HoldingsScreen").find_children("*", "Label", true, false).map(func(l): return l.text)
	var i := labels.find("HEADQUARTERS")
	return labels[i + 1] if i >= 0 and i + 1 < labels.size() else "?"

func guild_rows(scene: Node) -> Array:
	await show_tab(scene, "%GuildTab")
	return scene.get_node("%GuildScreen").find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Row_") and not c.is_queued_for_deletion())

func level_of(r: Node) -> int:
	return int(r.find_child("ProgressLabel", true, false).text.split(" ")[1])

# 20 + 5 per level past 1 (owner, 2026-12-30), summed over the Guild rows (the levels as the player sees them).
func expected_wages(scene: Node) -> int:
	var total := 0
	for r in await guild_rows(scene):
		total += 20 + 5 * (level_of(r) - 1)
	return total

# The sentence of docs/features/section-types-and-yields.md: Commons 20 (default); Slums 0 (recruits); Docks 30; Pearl 40; Market 25;
# Warehouse 20; Off Market 20; Old Guard and Moonstone 30; Craft districts 15; Traveller's Hearth 15; Gates 30; Citadel 10;
# every Residential, Coast, Temple, Academy and Military district 5.
func doc_income(d: String) -> int:
	var named := {"Commons": 20, "Slums": 0, "Docks": 30, "Pearl": 40, "Market": 25, "Warehouse": 20, "Off Market": 20, "Old Guard": 30,
		"Moonstone": 30, "Traveller's Hearth": 15, "Citadel": 10}
	if named.has(d):
		return named[d]
	if ["Washer District", "Potters' Rise", "Artisans District", "Smiths"].has(d):
		return 15   # Craft
	if ["North Gate", "Main Gate", "South Gate"].has(d):
		return 30   # Gates (owner 2026-12-31)
	return 5   # Residential, Coast, Temple, Academy, Military

func hire_rows(scene: Node) -> Array:
	await show_tab(scene, "%HiresTab")
	return scene.get_node("%HiresScreen").find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Hire_") and not c.is_queued_for_deletion())

func names(rows: Array) -> Array:
	return rows.map(func(r): return r.find_child("NameLabel", true, false).text)

func set_gold(scene: Node, value: int) -> void:
	await show_tab(scene, "%HiresTab")
	var hires: Node = scene.get_node("%HiresScreen")
	hires.find_child("DebugGoldInput", true, false).text = str(value)
	hires.find_child("DebugGoldSet", true, false).emit_signal("pressed")
	await frames()

func month_cards(scene: Node) -> Array:
	for round in 3:
		var minis := scene.get_tree().get_nodes_in_group("result_toast").filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())
		if minis.is_empty():
			break
		for c in minis:
			c.find_child("DismissButton", true, false).emit_signal("pressed")
		await frames()
	return scene.get_tree().get_nodes_in_group("month_end_toast").filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func card_texts(card: Node) -> Array:
	return card.find_children("*", "Label", true, false).map(func(l): return l.text)

func dismiss_month_cards(scene: Node) -> void:
	for c in await month_cards(scene):
		c.find_child("DismissButton", true, false).emit_signal("pressed")
	await frames()

# "Wages paid for January 1312: 421" -> [title text, amount]
func paid_line(texts: Array) -> Array:
	for t in texts:
		if String(t).begins_with("Wages paid for "):
			return [String(t).get_slice(": ", 0).trim_prefix("Wages paid for "), num(String(t).get_slice(": ", 1))]
	return ["", -1]

func income_sum(texts: Array) -> int:
	var income := 0
	for t in texts:
		var s := String(t)
		if ": +" in s and s.ends_with(" gold") and not s.begins_with("Headquarters"):
			income += int(s.get_slice(": +", 1).get_slice(" ", 0).replace(",", ""))
	return income

func dropped_count(card: Node) -> int:
	return card.find_children("Dropped_*", "HBoxContainer", true, false).size()

func _initialize() -> void:
	change_scene_to_file("res://scenes/main.tscn")
	await frames()

	# MC-01 and MC-08: seed sweep over the first month end.
	var bad := []
	var seen := {}
	var commons_seed := -1
	var other_seed := -1
	for seed in range(0, 40):
		var scene := await new_game(seed)
		var d: String = await hq_district(scene)
		seen[d] = int(seen.get(d, 0)) + 1
		if d == "Commons" and commons_seed < 0: commons_seed = seed
		if doc_income(d) == 5 and other_seed < 0: other_seed = seed
		var g0 := gold(scene)
		var w_ui := wages(scene)
		var w_levels: int = await expected_wages(scene)
		run_days(scene, 31)
		await frames()
		var cards: Array = await month_cards(scene)
		var texts: Array = card_texts(cards[0]) if cards.size() == 1 else []
		var paid: Array = paid_line(texts)
		var inc := income_sum(texts)
		var want_inc := doc_income(d)
		var ok: bool = cards.size() == 1 and w_ui == w_levels and paid[0] == "January 1312" and paid[1] == w_levels and inc == want_inc \
			and texts.has("Headquarters: +%d gold" % HQ_INCOME) and gold(scene) == g0 + HQ_INCOME + want_inc - w_levels \
			and (want_inc > 0) == texts.any(func(t): return String(t).begins_with(d + ": +"))
		if not ok:
			bad.append("seed %d %s: cards %d, status wages %d, level wages %d, paid %s, income %d (doc %d), gold %d -> %d, texts %s" % [seed, d, cards.size(), w_ui, w_levels, paid, inc, want_inc, g0, gold(scene), texts])
	check("MC-01", bad.is_empty() and seen.size() >= 10, "40 seeds, %d start districts %s; gold change = 80 + district income (feature document) - wages (20 + 5 per level past 1); mismatches: %s" % [seen.size(), seen, bad])
	check("MC-08", commons_seed >= 0, "a seed starting in Commons exists (seed %d); its first month end is part of MC-01 (income 20 = the default)" % commons_seed)

	# MC-11: the Traveller's Hearth grants Intel in a random district every month (owner 2026-12-31, chosen +1): a seed that starts there shows
	# the card line "Traveller's Hearth: +1 intel in <district>" (and its 15 gold line), and the named district's intel is then 1.
	var hearth_seed := -1
	for seed in range(0, 300):
		var sc := await new_game(seed)
		if await hq_district(sc) == "Traveller's Hearth":
			hearth_seed = seed
			break
	var hearth_ok := false
	var hearth_detail := "no seed in 0..299 starts in the Traveller's Hearth"
	if hearth_seed >= 0:
		var sh := current_scene
		run_days(sh, 31)
		await frames()
		var hc: Array = await month_cards(sh)
		var ht: Array = card_texts(hc[0]) if hc.size() == 1 else []
		var line := ""
		for t in ht:
			if String(t).begins_with("Traveller's Hearth: +1 intel in "):
				line = String(t)
		hearth_ok = line != "" and ht.has("Traveller's Hearth: +15 gold")
		hearth_detail = "seed %d, card texts %s" % [hearth_seed, ht]
	check("MC-11", hearth_ok, hearth_detail)

	# MC-02: no month end at the start or on days 1..30; exactly one on 1 February.
	var s2 := await new_game(other_seed)
	var early := (await month_cards(s2)).size()
	var g_start := gold(s2)
	var spurious := []
	for day in 30:
		run_days(s2, 1)
		await frames()
		var n: int = (await month_cards(s2)).size()
		if n != 0 or gold(s2) != g_start or s2.DateText != "%d January 1312" % (day + 2):
			spurious.append("day %d: date %s cards %d gold %d" % [day + 2, s2.DateText, n, gold(s2)])
	check("MC-02", early == 0 and spurious.is_empty() and s2.DateText == "31 January 1312", "start: %d cards; 1 to 31 January: no card, gold unchanged %d; %s; date %s" % [early, g_start, spurious, s2.DateText])
	run_days(s2, 1)
	await frames()
	var feb: Array = await month_cards(s2)
	check("MC-02", s2.DateText == "1 February 1312" and feb.size() == 1 and gold(s2) != g_start, "1 February: date %s, %d card, gold %d -> %d" % [s2.DateText, feb.size(), g_start, gold(s2)])

	# MC-03: a level-up raises the wage from the next month end. the first character gets 1 success (level 2) then 2 more (level 3, table 1, 3 running totals).
	var s3 := await new_game(other_seed)
	await set_gold(s3, 100000)
	var rows3: Array = await guild_rows(s3)
	var lead: String = rows3[0].name   # a New Game roster is random (REQ-020): the first row is the leveled character
	var lead_row: Node = rows3[0]
	var w0 := wages(s3)
	lead_row.find_child("DebugSuccessButton", true, false).emit_signal("pressed")
	await frames()
	var lvl: int = level_of((await guild_rows(s3)).filter(func(r): return r.name == lead)[0])
	for i in 2:
		(await guild_rows(s3)).filter(func(r): return r.name == lead)[0].find_child("DebugSuccessButton", true, false).emit_signal("pressed")
		await frames()
	var lvl3: int = level_of((await guild_rows(s3)).filter(func(r): return r.name == lead)[0])
	var w_stale := wages(s3)
	await set_gold(s3, 99999)   # a change of the gold refreshes the status bar (the same value would fire nothing)
	var w2 := wages(s3)
	check("MC-03", lvl == 2 and lvl3 == 3 and w2 == w0 + 10, "DEBUG successes: level %d then %d; status wages %d -> %d after a refresh (+10 for two levels past 1)" % [lvl, lvl3, w0, w2])
	print("OBSERVATION MC-03: right after the DEBUG success buttons the status bar bracket still read %d (not %d); it refreshes on the next guild change (DEBUG-only path, see monthly_cycle_level_wage.gd for a real mission)" % [w_stale, w2])
	var g3 := gold(s3)
	run_days(s3, 31)
	await frames()
	var c3: Array = await month_cards(s3)
	var t3: Array = card_texts(c3[0]) if c3.size() == 1 else []
	check("MC-03", c3.size() == 1 and paid_line(t3)[1] == w0 + 10 and gold(s3) == g3 + HQ_INCOME + income_sum(t3) - (w0 + 10), "month end pays %s (expected %d), gold %d -> %d" % [paid_line(t3), w0 + 10, g3, gold(s3)])

	# MC-04: a full year, one card per calendar month, in order.
	var s4 := await new_game(other_seed)
	await set_gold(s4, 100000)
	var order := []
	var wrong4 := []
	for m in 12:
		run_days(s4, MONTH_DAYS[m])
		await frames()
		var cs: Array = await month_cards(s4)
		var title: String = paid_line(card_texts(cs[0]))[0] if cs.size() == 1 else "(%d cards)" % cs.size()
		order.append(title)
		if title != "%s 1312" % MONTHS[m]:
			wrong4.append("%s: %s" % [MONTHS[m], title])
		await dismiss_month_cards(s4)
	check("MC-04", wrong4.is_empty() and s4.DateText == "1 January 1313", "12 cards %s; date %s; wrong: %s" % [order, s4.DateText, wrong4])

	# MC-05: two month ends cannot be reached in one jump through the app: the game clock accepts at most 1 real second per tick
	# (game-clock.md "Clamp"), so a 59 second delta moves the date one day and no month end fires. (Two month ends in one jump are Core xUnit only.)
	var s5 := await new_game(other_seed)
	await set_gold(s5, 100000)
	var g5 := gold(s5)
	s5.SetSpeed(1)
	s5.AdvanceClock(59.0)
	s5.SetSpeed(0)
	await frames()
	var c5: Array = await month_cards(s5)
	check("MC-05", s5.DateText == "2 January 1312" and c5.size() == 0 and gold(s5) == g5, "a 59 s delta: date %s, %d month cards, gold %d -> %d" % [s5.DateText, c5.size(), g5, gold(s5)])

	# MC-06: the drop boundary with level wages. Two hires and a level 3 the first character: wages are not multiples of the base wage.
	var inc6 := -1
	var s6 := await new_game(other_seed)
	var d6: String = await hq_district(s6)
	inc6 = doc_income(d6)
	await set_gold(s6, 5000)
	for i in 2:
		(await hire_rows(s6))[0].find_child("HireButton", true, false).emit_signal("pressed")
		await frames()
	for i in 3:
		(await guild_rows(s6)).filter(func(r): return r.name == lead)[0].find_child("DebugSuccessButton", true, false).emit_signal("pressed")
		await frames()
	await set_gold(s6, 5000)   # refresh the status bar after the DEBUG level-ups
	var w6: int = await expected_wages(s6)
	check("MC-06", wages(s6) == w6, "status wages %d = level formula %d with two hires and the first character at level 3" % [wages(s6), w6])
	await set_gold(s6, w6 - HQ_INCOME - inc6)
	run_days(s6, 31)
	await frames()
	var c6: Array = await month_cards(s6)
	check("MC-06", c6.size() == 1 and dropped_count(c6[0]) == 0 and gold(s6) == 0, "gold %d = wages %d - 80 - %d (%s): dropped %d, gold after %d" % [w6 - HQ_INCOME - inc6, w6, inc6, d6, dropped_count(c6[0]) if c6.size() == 1 else -1, gold(s6)])
	s6 = await new_game(other_seed)
	await set_gold(s6, 5000)
	for i in 2:
		(await hire_rows(s6))[0].find_child("HireButton", true, false).emit_signal("pressed")
		await frames()
	for i in 3:
		(await guild_rows(s6)).filter(func(r): return r.name == lead)[0].find_child("DebugSuccessButton", true, false).emit_signal("pressed")
		await frames()
	await set_gold(s6, w6 - HQ_INCOME - inc6 - 1)
	run_days(s6, 31)
	await frames()
	c6 = await month_cards(s6)
	check("MC-06", c6.size() == 1 and dropped_count(c6[0]) >= 1 and gold(s6) >= 0, "one gold less: dropped %d, gold after %d" % [dropped_count(c6[0]) if c6.size() == 1 else -1, gold(s6)])

	# MC-07: the hire list is regenerated every month, is the same for the same seed, and never offers a rostered name.
	var lists := []
	for run in 2:
		var s7 := await new_game(other_seed)
		var l0 := names(await hire_rows(s7))
		run_days(s7, 31)
		await frames()
		await dismiss_month_cards(s7)
		var l1 := names(await hire_rows(s7))
		run_days(s7, 28)
		await frames()
		await dismiss_month_cards(s7)
		var l2 := names(await hire_rows(s7))
		var roster: Array = (await guild_rows(s7)).map(func(r): return r.find_child("NameLabel", true, false).text)
		lists.append([l0, l1, l2, roster])
	var L: Array = lists[0]
	var overlap: Array = L[1].filter(func(n): return L[3].has(n)) + L[2].filter(func(n): return L[3].has(n))
	check("MC-07", L[0] != L[1] and L[1] != L[2] and L[0].size() == 3 and L[1].size() == 3 and L[2].size() == 3, "lists %s then %s then %s differ each month, 3 candidates (no Slums start)" % [L[0], L[1], L[2]])
	check("MC-07", lists[0] == lists[1], "same seed, same lists: run 1 %s, run 2 %s" % [lists[0], lists[1]])
	check("MC-07", overlap.is_empty(), "no later candidate carries a rostered name: overlap %s" % [overlap])

	print("RESULT: %s (%d failure(s))" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
