# Integration check: the New Game settings screen (cases NGS-01..NGS-14).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/new_game_settings.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Uses the REAL flow: the title scene's New Game button opens the settings screen; the screen's own methods stand in for typing
# (the same code paths as the text boxes and steppers); Start enters the main scene with the generated world.
# Headless uses the dummy renderer: nodes, text, sizes and state are real, nothing is drawn.
# Owner statement asserted (docs/features/new-game.md, 2026-12-29 later): the settings are the number of enemy guilds, the map,
# starting gold, starting recruits and a seed whose resulting number is visible before starting. Nothing else.
extends SceneTree

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames() -> void:
	for i in 3:
		await process_frame

# Title -> New Game -> the settings screen.
func open_settings() -> Node:
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	current_scene.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	return current_scene

func press(scene: Node, name: String) -> void:
	scene.find_child(name, true, false).emit_signal("pressed")
	await frames()

func seed_shown(scene: Node) -> int:
	var t: String = scene.find_child("SeedLabel", true, false).text
	return int(t.get_slice("used: ", 1))

func debug_seed(scene: Node) -> int:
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

func guild_names(scene: Node) -> Array:
	scene.get_node("%GuildTab").button_pressed = true
	await frames()
	var names := []
	for r in scene.get_node("%GuildScreen").find_children("Row_*", "PanelContainer", true, false):
		names.append(r.find_child("NameLabel", true, false).text)
	scene.get_node("%MapTab").button_pressed = true
	await frames()
	return names

func rival_districts(scene: Node, ids: Array) -> int:
	var ms: Control = scene.get_node("%MapScreen")
	var map: Control = scene.get_node("%MapArea")
	for id in ids:
		ms.DebugSetIntel(id)
	await frames()
	var n := 0
	for id in ids:
		if map.DisplayOwnerOf(id) == "Rival":
			n += 1
	return n

# Opens the screen, applies a setup callable, presses Start and returns the main scene.
func start_game(setup: Callable) -> Node:
	var s := await open_settings()
	setup.call(s)
	await frames()
	await press(s, "StartButton")
	return current_scene

func all_controls(n: Node, out: Array) -> void:
	for c in n.get_children():
		if c is Control:
			out.append(c)
		all_controls(c, out)

func _initialize() -> void:
	var ids := []
	for d in JSON.parse_string(FileAccess.get_file_as_string("res://data/maps/tor_caelis.json"))["districts"]:
		ids.append(d["id"])

	# NGS-01: New Game opens the settings screen, not the map yet.
	var s := await open_settings()
	check("NGS-01", s.name == "NewGameSettings" and s.scene_file_path == "res://scenes/new_game_settings.tscn" and s.find_child("StartButton", true, false) != null and s.find_child("MapScreen", true, false) == null,
		"New Game leads to '%s' (%s)" % [s.name, s.scene_file_path])

	# NGS-02: defaults 3 / Tor-Caelis / 160 / 2 (owner 2027-01-01), a seed shown, exactly the five owner-listed sections, no reset button.
	var texts := []
	for l in s.find_children("*", "Label", true, false):
		texts.append(l.text)
	var map_btn: Button = s.find_child("Map_tor_caelis", true, false)
	var map_names := []
	for b in s.find_child("MapList", true, false).get_children():
		map_names.append(b.text)
	check("NGS-02", s.find_child("EnemiesValue", true, false).text == "3" and s.find_child("RecruitsValue", true, false).text == "2" and s.find_child("GoldEdit", true, false).text == "160"
		and map_btn != null and map_btn.button_pressed and map_names == ["Tor-Caelis"],
		"enemies %s, maps %s (Tor-Caelis selected %s), gold '%s', recruits %s" % [s.find_child("EnemiesValue", true, false).text, map_names, map_btn.button_pressed, s.find_child("GoldEdit", true, false).text, s.find_child("RecruitsValue", true, false).text])
	var headings := []
	for p in s.find_children("*Section", "PanelContainer", true, false):
		headings.append(str(p.name))
	var reset := false
	for b in s.find_children("*", "Button", true, false):
		if b.text.to_lower().contains("reset") or b.text.to_lower().contains("default"):
			reset = true
	check("NGS-02", headings == ["Enemy_guildsSection", "MapSection", "Starting_goldSection", "Starting_recruitsSection", "SeedSection"] and not reset,
		"sections %s, a reset button: %s" % [headings, reset])
	var seed0 := seed_shown(s)
	check("NGS-02", seed0 >= 0 and s.find_child("SeedLabel", true, false).text == "Seed that will be used: %d" % seed0 and s.find_child("SeedEdit", true, false).text == "",
		"'%s', seed box empty" % s.find_child("SeedLabel", true, false).text)

	# NGS-03: Back returns to the title.
	await press(s, "BackButton")
	check("NGS-03", current_scene.name == "Title" and current_scene.find_child("NewGameButton", true, false) != null, "Back leads to '%s'" % current_scene.name)

	# NGS-04: the same typed seed and settings twice give the same starting district, characters and hires; another seed differs.
	var setup_a := func(sc): sc.TypeSeed("77"); sc.SetEnemies(4); sc.SetRecruits(5); sc.TypeGold("3000", true)
	var g1 := await start_game(setup_a)
	var hq_1: String = await hq_district(g1)
	var names_1: Array = await guild_names(g1)
	var seed_1 := debug_seed(g1)
	var g2 := await start_game(setup_a)
	var hq_2: String = await hq_district(g2)
	var names_2: Array = await guild_names(g2)
	var seed_2 := debug_seed(g2)
	var g3 := await start_game(func(sc): sc.TypeSeed("78"); sc.SetEnemies(4); sc.SetRecruits(5); sc.TypeGold("3000", true))
	var names_3: Array = await guild_names(g3)
	check("NGS-04", hq_1 == hq_2 and names_1 == names_2 and names_1.size() == 5 and seed_1 == 77 and seed_2 == 77,
		"seed 77 twice: HQ '%s' / '%s', characters %s / %s, DEBUG seed %d" % [hq_1, hq_2, names_1, names_2, seed_1])
	check("NGS-04", names_3 != names_1, "seed 78 gives other characters %s" % [names_3])

	# NGS-05: the enemy guild count sets the number of guilds (rival districts once intel is up everywhere).
	var five := await start_game(func(sc): sc.TypeSeed("5"); sc.SetEnemies(5))
	var r5: int = await rival_districts(five, ids)
	var one := await start_game(func(sc): sc.TypeSeed("5"); sc.SetEnemies(1))
	var r1: int = await rival_districts(one, ids)
	var dflt := await start_game(func(sc): sc.TypeSeed("5"))
	var r3: int = await rival_districts(dflt, ids)
	check("NGS-05", r5 == 5 and r1 == 1 and r3 == 3, "enemy guilds 5 / 1 / default: rival districts %d / %d / %d" % [r5, r1, r3])

	# NGS-06: starting recruits set the characters per guild (the player's roster here; every guild gets as many, unit tested in Core).
	var rec2 := await start_game(func(sc): sc.TypeSeed("9"); sc.SetRecruits(2))
	var n2: int = (await guild_names(rec2)).size()
	var rec8 := await start_game(func(sc): sc.TypeSeed("9"); sc.SetRecruits(8))
	var n8: int = (await guild_names(rec8)).size()
	check("NGS-06", n2 == 2 and n8 == 8, "recruits 2 / 8: %d / %d characters on the Guild screen" % [n2, n8])

	# NGS-07: starting gold shows in the status bar.
	var rich := await start_game(func(sc): sc.TypeGold("5000", true))
	var rich_label: String = rich.get_node("%GoldLabel").text
	var broke := await start_game(func(sc): sc.TypeGold("0", true))
	var broke_label: String = broke.get_node("%GoldLabel").text
	check("NGS-07", rich_label == "GOLD 5,000" and broke_label == "GOLD 0", "status bar '%s' and '%s'" % [rich_label, broke_label])
	var dg := await start_game(func(sc): pass)
	check("NGS-07", dg.get_node("%GoldLabel").text == "GOLD 160", "defaults: '%s'" % dg.get_node("%GoldLabel").text)

	# NGS-08: a typed word is hashed to the same number every time; digits are that number; blank uses the random seed shown.
	var a1 := await open_settings()
	a1.TypeSeed("alpha")
	var alpha1 := seed_shown(a1)
	var a2 := await open_settings()
	a2.TypeSeed("alpha")
	var alpha2 := seed_shown(a2)
	a2.TypeSeed("  alpha ")
	var alpha3 := seed_shown(a2)
	a2.TypeSeed("Alpha")
	var cap := seed_shown(a2)
	a2.TypeSeed("12345")
	var digits := seed_shown(a2)
	var random_before := 0
	a2.TypeSeed("")
	random_before = seed_shown(a2)
	check("NGS-08", alpha1 == alpha2 and alpha1 == alpha3 and alpha1 > 0 and cap != alpha1 and digits == 12345,
		"alpha -> %d, %d, trimmed %d; Alpha -> %d; 12345 -> %d" % [alpha1, alpha2, alpha3, cap, digits])
	a2.TypeSeed("alpha")
	var live := seed_shown(a2)
	a2.TypeSeed("")
	check("NGS-08", live == alpha1 and seed_shown(a2) == random_before and seed_shown(a2) != alpha1 and a2.SeedInUse == random_before,
		"typing updates the number at once ('%s'); blank returns to the random seed %d" % [a2.find_child("SeedLabel", true, false).text, random_before])

	# NGS-09: Reroll changes the seed (and replaces a typed one); Start uses the seed shown.
	var rr := await open_settings()
	var before := seed_shown(rr)
	rr.find_child("RerollButton", true, false).emit_signal("pressed")
	var after1 := seed_shown(rr)
	rr.find_child("RerollButton", true, false).emit_signal("pressed")
	var after2 := seed_shown(rr)
	rr.TypeSeed("typed")
	rr.find_child("RerollButton", true, false).emit_signal("pressed")
	check("NGS-09", before != after1 and after1 != after2 and rr.find_child("SeedEdit", true, false).text == "" and seed_shown(rr) != SeedHash("typed"),
		"seeds %d -> %d -> %d; Reroll clears the typed text" % [before, after1, after2])
	var shown := seed_shown(rr)
	await press(rr, "StartButton")
	check("NGS-09", debug_seed(current_scene) == shown, "Start used the seed shown (%d), DEBUG panel shows %d" % [shown, debug_seed(current_scene)])
	check("NGS-09", current_scene.find_children("*", "Label", true, false).filter(func(l): return l.text.begins_with("Seed that will be used")).is_empty(), "the settings seed line is not on the map")

	# NGS-10: out-of-range values clamp with a message.
	var c := await open_settings()
	c.TypeGold("99999", true)
	var m_gold: String = c.MessageText
	var gold_text: String = c.find_child("GoldEdit", true, false).text
	c.SetEnemies(9)
	var m_en: String = c.MessageText
	var en: String = c.find_child("EnemiesValue", true, false).text
	c.SetEnemies(0)
	var m_en0: String = c.MessageText
	var en0: String = c.find_child("EnemiesValue", true, false).text
	c.SetRecruits(0)
	var m_rec0: String = c.MessageText
	var rec0: String = c.find_child("RecruitsValue", true, false).text
	c.SetRecruits(20)
	var m_rec: String = c.MessageText
	var rec: String = c.find_child("RecruitsValue", true, false).text
	c.TypeGold("-50", true)
	var m_neg: String = c.MessageText
	var neg: String = c.find_child("GoldEdit", true, false).text
	c.TypeGold("abc", true)
	var m_abc: String = c.MessageText
	check("NGS-10", gold_text == "10000" and m_gold.contains("at most 10,000"), "gold 99999 -> '%s', message '%s'" % [gold_text, m_gold])
	check("NGS-10", en == "5" and m_en.contains("at most 5") and en0 == "1" and m_en0.contains("at least 1"), "enemies 9 -> %s '%s'; 0 -> %s '%s'" % [en, m_en, en0, m_en0])
	check("NGS-10", rec0 == "1" and m_rec0.contains("at least 1") and rec == "8" and m_rec.contains("at most 8"), "recruits 0 -> %s '%s'; 20 -> %s '%s'" % [rec0, m_rec0, rec, m_rec])
	check("NGS-10", neg == "0" and m_neg.contains("at least 0") and m_abc.contains("numbers only") and c.find_child("GoldEdit", true, false).text == "0", "gold -50 -> '%s' '%s'; 'abc' -> '%s'" % [neg, m_neg, m_abc])
	c.SetEnemies(2)
	check("NGS-10", c.MessageText == "" and not c.find_child("MessageLabel", true, false).visible, "an in-range value clears the message")
	# The buttons say why they stop at the limit.
	c.SetEnemies(5)
	await press(c, "EnemiesPlus")
	check("NGS-10", c.MessageText.contains("at most 5") and c.find_child("EnemiesValue", true, false).text == "5", "+ at 5 enemies stays 5: '%s'" % c.MessageText)

	# NGS-11: steppers move the values by one.
	var st := await open_settings()
	await press(st, "EnemiesMinus")
	await press(st, "RecruitsPlus")
	await press(st, "RecruitsPlus")
	check("NGS-11", st.find_child("EnemiesValue", true, false).text == "2" and st.find_child("RecruitsValue", true, false).text == "4", "enemies %s, recruits %s" % [st.find_child("EnemiesValue", true, false).text, st.find_child("RecruitsValue", true, false).text])

	# NGS-12: the portrait check lowers the recruits (6 guilds x 8 + 3 > 54 is not reached: 51; the ranges keep it true) and Start enters the map.
	var big := await start_game(func(sc): sc.SetEnemies(5); sc.SetRecruits(8))
	check("NGS-12", big.scene_file_path == "res://scenes/main.tscn" and (await guild_names(big)).size() == 8, "5 enemies x 8 recruits (51 portraits of 54) starts: %d characters" % (await guild_names(big)).size())

	# NGS-13: layout at 360 and 390 px wide: everything inside the viewport, touch targets >= 44, Start and Back pinned at the bottom, content scrolls.
	for w in [360, 390]:
		var vpc := SubViewportContainer.new()
		var vp := SubViewport.new()
		vp.size = Vector2i(w, 640)
		vpc.add_child(vp)
		root.add_child(vpc)
		var scr: Node = load("res://scenes/new_game_settings.tscn").instantiate()
		vp.add_child(scr)
		await frames()
		var small := []
		var outside := []
		var controls := []
		all_controls(scr, controls)
		var vr := Rect2(Vector2.ZERO, Vector2(vp.size))
		var scroll: ScrollContainer = scr.find_child("Scroll", true, false)
		for ctl in controls:
			if (ctl is Button or ctl is LineEdit) and ctl.is_visible_in_tree() and ctl.size.y < 44:
				small.append(ctl.name)
			if ctl is Button and ctl.name in ["StartButton", "BackButton"] and not vr.encloses(ctl.get_global_rect()):
				outside.append(ctl.name)
		var start: Button = scr.find_child("StartButton", true, false)
		var back: Button = scr.find_child("BackButton", true, false)
		var content: Control = scr.find_child("Content", true, false)
		check("NGS-13", small.is_empty() and outside.is_empty(), "%d px wide: controls under 44 px: %s; Start/Back outside the viewport: %s" % [w, small, outside])
		check("NGS-13", start.get_global_rect().end.y <= vr.end.y and start.get_global_rect().end.y > vr.end.y - 30 and start.get_global_rect().position.y > scroll.get_global_rect().end.y - 1 and back.get_global_rect().position.x < start.get_global_rect().position.x,
			"%d px: Start %s and Back %s sit under the scrolling area (ends at y %.0f)" % [w, start.get_global_rect(), back.get_global_rect(), scroll.get_global_rect().end.y])
		check("NGS-13", content.size.x <= scroll.size.x + 1 and content.get_combined_minimum_size().y > scroll.size.y, "%d px: content %.0f tall in a %.0f tall scroll area, no sideways overflow" % [w, content.get_combined_minimum_size().y, scroll.size.y])
		# The keyboard: the screen shrinks above it (margin), the seed field can be scrolled into view and Start stays inside the visible area.
		var seed_edit: Control = scr.find_child("SeedEdit", true, false)
		scroll.ensure_control_visible(seed_edit)
		await frames()
		check("NGS-13", scroll.get_global_rect().encloses(seed_edit.get_global_rect()) and vr.encloses(start.get_global_rect()), "%d px: after scrolling, the seed field %s is inside the scroll area %s and Start stays visible" % [w, seed_edit.get_global_rect(), scroll.get_global_rect()])
		vpc.queue_free()
		await frames()

	# NGS-14: Continue Game stays a no-op.
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	var title := current_scene
	title.find_child("ContinueButton", true, false).emit_signal("pressed")
	await frames()
	check("NGS-14", current_scene == title and current_scene.name == "Title", "Continue Game did nothing")

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)

# FNV-1a as SeedText.Hash (only to prove a Reroll replaced a typed word's number).
func SeedHash(t: String) -> int:
	var h := 2166136261
	for b in t.to_utf8_buffer():
		h = ((h ^ b) * 16777619) & 0xFFFFFFFF
	return h & 0x7FFFFFFF
