# Integration check: the New Game button creates a random start and the intel rule is visible (cases NGU-01..NGU-12).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/new_game_ui.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Uses the REAL flow: the title scene, the New Game button (a fresh seed from the system clock) and the DEBUG panel's
# "new game with seed" (debug builds only) for fixed seeds. Fixed seeds used (MOCK world, generator in Core): 1 starts the player in
# the Slums; 4 starts in Customs Quay and gives one starting character the Gather Information skill (found by probing seeds 1..30).
# Rival ownership is checked in the render model (MapView.DisplayOwnerOf), which is what the renderer draws from: a district
# whose owner is not Rival has no rival colour. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
# Owner statement asserted (docs/features/new-game.md): single territory and holding called the headquarters, four level 1 characters
# with random skills, a level of intel needed to know whether a rival controls a district.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
var failures := 0
var districts := {}

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames() -> void:
	for i in 3:
		await process_frame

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

# The title's New Game button.
func title_new_game() -> Node:
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	current_scene.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	current_scene.find_child("StartButton", true, false).emit_signal("pressed")   # the New Game settings screen
	await frames()
	return current_scene

# DEBUG panel: new game with a fixed seed (reloads the main scene).
func debug_new_game(seed: int) -> Node:
	current_scene.get_node("%MapScreen").DebugNewGame(seed)
	await frames()
	return current_scene

func seed_of(scene: Node) -> int:
	var t: String = scene.find_child("DebugSeedLabel", true, false).text
	return int(t.get_slice("seed ", 1).get_slice(" ", 0))

func hq_district(scene: Node) -> String:
	scene.get_node("%HoldingsTab").button_pressed = true
	await frames()
	var out := ""
	for l in scene.get_node("%HoldingsScreen").find_children("DetailLabel", "Label", true, false):
		out = l.text
	scene.get_node("%MapTab").button_pressed = true
	await frames()
	return out

func select_district(vpc: SubViewport, scene: Control, id: String) -> void:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	var d: Dictionary = districts[id]
	await tap(vpc, map.get_global_rect().position + map.MapToLocal(Vector2(d["label"][0], d["label"][1])))

func owners(scene: Node) -> Dictionary:
	var counts := {"You": 0, "Rival": 0, "Neutral": 0, "Unknown": 0}
	var map: Control = scene.get_node("%MapArea")
	for id in districts:
		counts[map.DisplayOwnerOf(id)] += 1
	return counts

func all_texts(scene: Node) -> Array:
	var texts := []
	for n in scene.find_children("*", "Label", true, false):
		texts.append(n.text)
	for n in scene.find_children("*", "Button", true, false):
		texts.append(n.text)
	return texts

func _initialize() -> void:
	for d in JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]:
		districts[d["id"]] = d

	# NGU-01: New Game twice from the title draws two different clock seeds.
	var scene := await title_new_game()
	var seed_a := seed_of(scene)
	scene = await title_new_game()
	var seed_b := seed_of(scene)
	check("NGU-01", seed_a != seed_b and seed_a > 0 and seed_b > 0, "two New Games: seeds %d and %d, not the legacy MOCK start (label '%s')" % [seed_a, seed_b, scene.find_child("DebugSeedLabel", true, false).text])

	# NGU-02: different seeds give different starting districts (seed 1: Slums, seed 4: Customs Quay), and the map is centred on it.
	scene = await debug_new_game(1)
	var hq1: String = await hq_district(scene)
	scene = await debug_new_game(4)
	var hq4: String = await hq_district(scene)
	check("NGU-02", seed_of(scene) == 4 and hq1 == "Slums" and hq4 == "Customs Quay" and hq1 != hq4, "seed 1 starts in '%s', seed 4 in '%s'" % [hq1, hq4])
	# The map starts at zoom 1 with the starting territory in view (centred unless the pan limits stop it).
	var holder := current_scene
	var map0: Control = holder.get_node("%MapArea")
	var cd: Dictionary = districts["customs_quay"]
	var local_label: Vector2 = map0.MapToLocal(Vector2(cd["label"][0], cd["label"][1]))
	check("NGU-02", abs(map0.ZoomScale - 1.0) < 0.01 and Rect2(Vector2.ZERO, map0.size).has_point(local_label), "zoom %.2f, Customs Quay label at %s inside the %s view" % [map0.ZoomScale, local_label, map0.size])

	# NGU-03: four characters, level 1, each with exactly one skill chip (a legal one: the generator is unit tested per stats).
	scene = holder
	scene.get_node("%GuildTab").button_pressed = true
	await frames()
	var rows: Array = scene.get_node("%GuildScreen").find_children("Row_*", "PanelContainer", true, false)
	var levels_ok := rows.size() == 4
	var skills_ok := true
	var names := []
	for r in rows:
		levels_ok = levels_ok and r.find_child("ProgressLabel", true, false).text.begins_with("Level 1 ")
		var chips: Array = r.find_children("Chip_*", "PanelContainer", true, false)
		skills_ok = skills_ok and chips.size() == 1
		names.append(r.find_child("NameLabel", true, false).text)
	check("NGU-03", rows.size() == 4 and levels_ok and skills_ok, "%d characters %s, all Level 1: %s, one skill each: %s" % [rows.size(), names, levels_ok, skills_ok])
	check("NGU-03", scene.get_node("%GoldLabel").text == "GOLD 1,240", "status bar gold '%s'" % scene.get_node("%GoldLabel").text)

	# NGU-04: three fresh candidates on the Hires screen.
	scene.get_node("%HiresTab").button_pressed = true
	await frames()
	var hires: Array = scene.get_node("%HiresScreen").find_children("HireButton", "Button", true, false)
	var hire_rows := scene.get_node("%HiresScreen").find_child("List", true, false).get_child_count()
	check("NGU-04", hires.size() == 3, "Hires list: %d candidates with a Hire button (%d list children incl. footnote and DEBUG controls)" % [hires.size(), hire_rows])

	# NGU-05: one territory (the render model draws exactly one district as yours) and one holding called Headquarters.
	scene.get_node("%MapTab").button_pressed = true
	await frames()
	var counts := owners(scene)
	var map: Control = scene.get_node("%MapArea")
	check("NGU-05", counts["You"] == 1 and map.DisplayOwnerOf("customs_quay") == "You" and map.DisplayIsHeadquarters("customs_quay"), "districts drawn as yours: %d, Customs Quay: %s, star on it: %s" % [counts["You"], map.DisplayOwnerOf("customs_quay"), map.DisplayIsHeadquarters("customs_quay")])
	var star_count := 0
	for id in districts:
		if map.DisplayIsHeadquarters(id):
			star_count += 1
	check("NGU-05", star_count == 1, "%d district(s) carry the headquarters star" % star_count)
	scene.get_node("%HoldingsTab").button_pressed = true
	await frames()
	var hrows: Array = scene.get_node("%HoldingsScreen").find_children("Building_*", "Button", true, false)
	check("NGU-05", hrows.size() == 1 and hrows[0].find_child("NameLabel", true, false).text == "Headquarters" and hrows[0].find_child("DetailLabel", true, false).text == "Customs Quay", "Holdings rows %d: '%s' in '%s'" % [hrows.size(), hrows[0].find_child("NameLabel", true, false).text, hrows[0].find_child("DetailLabel", true, false).text])

	# NGU-06: no rival is drawn anywhere without intel: 15 or so districts unknown, none Rival, no last-known date.
	check("NGU-06", counts["Rival"] == 0 and counts["Unknown"] == districts.size() - 1 and counts["Neutral"] == 0, "render model %s" % [counts])
	var dated := 0
	for id in districts:
		if map.DisplayAgeOf(id) != "":
			dated += 1
	check("NGU-06", dated == 0, "%d districts carry a last-known date" % dated)

	# NGU-07: an unknown district's pane says so and hides owner, control and rival name; intel pips show; Gather Intel is open.
	var vp_scene: Control = scene
	await select_district_direct(vp_scene, "market_square")
	var pane: Control = scene.get_node("%ActionContent")
	var note := pane.find_child("UnknownNote", true, false)
	var ctl: String = pane.find_child("ControlLabel", true, false).text
	var bar = pane.find_child("ControlBar", true, false)
	var pips := pane.find_child("IntelPips", true, false)
	var gather_open := false
	for b in pane.find_children("*", "Button", true, false):
		if b.is_in_group("mission_row") and b.get_meta("mission") == "Gather Intel":
			gather_open = not b.disabled
	check("NGU-07", note != null and note.text == "Unknown: you need intel here to see who controls it" and ctl == "Unknown: need intel" and pane.find_child("RivalNote", true, false) == null and not bar.visible, "note '%s', control '%s', control bar visible %s, rival note present %s" % [note.text if note else null, ctl, bar.visible, pane.find_child("RivalNote", true, false) != null])
	check("NGU-07", pips != null and pips.get_child_count() == 6 and gather_open, "%d intel pips, Gather Intel open: %s" % [pips.get_child_count(), gather_open])

	# NGU-08: the own district shows the Headquarters marker and control without intel.
	await select_district_direct(vp_scene, "customs_quay")
	check("NGU-08", pane.find_child("HeadquartersLabel", true, false) != null and pane.find_child("ControlLabel", true, false).text == "Control 60  (territory)", "own district pane: HQ label %s, '%s'" % [pane.find_child("HeadquartersLabel", true, false) != null, pane.find_child("ControlLabel", true, false).text])

	# NGU-09: DEBUG intel 1 in one district reveals it; once raised everywhere, rivals appear on the map: exactly three rival districts (one each).
	var ms: Control = scene.get_node("%MapScreen")
	ms.DebugSetIntel("market_square")
	await frames()
	check("NGU-09", map.DisplayOwnerOf("market_square") in ["Neutral", "Rival"], "Market Square after intel 1: %s" % map.DisplayOwnerOf("market_square"))
	for id in districts:
		ms.DebugSetIntel(id)
	await frames()
	counts = owners(scene)
	check("NGU-09", counts["Rival"] == 3 and counts["You"] == 1 and counts["Unknown"] == 0 and counts["Neutral"] == districts.size() - 4, "intel 1 everywhere: %s" % [counts])

	# NGU-10: a successful Gather Intel mission reveals the district (seed 4, a character with Gather Information; MOCK mission seed).
	scene = await debug_new_game(4)
	map = scene.get_node("%MapArea")
	var target := "market_square"
	check("NGU-10", map.DisplayOwnerOf(target) == "Unknown", "before: %s" % map.DisplayOwnerOf(target))
	await select_district_direct(scene, target)
	pane = scene.get_node("%ActionContent")
	var started := false
	for b in pane.find_children("*", "Button", true, false):
		if b.is_in_group("mission_row") and b.get_meta("mission") == "Gather Intel":
			b.emit_signal("pressed")
	await frames()
	var dlg := scene.find_child("MissionDialog", true, false)
	if dlg != null:
		for r in dlg.find_children("Row_*", "Button", true, false):
			if r.disabled:
				continue
			r.button_pressed = true
			await process_frame
			var st: Button = dlg.find_child("StartButton", true, false)
			if not st.disabled:
				st.emit_signal("pressed")
				started = true
				break
	await frames()
	check("NGU-10", started, "Gather Intel started with a character who has Gather Information")
	scene.SetSpeed(1)
	for i in 15:   # Gather Intel is 15 game days (MOCK)
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)
	await frames()
	var lit := 0
	await select_district_direct(scene, target)
	pane = scene.get_node("%ActionContent")
	for p in pane.find_child("IntelPips", true, false).get_children():
		if p.get_meta("on"):
			lit += 1
	var cards := scene.get_tree().get_nodes_in_group("result_toast").filter(func(c): return scene.is_ancestor_of(c))
	var headline := ""
	if cards.size() > 0:
		headline = cards[0].find_children("*", "Label", true, false)[0].text
	check("NGU-10", headline == "Gather Intel: success" and lit == 1 and map.DisplayOwnerOf(target) != "Unknown" and pane.find_child("UnknownNote", true, false) == null, "result '%s', intel pips lit %d, drawn as %s, date label '%s'" % [headline, lit, map.DisplayOwnerOf(target), pane.find_child("ControlLabel", true, false).text])

	# NGU-11: no label "Thieves' Warren" anywhere in the UI text (map tab with the HQ selected, Guild, Hires, Holdings).
	var texts := []
	for tab in ["%MapTab", "%GuildTab", "%HiresTab", "%HoldingsTab"]:
		scene.get_node(tab).button_pressed = true
		await frames()
		texts.append_array(all_texts(scene))
	await select_district_direct(scene, "customs_quay")
	texts.append_array(all_texts(scene))
	var joined := " ".join(texts)
	check("NGU-11", not joined.contains("Thieves") and joined.contains("Headquarters"), "%d texts scanned, none mentions Thieves' Warren, Headquarters present" % texts.size())

	# NGU-12: the DEBUG panel shows the seed and has the typed and fixed seed buttons and the intel button.
	var dbg := scene.find_child("DebugPanel", true, false)
	check("NGU-12", dbg != null and dbg.find_child("DebugSeedInput", true, false) != null and dbg.find_child("DebugNewGameSeed", true, false) != null and dbg.find_child("DebugNewGameFixed", true, false) != null and dbg.find_child("DebugIntelOne", true, false) != null and seed_of(scene) == 4, "DEBUG panel present, seed %d" % seed_of(scene))

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)

# Selects a district by id the way a tap does (MapView.Select raises the same event as a tap), without needing a viewport.
func select_district_direct(scene: Control, id: String) -> void:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	scene.get_node("%MapArea").Select(id)
	await process_frame
