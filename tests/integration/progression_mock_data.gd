# Integration check: MOCK characters carry only skills from the 24-skill list, at levels their stats allow (cases PR-01..PR-03).
# The same rule is unit tested in Core for generated hires (GeneratedSkillsTests); this covers the hand-written MOCK roster
# (game/scripts/mock/MockData.cs), which is not reachable from `dotnet test` because it uses Godot types.
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/progression_mock_data.gd"
# Exit code 0 = all checks passed, 1 = at least one failed.
# Rules asserted are owner statements (docs/features/characters.md): skill list with stat basis; first level needs 10 in the
# stat, second 13, third 16. All character values are MOCK.
extends SceneTree

const SKILLS := "res://../src/AdventurersGuild.Core/Data/skills.json"
const STATS := ["Str", "Dex", "Con", "Int", "Wis", "Cha"]
var failures := 0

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
	await process_frame

func rows(screen: Node, prefix: String) -> Array:
	return screen.find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with(prefix) and not c.is_queued_for_deletion())

func max_level(stat_value: int) -> int:
	return (1 if stat_value >= 10 else 0) + (1 if stat_value >= 13 else 0) + (1 if stat_value >= 16 else 0)

func _initialize() -> void:
	var catalogue := {}
	var list: Array = JSON.parse_string(FileAccess.get_file_as_string(ProjectSettings.globalize_path("res://").path_join("../src/AdventurersGuild.Core/Data/skills.json")))["skills"]
	for s in list:
		catalogue[s["name"]] = STATS.find(s["stat"])
	check("PR-01", list.size() == 24 and catalogue.size() == 24, "%d skills in skills.json" % list.size())

	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var guild: Control = scene.get_node("%GuildScreen")
	var hires: Control = scene.get_node("%HiresScreen")

	# Hire everyone so the generated candidates are checked too.
	await tap_node(vpc, scene.get_node("%HiresTab"))
	while rows(hires, "Hire_").size() > 0:
		await tap_node(vpc, rows(hires, "Hire_")[0].find_child("HireButton", true, false))
	await tap_node(vpc, scene.get_node("%GuildTab"))

	var grows := rows(guild, "Row_")
	check("PR-02", grows.size() == 10, "%d characters checked (6 MOCK roster + 4 hired)" % grows.size())
	for r in grows:
		var name: String = r.find_child("NameLabel", true, false).text
		var stats := []
		for s in r.find_child("Stats", true, false).get_children():
			stats.append(int(s.find_child("Value", true, false).text))
		var bad := []
		for c in r.find_child("Skills", true, false).get_children():
			# Read the label ("Combat: Melee Weapons 2"), not the node name: Godot replaces ':' in node names.
			var parts := (c.get_child(0) as Label).text.rsplit(" ", true, 1)
			var sk := parts[0]
			var lvl := int(parts[1])
			if not catalogue.has(sk):
				bad.append("%s is not one of the 24 skills" % sk)
			elif lvl < 1 or lvl > 3 or lvl > max_level(stats[catalogue[sk]]):
				bad.append("%s %d needs %s %d (has %d)" % [sk, lvl, STATS[catalogue[sk]], [10, 13, 16][clampi(lvl, 1, 3) - 1], stats[catalogue[sk]]])
		check("PR-03 " + name, bad.is_empty(), "skills valid for stats %s %s" % [stats, bad])
		# PR-04: hired characters (rows 7..10) are recruits: exactly one skill, at level 1 (owner, 2026-12-28).
		if grows.find(r) >= 6:
			var chips: Array = r.find_child("Skills", true, false).get_children()
			# Con (index 2) has no skill, so only the other five stats count.
			var any_ok: bool = [0, 1, 3, 4, 5].any(func(i): return stats[i] >= 10)
			var one_at_1: bool = chips.size() == (1 if any_ok else 0) and chips.all(func(c): return (c.get_child(0) as Label).text.ends_with(" 1"))
			check("PR-04 " + name, one_at_1, "recruit has one level 1 skill (%d chips)" % chips.size())

	print("RESULT: %s (%d failures)" % ["FAIL" if failures else "PASS", failures])
	# Free the scene before quitting so no C# object is still referenced at shutdown (exit code 0 means pass).
	vpc.free()
	await process_frame
	quit(1 if failures else 0)
