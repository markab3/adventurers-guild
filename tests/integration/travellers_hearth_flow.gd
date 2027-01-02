# Integration check: the Traveller's Hearth intel reward and the 2026-12-31 district gold rules through the UI
# (cases TH-01..TH-07, docs/integration-tests/section-types-and-yields.md, pass 2027-01-01 #1). REQ-057, REQ-058.
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/travellers_hearth_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# UPDATED 2027-01-02 (card "payout by district"): the MOCK district gold is gone, so the Hearth pays intel ONLY (no "+15 gold" line) and the gates
# pay nothing (TH-06); everything else is unchanged.
# Asserts, from docs/features/section-types-and-yields.md (owner 2026-12-31: "Traveler's Hearth grants Intel in a random district every month";
# "Docks and all gates are 30"); the amount +1, the uniform seeded pick and the card line are chosen readings (owner may change):
#   TH-01 a start in the Traveller's Hearth: at the first month end the card shows "Traveller's Hearth: +1 intel in <district>" and
#         and no gold line (was "+15 gold"), and the Intel pips of exactly that district (read on the map) went from 0 to 1, all others unchanged
#   TH-02 every month of a year: 12 cards, each with one such line, the total of lit pips over the 35 districts rises by exactly 1 each
#         month, the named district rises by 1, and the picks are not always the same district (random)
#   TH-03 the same seed gives the same 12 districts (seeded)
#   TH-04 a start outside the Hearth gives no intel line and no pip for 3 months
#   TH-05 all 35 districts at intel 5 except one: the month end names that one district; with all 35 at 5 nothing happens and no line is shown,
#         and still no gold line
#   TH-06 a start in each of the three gates pays no gold (the 30 of 2026-12-31 went with the MOCK table), no intel line
#   TH-07 the Events tab holds no entry for the reward (no notice, the player's or a rival's; rivals are off here, so the list is empty)
#   TH-08 rivals on: the reward follows control. While the Hearth shows a control number, the intel and gold lines are present exactly at or
#         above the threshold 50 (the gold line is gone); once the rivals take it (seed 30: month 3) both stop (months with the owner not shown are listed, not asserted)
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

# Which Hearth-start seed to use (0 = the first). The first one (30) after the 2027-01-01 change of the random stream hits a rival move on the very last day of
# a month in TH-08 (control read on the eve drops below 50 before the payout); see the note in docs/integration-tests/section-types-and-yields.md.
const HEARTH_SKIP := 1

const LINE := "Traveller's Hearth: +1 intel in "

# True when the card has a gold line for the Hearth (there is none since 2027-01-02).
func has_hearth_gold(texts: Array) -> bool:
	return texts.any(func(t): return String(t).begins_with("Traveller's Hearth: +") and String(t).ends_with(" gold"))
const HQ_INCOME := 80

var failures := 0
var district_names := {}   # name -> id
var district_ids: Array = []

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

func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(1)
	for i in days:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)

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

func set_gold(scene: Node, value: int) -> void:
	await show_tab(scene, "%HiresTab")
	var hires: Node = scene.get_node("%HiresScreen")
	hires.find_child("DebugGoldInput", true, false).text = str(value)
	hires.find_child("DebugGoldSet", true, false).emit_signal("pressed")
	await frames()

# Dismiss mission result cards, then return the month-end cards on screen.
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

# One month end: run to the next 1st (days given), return the texts of the single month-end card (empty when not exactly one).
func month(scene: Node, days: int) -> Array:
	run_days(scene, days)
	await frames()
	var cards: Array = await month_cards(scene)
	var t: Array = card_texts(cards[0]) if cards.size() == 1 else []
	await dismiss_month_cards(scene)
	return t

func intel_line(texts: Array) -> String:
	for t in texts:
		if String(t).begins_with(LINE):
			return String(t).trim_prefix(LINE)
	return ""

func line_count(texts: Array) -> int:
	return texts.filter(func(t): return String(t).begins_with(LINE)).size()

# The Intel pips of the action pane of a district, as the player sees them when tapping it on the map.
func pips_of(scene: Node, id: String) -> int:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	scene.get_node("%MapArea").Select(id)
	await frames()
	var row := scene.get_node("%ActionContent").find_child("IntelPips", true, false)
	return row.get_children().filter(func(p): return p.get_meta("on")).size() if row != null else 0

func all_pips(scene: Node) -> Dictionary:
	var out := {}
	for id in district_ids:
		out[id] = await pips_of(scene, id)
	return out

func total(d: Dictionary) -> int:
	var s := 0
	for k in d:
		s += int(d[k])
	return s

# The DEBUG rivals switch, so the rivals' missions do not change the control of the Hearth during a year.
func rivals_off(scene: Node) -> void:
	scene.find_child("DebugToggle", true, false).button_pressed = true
	await frames()
	scene.find_child("RivalDebug", true, false).SetRivalsOn(false)
	await frames()

func find_seed(wanted: Array, limit: int, skip: int = 0) -> int:
	for seed in range(0, limit):
		var sc := await new_game(seed)
		if wanted.has(await hq_district(sc)):
			if skip > 0:
				skip -= 1
				continue
			return seed
	return -1

func days_in_month_sequence(start_month_index: int, count: int) -> Array:
	var md := [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
	var out := []
	for i in count:
		out.append(md[(start_month_index + i) % 12])
	return out

# Plays n month ends from 1 January 1312; returns [{texts, line, pips_before_total, pips_after_total, named_before, named_after}].
func play_months(scene: Node, n: int, track_pips: bool) -> Array:
	var out := []
	var seq := days_in_month_sequence(0, n)
	for i in n:
		var before := {}
		if track_pips:
			before = await all_pips(scene)
		var t: Array = await month(scene, int(seq[i]))
		var named: String = intel_line(t)
		var rec := {"texts": t, "line": named, "lines": line_count(t)}
		if track_pips:
			var after := await all_pips(scene)
			rec["before_total"] = total(before)
			rec["after_total"] = total(after)
			rec["others_changed"] = []
			for id in district_ids:
				var is_named: bool = district_names.get(named, "") == id
				var delta: int = int(after[id]) - int(before[id])
				if (is_named and delta != 1) or (not is_named and delta != 0):
					rec["others_changed"].append("%s %d->%d" % [id, before[id], after[id]])
		out.append(rec)
	return out

func _initialize() -> void:
	root.size = Vector2i(390, 844)   # a phone-sized screen
	var json := JSON.new()
	json.parse(FileAccess.get_file_as_string("res://data/maps/tor_caelis.json"))
	for d in json.data["districts"]:
		district_names[d["name"]] = d["id"]
		district_ids.append(d["id"])
	check("TH-00", district_ids.size() == 35 and district_names.has("Traveller's Hearth"), "the shipped map lists %d districts" % district_ids.size())

	change_scene_to_file("res://scenes/main.tscn")
	await frames()

	var hearth_seed := await find_seed(["Traveller's Hearth"], 300, HEARTH_SKIP)
	check("TH-00", hearth_seed >= 0, "a seed that starts in the Traveller's Hearth: %d" % hearth_seed)
	if hearth_seed < 0:
		quit(1)
		return

	# TH-01
	var s1 := await new_game(hearth_seed)
	await rivals_off(s1)
	await set_gold(s1, 100000)   # nobody is dropped, the guild is never dissolved
	var recs1: Array = await play_months(s1, 1, true)
	var r1: Dictionary = recs1[0]
	var named1: String = r1["line"]
	var gold_line_ok: bool = not has_hearth_gold(r1["texts"])
	var ok1: bool = r1["lines"] == 1 and district_names.has(named1) and gold_line_ok and r1["after_total"] - r1["before_total"] == 1 and r1["others_changed"].is_empty()
	check("TH-01", ok1, "seed %d: card texts %s; pips %d -> %d; pips not as expected: %s" % [hearth_seed, r1["texts"], r1["before_total"], r1["after_total"], r1["others_changed"]])

	# TH-02: the rest of the year (the first month is done above). Gold topped up again because the Hires tab set it once.
	var seq := days_in_month_sequence(1, 11)
	var names12 := [named1]
	var bad2 := []
	var prev_total: int = r1["after_total"]
	for i in 11:
		var before := await all_pips(s1)
		var t: Array = await month(s1, int(seq[i]))
		var named: String = intel_line(t)
		names12.append(named)
		var after := await all_pips(s1)
		var deltas_ok: bool = district_names.has(named) and total(after) - total(before) == 1 and int(after[district_names.get(named, "")]) - int(before[district_names.get(named, "")]) == 1
		if line_count(t) != 1 or not deltas_ok or has_hearth_gold(t):
			bad2.append("month %d: %s (pips %d -> %d)" % [i + 2, t, total(before), total(after)])
	var distinct := {}
	for n in names12:
		distinct[n] = true
	check("TH-02", bad2.is_empty() and names12.size() == 12 and distinct.size() >= 3 and total(await all_pips(s1)) == 12, "12 picks %s (%d distinct); total pips 12; bad months: %s" % [names12, distinct.size(), bad2])

	# TH-03: the same seed, again
	var s3 := await new_game(hearth_seed)
	await rivals_off(s3)
	await set_gold(s3, 100000)
	var recs3: Array = await play_months(s3, 12, false)
	var names12b := recs3.map(func(r): return r["line"])
	check("TH-03", names12b == names12, "second game on seed %d: %s" % [hearth_seed, names12b])

	# TH-04: a start outside the Hearth and outside the gates
	var plain_seed := await find_seed(["Market", "Commons", "Docks", "Pearl", "Warehouse"], 300)
	var s4 := await new_game(plain_seed)
	await set_gold(s4, 100000)
	var recs4: Array = await play_months(s4, 3, true)
	var bad4 := recs4.filter(func(r): return r["lines"] != 0 or r["after_total"] != r["before_total"])
	var start4: String = await hq_district(s4)
	check("TH-04", plain_seed >= 0 and bad4.is_empty(), "seed %d (%s): no line and no new pip in 3 months; bad: %s" % [plain_seed, start4, bad4])

	# TH-05: the cap. Every district but one at intel 5 (DEBUG buttons), then the month end must name that one.
	var s5 := await new_game(hearth_seed)
	await rivals_off(s5)
	await set_gold(s5, 100000)
	var ms := s5.get_node("%MapScreen")
	var spare := "market"
	for id in district_ids:
		ms.DebugSetIntelLevel(id, 0 if id == spare else 5)
	await frames()
	var pre5 := await all_pips(s5)
	var t5: Array = await month(s5, 31)
	var post5 := await all_pips(s5)
	check("TH-05a", total(pre5) == 5 * 34 and intel_line(t5) == district_names.find_key(spare) and int(post5[spare]) == 1 and total(post5) == 5 * 34 + 1, "one district open (%s): card %s, pips %d -> %d" % [spare, t5, total(pre5), total(post5)])
	# Market now 1: raise it to 5 too, so all 35 are at 5
	ms.DebugSetIntelLevel(spare, 5)
	await frames()
	var t5b: Array = await month(s5, 28)
	check("TH-05b", line_count(t5b) == 0 and not has_hearth_gold(t5b) and total(await all_pips(s5)) == 5 * 35, "all 35 at 5: card %s" % [t5b])

	# TH-06: a gate pays no gold any more (the MOCK 30 is gone, 2027-01-02), no intel line
	var bad6 := []
	var seen6 := {}
	for seed in range(0, 300):
		var sc := await new_game(seed)
		var d: String = await hq_district(sc)
		if not ["North Gate", "Main Gate", "South Gate"].has(d) or seen6.has(d):
			continue
		seen6[d] = seed
		var g0 := gold(sc)
		var t: Array = await month(sc, 31)
		if t.any(func(x): return String(x).begins_with(d + ": +")) or line_count(t) != 0 or not t.has("Headquarters: +%d gold" % HQ_INCOME):
			bad6.append("%s (seed %d): %s" % [d, seed, t])
		if seen6.size() == 3:
			break
	check("TH-06", seen6.size() == 3 and bad6.is_empty(), "gate starts found %s; mismatches: %s" % [seen6, bad6])

	# TH-07: no Events entry for the reward
	var s7 := await new_game(hearth_seed)
	await rivals_off(s7)
	await set_gold(s7, 100000)
	await play_months(s7, 3, false)
	await show_tab(s7, "%EventsTab")
	var rows: Array = s7.get_node("%EventsScreen").find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("event_row") and not b.is_queued_for_deletion())
	var hits := rows.filter(func(r): return r.find_child("EventText", true, false).text.contains("+1 intel") or r.find_child("EventText", true, false).text.contains("grants"))
	check("TH-07", hits.is_empty(), "%d Events rows after 3 months, %d mention the reward" % [rows.size(), hits.size()])

	# TH-08: rivals ON (default): the reward follows control. On the eve of each month end the control of the Hearth is read on the map; when a
	# number is shown, the intel line and the gold line are present exactly when it is at or above the threshold (50, MOCK). Months where the
	# control is not shown (owner unknown at this intel) are listed, not asserted.
	var s8 := await new_game(hearth_seed)
	await set_gold(s8, 100000)
	var seq8 := days_in_month_sequence(0, 8)
	var bad8 := []
	var log8 := []
	for i in 8:
		run_days(s8, int(seq8[i]) - 1)
		await frames()
		s8.get_node("%MapTab").button_pressed = true
		await frames()
		s8.get_node("%MapArea").Select("travellers_hearth")
		await frames()
		var ctl := ""
		for l in s8.get_node("%ActionContent").find_children("*", "Label", true, false):
			if l.text.begins_with("Control ") or l.text.begins_with("Unknown: need intel"):
				ctl = l.text
				break
		var t8: Array = await month(s8, 1)
		var has_line: bool = line_count(t8) == 1 and not has_hearth_gold(t8)
		var none: bool = line_count(t8) == 0 and not has_hearth_gold(t8)
		log8.append("m%d '%s' -> %s" % [i + 1, ctl, "paid" if has_line else ("nothing" if none else "MIXED")])
		if ctl.begins_with("Control "):
			var n := int(ctl.get_slice(" ", 1))
			if (n >= 50 and not has_line) or (n < 50 and not none) or (not has_line and not none):
				bad8.append(log8[-1])
	check("TH-08", bad8.is_empty(), "rivals on, seed %d: %s; mismatches %s" % [hearth_seed, log8, bad8])

	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
