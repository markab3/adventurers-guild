# Integration check: the monthly district rewards end to end through the UI (cases SY-01..SY-07), pass 2026-12-30 #1.
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/district_rewards_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Complements district_rewards.gd (DR-01..DR-06, one Slums seed and one Docks seed written by the implementer). This script
# asserts the owner statements of 2026-12-29 (docs/features/section-types-and-yields.md, REQ-024, REQ-025) over many seeds:
#   slums controlled -> 2 additional recruits per month; docks held -> 30 gold a month; no other district gives a reward (it may pay MOCK income, see docs/features/guild-finances.md).
# Chosen readings (owner may change): control = at or above the threshold (the starting district is controlled);
# the gold is credited at month end before the wages are paid; the extras are 2 hire candidates tagged SLUMS on top of 3 CITY.
# Gold, wages and names are MOCK. Starting district is read from the Holdings screen (the headquarters row), not assumed.
# Uses the DEBUG panel's new game with a seed and the DEBUG gold control on the Hires screen (debug builds only).
# Time is advanced with Main.AdvanceClock, no real time passes. Headless uses the dummy renderer: nodes, text and state are real.
extends SceneTree

# Owner 2026-12-30: "HQ grants 80 gold/month." Credited at month end with the district income, before the wages (a "Headquarters: +80 gold" card line).
const HQ_INCOME := 80

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames() -> void:
	for i in 3:
		await process_frame

func new_game(seed: int) -> Node:
	current_scene.get_node("%MapScreen").DebugNewGameWith(seed, 1240, 4)   # written for 1,240 gold and four starting characters; the New Game defaults are 160 and 2 since 2027-01-01
	await frames()
	current_scene.SetAutoPause(false)   # this script runs a year with month-end cards left up; auto pause has its own script (auto_pause.gd)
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

func show_tab(scene: Node, tab: String) -> void:
	scene.get_node("%MapTab").button_pressed = true   # a list screen rebuilds when it becomes visible
	await frames()
	scene.get_node(tab).button_pressed = true
	await frames()

# The district name on the headquarters row of the Holdings screen.
func hq_district(scene: Node) -> String:
	await show_tab(scene, "%HoldingsTab")
	var labels: Array = scene.get_node("%HoldingsScreen").find_children("*", "Label", true, false).map(func(l): return l.text)
	var i := labels.find("HEADQUARTERS")
	return labels[i + 1] if i >= 0 and i + 1 < labels.size() else "?"

# Hires the first two candidates (gold is raised first so both are affordable): the wages become 80 + 2 x 20 = 120 with the four starters,
# above the Headquarters 80 plus the largest start-district income, so a short purse can still force a drop. Returns the new wages.
func add_two_hires(scene: Node) -> int:
	await set_gold(scene, 5000)
	for i in 2:
		(await hire_rows(scene))[0].find_child("HireButton", true, false).emit_signal("pressed")
		await frames()
	return wages(scene)

func hire_rows(scene: Node) -> Array:
	await show_tab(scene, "%HiresTab")
	return scene.get_node("%HiresScreen").find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Hire_") and not c.is_queued_for_deletion())

func tags(rows: Array) -> Array:
	return rows.map(func(r): return r.find_child("Tag", true, false).get_child(0).text)

func names(rows: Array) -> Array:
	return rows.map(func(r): return r.find_child("NameLabel", true, false).text)

func set_gold(scene: Node, value: int) -> void:
	await show_tab(scene, "%HiresTab")
	var hires: Node = scene.get_node("%HiresScreen")
	hires.find_child("DebugGoldInput", true, false).text = str(value)
	hires.find_child("DebugGoldSet", true, false).emit_signal("pressed")
	await frames()

# Dismiss mission result cards so a queued month-end card shows, then return the month-end cards on screen.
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

func _initialize() -> void:
	change_scene_to_file("res://scenes/main.tscn")
	await frames()

	# SY-01: seed sweep. Whatever district the guild starts in, the first month end gives exactly the reward of that district.
	var seen := {}
	var sy01_bad := []
	var slums_seed := -1
	var docks_seed := -1
	var other_seed := -1
	for seed in range(0, 60):
		var scene := await new_game(seed)
		var d: String = await hq_district(scene)
		seen[d] = int(seen.get(d, 0)) + 1
		if d == "Slums" and slums_seed < 0: slums_seed = seed
		if d == "Docks" and docks_seed < 0: docks_seed = seed
		if d != "Slums" and d != "Docks" and other_seed < 0: other_seed = seed
		var g0 := gold(scene)
		var w := wages(scene)
		run_days(scene, 31)
		await frames()
		var cards: Array = await month_cards(scene)
		var texts: Array = card_texts(cards[0]) if cards.size() == 1 else []
		var has_slums: bool = texts.has("Slums: 2 extra recruits available")
		var has_docks: bool = texts.has("Docks: +30 gold")
		var has_hq: bool = texts.has("Headquarters: +%d gold" % HQ_INCOME)
		var income_lines: Array = texts.filter(func(t): return ": +" in t and t.ends_with(" gold") and not t.begins_with("Headquarters"))   # district income lines (MOCK table; Docks 30 owner-stated)
		var income := 0
		for t in income_lines: income += int(t.get_slice(": +", 1).get_slice(" ", 0).replace(",", ""))

		var expect_gold := g0 + income + HQ_INCOME - w
		if d == "Docks": expect_gold = g0 + 30 + HQ_INCOME - w
		var rows: Array = await hire_rows(scene)
		var t := tags(rows)
		# Card "Perk engine B" (2027-01-02): a start in Main Gate, Northreach, The Stretch or Basin adds one perk candidate, tagged with the district name.
		var perk_recruit: bool = d in ["Main Gate", "Northreach", "The Stretch", "Basin"]
		var expect_rows := (5 if d == "Slums" else 3) + (1 if perk_recruit else 0)
		var ok: bool = cards.size() == 1 and has_slums == (d == "Slums") and has_docks == (d == "Docks") and has_hq \
			and gold(scene) == expect_gold and rows.size() == expect_rows and t.count("SLUMS") == (2 if d == "Slums" else 0) \
			and t.count("PERK: " + d.to_upper()) == (1 if perk_recruit else 0)
		if d != "Slums" and d != "Docks":
			# no Slums or Docks line; at most one income line, for the starting district itself (MOCK income table, card: rival world rules)
			ok = ok and not texts.any(func(t): return t.begins_with("Slums") or t.begins_with("Docks")) and income_lines.size() <= 1 \
				and (income_lines.is_empty() or income_lines[0].begins_with(d + ":"))
		if not ok:
			sy01_bad.append("seed %d %s: cards %d texts %s gold %d (expected %d) rows %d tags %s" % [seed, d, cards.size(), texts, gold(scene), expect_gold, rows.size(), t])
	check("SY-01", sy01_bad.is_empty() and slums_seed >= 0 and docks_seed >= 0 and other_seed >= 0,
		"60 seeds, starting districts %s, Slums seed %d, Docks seed %d, other seed %d; mismatches: %s" % [seen, slums_seed, docks_seed, other_seed, sy01_bad])

	# SY-02: Slums, two consecutive month ends: the extras come again each month (a monthly reward), the list is new each month.
	var scene := await new_game(slums_seed)
	var g0 := gold(scene)
	var w := wages(scene)
	run_days(scene, 31)
	await dismiss_month_cards(scene)
	var rows1: Array = await hire_rows(scene)
	var names1 := names(rows1)
	run_days(scene, 28)   # 1 February -> 1 March 1312
	await frames()
	check("SY-02", scene.DateText == "1 March 1312", "date %s" % scene.DateText)
	await dismiss_month_cards(scene)
	var rows2: Array = await hire_rows(scene)
	var t2 := tags(rows2)
	check("SY-02", rows1.size() == 5 and rows2.size() == 5 and t2.count("SLUMS") == 2 and t2.count("CITY") == 3,
		"month 1 list %d rows, month 2 list %d rows, tags %s" % [rows1.size(), rows2.size(), t2])
	check("SY-02", names(rows2) != names1, "the list changes each month: %s then %s" % [names1, names(rows2)])
	check("SY-02", gold(scene) == g0 + 2 * (HQ_INCOME - w), "gold %d after two month ends (start %d, HQ %d and wages %d each, no gold reward in the Slums)" % [gold(scene), g0, HQ_INCOME, w])

	# SY-03: a hired SLUMS candidate joins the roster; the Slums still add 2 candidates next month; the roster keeps the hired one.
	scene = await new_game(slums_seed)
	run_days(scene, 31)
	await dismiss_month_cards(scene)
	var roster_before := 4   # a New Game starts with four characters (REQ-020)
	var rows3: Array = await hire_rows(scene)
	var slum_rows := rows3.filter(func(r): return r.find_child("Tag", true, false).get_child(0).text == "SLUMS")
	var hired_name: String = slum_rows[0].find_child("NameLabel", true, false).text
	slum_rows[0].find_child("HireButton", true, false).emit_signal("pressed")
	await frames()
	var left := names(await hire_rows(scene))
	await show_tab(scene, "%GuildTab")
	var roster_names: Array = scene.get_node("%GuildScreen").find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Row_") and not c.is_queued_for_deletion()).map(func(r): return r.find_child("NameLabel", true, false).text)
	check("SY-03", not left.has(hired_name) and left.size() == 4 and roster_names.has(hired_name) and roster_names.size() == roster_before + 1,
		"hired SLUMS candidate %s: list left %s, roster %d names (expected %d)" % [hired_name, left, roster_names.size(), roster_before + 1])
	run_days(scene, 28)
	await dismiss_month_cards(scene)
	var rows3b: Array = await hire_rows(scene)
	check("SY-03", rows3b.size() == 5 and tags(rows3b).count("SLUMS") == 2 and not names(rows3b).has(hired_name),
		"next month: %d rows, tags %s, the hired %s is not offered again" % [rows3b.size(), tags(rows3b), hired_name])

	# SY-04: Docks, a full year: 12 month ends credit 30 gold each (360) plus the Headquarters 80 each, and 12 wage payments are deducted.
	scene = await new_game(docks_seed)
	await set_gold(scene, 100000)   # enough that nobody is dropped over the year (the starting gold runs out by autumn)
	# Rivals off (the DEBUG switch): a rival that takes the Docks during the year loses the player the 30 gold of those months, which is not what
	# this check is about. With perks (card "Perk engine A") the rivals' random stream changed and a rival took the Docks for two months.
	scene.find_child("DebugToggle", true, false).button_pressed = true
	await frames()
	scene.find_child("RivalDebug", true, false).SetRivalsOn(false)
	await frames()
	g0 = gold(scene)
	w = wages(scene)
	run_days(scene, 365)
	await frames()
	var date_end: String = scene.DateText
	await dismiss_month_cards(scene)
	check("SY-04", date_end == "1 January 1313", "date %s" % date_end)
	check("SY-04", gold(scene) == g0 + 12 * (30 + HQ_INCOME - w), "gold %d after 12 month ends (start %d, wages %d, +30 and HQ +%d each: expected %d)" % [gold(scene), g0, w, HQ_INCOME, g0 + 12 * (30 + HQ_INCOME - w)])

	# SY-05: Docks, the gold is credited before wages: gold = wages - 30 - 80 (Docks and Headquarters) pays everyone exactly (nobody dropped, 0 left);
	# one gold less does not (somebody is dropped). Two hires first, so the wages (120) exceed the credit.
	scene = await new_game(docks_seed)
	w = await add_two_hires(scene)
	await set_gold(scene, w - 30 - HQ_INCOME)
	run_days(scene, 31)
	await frames()
	var cards5: Array = await month_cards(scene)
	var dropped5: Array = cards5[0].find_children("Dropped_*", "HBoxContainer", true, false) if cards5.size() == 1 else [1]
	check("SY-05", cards5.size() == 1 and dropped5.is_empty() and gold(scene) == 0, "gold %d = wages %d - 30 - 80: dropped %d, gold after %d" % [w - 30 - HQ_INCOME, w, dropped5.size(), gold(scene)])
	scene = await new_game(docks_seed)
	await add_two_hires(scene)
	await set_gold(scene, w - 31 - HQ_INCOME)
	run_days(scene, 31)
	await frames()
	cards5 = await month_cards(scene)
	dropped5 = cards5[0].find_children("Dropped_*", "HBoxContainer", true, false) if cards5.size() == 1 else []
	check("SY-05", cards5.size() == 1 and dropped5.size() >= 1 and gold(scene) >= 0, "gold %d = wages %d - 31 - 80: dropped %d, gold after %d" % [w - 31 - HQ_INCOME, w, dropped5.size(), gold(scene)])

	# SY-06: a district with no reward gives nothing, even with the gold short: no Docks gold, no extras, someone is dropped.
	scene = await new_game(other_seed)
	w = await add_two_hires(scene)
	await set_gold(scene, w - 30 - HQ_INCOME)
	run_days(scene, 31)
	await frames()
	var cards6: Array = await month_cards(scene)
	var dropped6: Array = cards6[0].find_children("Dropped_*", "HBoxContainer", true, false) if cards6.size() == 1 else []
	check("SY-06", cards6.size() == 1 and dropped6.size() >= 1 and (await hire_rows(scene)).size() == 3,
		"non-reward start: gold %d = wages %d - 30 - 80 is short, dropped %d, 3 candidates" % [w - 30 - HQ_INCOME, w, dropped6.size()])

	# SY-07: Slums, the gold is short: the extras are still offered next month (the recruit reward does not depend on paying), no gold added.
	scene = await new_game(slums_seed)
	w = await add_two_hires(scene)
	await set_gold(scene, w - HQ_INCOME - 1)
	run_days(scene, 31)
	await dismiss_month_cards(scene)
	var rows7: Array = await hire_rows(scene)
	check("SY-07", rows7.size() == 5 and tags(rows7).count("SLUMS") == 2, "gold %d = wages %d - 80 - 1: list %d rows, tags %s" % [w - HQ_INCOME - 1, w, rows7.size(), tags(rows7)])

	print("RESULT: %s (%d failure(s))" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
