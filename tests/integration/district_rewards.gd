# Integration check: the monthly district rewards at month end (cases DR-01..DR-06).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/district_rewards.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner statements asserted (2026-12-29, docs/features/section-types-and-yields.md): controlling the slums gives 2 additional
# recruits per month; holding the docks gives 30 gold a month. Uses the DEBUG panel's "new game with a seed" (debug builds only):
# seed 119 starts the player in the Slums, seed 62 in the Docks (default settings, Tor-Caelis map; the same seeds as new_game_ui.gd).
# Time is advanced with Main.AdvanceClock (1 January 1312 to 1 February 1312 is 31 game days). Wages and gold are MOCK.
extends SceneTree

# Owner 2026-12-30: "HQ grants 80 gold/month." Credited at month end with the district income, before the wages.
const HQ_INCOME := 80

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames() -> void:
	for i in 3:
		await process_frame

func debug_new_game(seed: int) -> Node:
	current_scene.get_node("%MapScreen").DebugNewGame(seed)
	await frames()
	return current_scene

func num(s: String) -> int:
	return int(s.replace(",", ""))

func month_cards(scene: Node) -> Array:
	return scene.get_tree().get_nodes_in_group("month_end_toast").filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func card_texts(card: Node) -> Array:
	return card.find_children("*", "Label", true, false).map(func(l): return l.text)

func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(1)
	for i in days:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)

# The Hires rows (candidate cards) and their tags.
func hire_rows(scene: Node) -> Array:
	scene.get_node("%MapTab").button_pressed = true   # a list screen rebuilds when it becomes visible
	await frames()
	scene.get_node("%HiresTab").button_pressed = true
	await frames()
	return scene.get_node("%HiresScreen").find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Hire_") and not c.is_queued_for_deletion())

func tags(rows: Array) -> Array:
	return rows.map(func(r): return r.find_child("Tag", true, false).get_child(0).text)

func _initialize() -> void:
	change_scene_to_file("res://scenes/main.tscn")
	await frames()
	# Slums start (seed 119): at the first month end the card shows the Slums line and no Docks line; the list has 3 + 2 candidates.
	var scene := await debug_new_game(119)
	var gold0: int = num(scene.get_node("%GoldLabel").text.trim_prefix("GOLD "))
	var wages: int = num(scene.get_node("%WagesLabel").text.trim_prefix("(-").trim_suffix(")"))
	run_days(scene, 30)
	check("DR-01", month_cards(scene).is_empty(), "no month-end card before 1 February")
	run_days(scene, 1)
	await frames()
	var cards := month_cards(scene)
	check("DR-02", cards.size() == 1, "one month-end card on 1 February")
	var texts: Array = card_texts(cards[0]) if cards.size() == 1 else []
	check("DR-03", texts.has("Slums: 2 extra recruits available") and not texts.any(func(t): return t.begins_with("Docks")), "Slums seed card lines: %s" % [texts])
	check("DR-04", num(scene.get_node("%GoldLabel").text.trim_prefix("GOLD ")) == gold0 + HQ_INCOME - wages, "gold %d + HQ %d - wages %d = %s (no Docks gold in the Slums)" % [gold0, HQ_INCOME, wages, scene.get_node("%GoldLabel").text])
	var rows: Array = await hire_rows(scene)
	var t := tags(rows)
	check("DR-05", rows.size() == 5 and t.count("SLUMS") == 2 and t.count("CITY") == 3, "Hires after the month end: %d rows, tags %s" % [rows.size(), t])

	# Docks start (seed 62): the card shows "Docks: +30 gold" and no Slums line; the list has the 3 base candidates only.
	scene = await debug_new_game(62)
	gold0 = num(scene.get_node("%GoldLabel").text.trim_prefix("GOLD "))
	wages = num(scene.get_node("%WagesLabel").text.trim_prefix("(-").trim_suffix(")"))
	run_days(scene, 31)
	await frames()
	cards = month_cards(scene)
	texts = card_texts(cards[0]) if cards.size() == 1 else []
	check("DR-06", texts.has("Docks: +30 gold") and not texts.any(func(t): return t.begins_with("Slums")), "Docks seed card lines: %s" % [texts])
	check("DR-06", num(scene.get_node("%GoldLabel").text.trim_prefix("GOLD ")) == gold0 + 30 + HQ_INCOME - wages, "gold %d + 30 + HQ %d - wages %d = %s" % [gold0, HQ_INCOME, wages, scene.get_node("%GoldLabel").text])
	var rows2: Array = await hire_rows(scene)
	check("DR-06", rows2.size() == 3, "Hires after the month end: %d rows (no Slums)" % rows2.size())

	print("RESULT: %s (%d failure(s))" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
