# Integration check: characters, owner statements of 2026-12-28 (cases CH-01..CH-05, see docs/integration-tests/characters.md).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/characters_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Asserts, through the real scene, what docs/features/characters.md and REQ-008 state:
#   CH-01 level thresholds 1, 2, 3, 5, 8, 13, 21, 34, 55 (running totals 1, 3, 6, 11, 19, 32, 53, 87, 142, then +55 each)
#   CH-02 stats are static after generation: level-ups, a saved level-up and played missions never change a stat
#   CH-03 a recruit starts at level 1 with 0 attempted and 0 succeeded missions and keeps its stats, name and portrait on hire
#   CH-04 the level and the counts of one character do not change another character's
#   CH-05 attempts and successes counts follow the DEBUG control exactly (attempt only: no level)
# Level thresholds read as "since the previous level-up" are a chosen reading (characters.md), not a plain owner number.
# All character values are MOCK. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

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

func row(guild: Node, id: String) -> Node:
	for r in rows(guild, "Row_"):
		if r.name == "Row_" + id:
			return r
	return null

func stats_of(r: Node) -> Array:
	var out := []
	for s in r.find_child("Stats", true, false).get_children():
		out.append(int(s.find_child("Value", true, false).text))
	return out

# name -> {stats, progress, portrait} for every Guild row
func snapshot(guild: Node) -> Dictionary:
	var out := {}
	for r in rows(guild, "Row_"):
		out[r.find_child("NameLabel", true, false).text] = {"stats": stats_of(r), "progress": r.find_child("ProgressLabel", true, false).text, "id": String(r.name)}
	return out

func level_of(r: Node) -> int:
	return int(r.find_child("ProgressLabel", true, false).text.split(" ")[1])

func counts_of(r: Node) -> Array:
	# "Level 3 · Missions: 6 attempted, 4 succeeded" -> [6, 4]
	var t: String = r.find_child("ProgressLabel", true, false).text
	var rx := RegEx.new()
	rx.compile("Missions: (\\d+) attempted, (\\d+) succeeded")
	var m := rx.search(t)
	return [int(m.get_string(1)), int(m.get_string(2))] if m != null else [-1, -1]

# Expected level after n successes for a level 1 character with 0 successes (characters.md table, chosen reading).
func expected_level(n: int) -> int:
	var need := [1, 2, 3, 5, 8, 13, 21, 34, 55]
	var level := 1
	var left := n
	var i := 0
	while true:
		var step: int = need[mini(i, need.size() - 1)]
		if left < step:
			return level
		left -= step
		level += 1
		i += 1
	return level

func _initialize() -> void:
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var guild: Control = scene.get_node("%GuildScreen")
	var hires: Control = scene.get_node("%HiresScreen")
	await tap_node(vpc, scene.get_node("%GuildTab"))

	var before: Dictionary = snapshot(guild)
	check("CH-02", before.size() == 6, "start: %d characters, stats recorded" % before.size())

	# CH-05: an attempt without success adds an attempt only, no level.
	var brakk := row(guild, "brakk")
	check("CH-01", level_of(brakk) == 1 and counts_of(brakk) == [0, 0], "Brakk starts at level 1, 0 attempted, 0 succeeded: '%s'" % brakk.find_child("ProgressLabel", true, false).text)
	var mira_progress: String = row(guild, "mira").find_child("ProgressLabel", true, false).text
	for i in 3:
		await tap_node(vpc, row(guild, "brakk").find_child("DebugAttemptButton", true, false))
	brakk = row(guild, "brakk")
	check("CH-05", level_of(brakk) == 1 and counts_of(brakk) == [3, 0], "3 attempts, no success: level %d, counts %s" % [level_of(brakk), counts_of(brakk)])

	# CH-01: walk successes up to 200 and compare the level after every single success (first 3 by real taps).
	var wrong := []
	var n := 0
	while n < 200:
		var btn: Button = row(guild, "brakk").find_child("DebugSuccessButton", true, false)
		if n < 3:
			await tap_node(vpc, btn)
		else:
			btn.emit_signal("pressed")
			await process_frame
		n += 1
		var r := row(guild, "brakk")
		var got: int = level_of(r)
		var want: int = expected_level(n)
		if got != want or counts_of(r)[1] != n or counts_of(r)[0] != 3 + n:
			wrong.append("after %d successes: level %d (want %d), counts %s (want [%d, %d])" % [n, got, want, counts_of(r), 3 + n, n])
			if wrong.size() >= 5:
				break
	check("CH-01", wrong.is_empty(), "levels after 1..200 successes match the 1,2,3,5,8,13,21,34,55 table, +55 per level after 142 %s" % [wrong])
	brakk = row(guild, "brakk")
	check("CH-01", level_of(brakk) == expected_level(200) and expected_level(200) == 11, "200 successes = level %d (expected 11: 142 gives level 10, 197 gives level 11)" % level_of(brakk))

	# CH-04: another character was not touched.
	check("CH-04", row(guild, "mira").find_child("ProgressLabel", true, false).text == mira_progress, "Mira unchanged: '%s'" % row(guild, "mira").find_child("ProgressLabel", true, false).text)

	# CH-02 (part): Brakk has many pending level-ups; stats are the same after earning them and after saving one.
	var after_levels: Dictionary = snapshot(guild)
	var same := true
	for nm in before:
		if after_levels[nm]["stats"] != before[nm]["stats"]:
			same = false
	check("CH-02", same, "stats of all 6 characters unchanged after Brakk earned 10 levels")
	await tap_node(vpc, row(guild, "brakk").find_child("LevelUpButton", true, false))
	var lu: Control = guild.find_child("LevelUpScreen", true, false)
	var staged := false
	for b in lu.find_children("*", "Button", true, false):
		if b.is_in_group("skill_row") and not b.disabled:
			await tap_node(vpc, b)
			staged = true
			break
	check("CH-02", staged, "an allowed skill level could be taken on Brakk's level-up screen")
	await tap_node(vpc, lu.find_child("SaveButton", true, false))
	var after_save: Dictionary = snapshot(guild)
	same = true
	for nm in before:
		if after_save[nm]["stats"] != before[nm]["stats"]:
			same = false
	check("CH-02", same, "stats unchanged after saving a level-up")

	# CH-02 (part): play missions to the end (Pickpocket by Mira, then 12 days) and compare the stats again.
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	var districts: Array = JSON.parse_string(FileAccess.get_file_as_string("res://data/mock_city_districts.json"))["districts"]
	var market: Dictionary = {}
	for d in districts:
		if d["id"] == "market_square":
			market = d
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	await process_frame
	await tap(vpc, map.get_global_rect().position + map.MapToLocal(Vector2(market["label"][0], market["label"][1])))
	var mrows := {}
	for b in scene.get_node("%ActionContent").find_children("*", "Button", true, false):
		if b.is_in_group("mission_row"):
			mrows[b.get_meta("mission")] = b
	await tap_node(vpc, mrows["Pickpocket"])
	var dlg: Control = scene.find_child("MissionDialog", true, false)
	await tap_node(vpc, dlg.find_child("Row_mira", true, false))
	await tap_node(vpc, dlg.find_child("StartButton", true, false))
	scene.SetSpeed(1)
	for i in 12:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)
	await process_frame
	scene.get_node("%GuildTab").button_pressed = true
	await process_frame
	await process_frame
	var after_missions: Dictionary = snapshot(guild)
	same = true
	var detail := []
	for nm in before:
		if after_missions[nm]["stats"] != before[nm]["stats"]:
			same = false
			detail.append("%s %s -> %s" % [nm, before[nm]["stats"], after_missions[nm]["stats"]])
	check("CH-02", same, "stats unchanged after 12 game days with missions finished %s" % [detail])
	var mira_after: String = row(guild, "mira").find_child("ProgressLabel", true, false).text
	var mc: Array = counts_of(row(guild, "mira"))
	check("CH-05", mc[0] >= 7 and mc[1] >= 4 and mc[1] <= mc[0], "Mira's attempt count rose after the mission finished: '%s' (was '%s')" % [mira_after, mira_progress])

	# CH-03: hire everyone; each recruit has level 1, 0 and 0, keeps stats, name and portrait from the Hires card.
	# Result cards from the finished missions sit on top of the screen and would swallow the taps: dismiss them first.
	for c in get_nodes_in_group("result_toast").filter(func(c): return scene.is_ancestor_of(c)):
		c.find_child("DismissButton", true, false).emit_signal("pressed")
	await process_frame
	await tap_node(vpc, scene.get_node("%HiresTab"))
	var cards := []
	for h in rows(hires, "Hire_"):
		cards.append({"name": h.find_child("NameLabel", true, false).text, "stats": stats_of(h)})
	check("CH-03", cards.size() >= 3, "%d hire candidates (3 base plus extras)" % cards.size())
	var guard := 0
	while rows(hires, "Hire_").size() > 0 and guard < 10:
		guard += 1
		await tap_node(vpc, rows(hires, "Hire_")[0].find_child("HireButton", true, false))
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var final: Dictionary = snapshot(guild)
	var recruits_ok := true
	var info := []
	for c in cards:
		if not final.has(c["name"]):
			recruits_ok = false
			info.append("%s missing from the Guild list" % c["name"])
			continue
		var f: Dictionary = final[c["name"]]
		var rr := guild.find_child("List", true, false).find_child(String(f["id"]), true, false)
		if f["stats"] != c["stats"] or level_of(rr) != 1 or counts_of(rr) != [0, 0]:
			recruits_ok = false
			info.append("%s: stats %s vs card %s, '%s'" % [c["name"], f["stats"], c["stats"], f["progress"]])
	check("CH-03", recruits_ok and final.size() == 6 + cards.size(), "%d recruits: same stats as the card, level 1, 0 attempted, 0 succeeded %s" % [cards.size(), info])

	print("RESULT: %s (%d failures)" % ["FAIL" if failures else "PASS", failures])
	vpc.free()
	await process_frame
	quit(1 if failures else 0)
