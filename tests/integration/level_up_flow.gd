# Integration check: level-up button on the Guild screen and the level-up screen (cases LU-01..LU-14).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/level_up_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner-stated behaviour asserted (docs/features/character-progression.md): a button with a green upward arrow on the row of
# a character who earned a level; it opens a screen with the listing info on top and all skills below, one circle per skill
# level (dark blue when held), click a skill name to level it up, Save and Cancel pinned at the bottom; skill levels need stat
# 10 / 13 / 16 in order, at most three. Chosen (owner may change): one skill level per level earned, greyed rows with a reason,
# gold ring for unsaved choices. All character values are MOCK. The DEBUG control (LU-12..LU-14) is temporary.
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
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

func rows(guild: Node) -> Array:
	return guild.find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Row_") and not c.is_queued_for_deletion())

func row(guild: Node, id: String) -> Node:
	for r in rows(guild):
		if r.name == "Row_" + id:
			return r
	return null

func screen_of(guild: Node) -> Node:
	return guild.find_child("LevelUpScreen", true, false)

func skill_rows(screen: Node) -> Array:
	return screen.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("skill_row"))

func skill_row(screen: Node, skill: String) -> Button:
	for b in skill_rows(screen):
		if b.get_meta("skill") == skill:
			return b
	return null

func states(b: Node) -> Array:
	return b.find_child("Circles", true, false).get_children().map(func(c): return c.get_meta("state"))

func pending_text(screen: Node) -> String:
	return screen.find_child("PendingLabel", true, false).text

func arrow_ids(guild: Node) -> Array:
	return rows(guild).filter(func(r): return r.find_child("LevelUpButton", true, false) != null).map(func(r): return String(r.name).trim_prefix("Row_"))

func _initialize() -> void:
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var guild: Control = scene.get_node("%GuildScreen")
	await tap_node(vpc, scene.get_node("%GuildTab"))

	# LU-01: every row shows level and missions attempted / succeeded (MOCK values of the starting roster).
	var mira := row(guild, "mira")
	var mira_text: String = mira.find_child("ProgressLabel", true, false).text
	check("LU-01", mira_text == "Level 3 \u00b7 Missions: 6 attempted, 4 succeeded", "Mira row: '%s'" % mira_text)
	var all_have := rows(guild).all(func(r): return r.find_child("ProgressLabel", true, false) != null and "Level " in r.find_child("ProgressLabel", true, false).text)
	check("LU-01", all_have and rows(guild).size() == 6, "all %d rows show level and counts" % rows(guild).size())

	# LU-02: the arrow button shows only for characters with pending level-ups; at least two at the start (MOCK).
	var ids := arrow_ids(guild)
	check("LU-02", ids == ["mira", "pim"], "arrow on rows %s" % [ids])
	var btn: Button = mira.find_child("LevelUpButton", true, false)
	var sz := btn.get_global_rect().size
	check("LU-02", sz.x >= 44 and sz.y >= 44, "arrow button is %s px (touch minimum 44)" % [sz])
	var glyph := btn.find_child("Arrow", true, false)
	check("LU-02", glyph != null and glyph.get_script() != null, "arrow glyph is a drawn control (no image): %s" % [glyph])

	# LU-03: the button opens the level-up screen in place of the list.
	await tap_node(vpc, btn)
	var lu := screen_of(guild)
	check("LU-03", lu != null and lu.is_visible_in_tree(), "level-up screen open")
	var list_visible: bool = guild.find_child("List", true, false).is_visible_in_tree()
	check("LU-03", not list_visible, "guild list hidden while the level-up screen is open")
	var info := lu.find_child("InfoCard", true, false)
	check("LU-03", info != null and info.find_child("NameLabel", true, false).text == mira.find_child("NameLabel", true, false).text, "top shows the character: '%s'" % info.find_child("NameLabel", true, false).text)
	check("LU-03", info.find_child("ProgressLabel", true, false).text == mira_text and info.find_child("Stats", true, false).get_child_count() == 6 and info.find_child("RoleStatusLabel", true, false).text == mira.find_child("RoleStatusLabel", true, false).text, "info card has role, level, counts and 6 stats like the row")
	check("LU-03", pending_text(lu) == "Level-ups to spend: 1", "pending: '%s'" % pending_text(lu))

	# LU-04: all 24 skills, each with name, stat and three circles.
	var srows := skill_rows(lu)
	check("LU-04", srows.size() == 24, "%d skill rows" % srows.size())
	var circles_ok := srows.all(func(b): return b.find_child("Circles", true, false).get_child_count() == 3 and b.find_child("StatLabel", true, false).text in ["(Str)", "(Dex)", "(Con)", "(Int)", "(Wis)", "(Cha)"])
	check("LU-04", circles_ok, "every row has three circles and a stat label")
	check("LU-04", skill_row(lu, "Combat: Melee Weapons").find_child("StatLabel", true, false).text == "(Str)" and skill_row(lu, "Alchemy").find_child("StatLabel", true, false).text == "(Int)", "stat basis shown (Melee (Str), Alchemy (Int))")

	# LU-05: circles show held levels (Mira: Thievery 3, Stealth 2).
	check("LU-05", states(skill_row(lu, "Thievery")) == ["held", "held", "held"], "Thievery %s" % [states(skill_row(lu, "Thievery"))])
	check("LU-05", states(skill_row(lu, "Stealth")) == ["held", "held", "empty"], "Stealth %s" % [states(skill_row(lu, "Stealth"))])
	check("LU-05", states(skill_row(lu, "Alchemy")) == ["empty", "empty", "empty"], "Alchemy %s" % [states(skill_row(lu, "Alchemy"))])

	# LU-06: Save and Cancel are outside the scroll list and pinned at the bottom: they do not move when the list scrolls.
	var save: Button = lu.find_child("SaveButton", true, false)
	var cancel: Button = lu.find_child("CancelButton", true, false)
	var scroll: ScrollContainer = lu.find_child("Scroll", true, false)
	var before := save.get_global_rect()
	scroll.scroll_vertical = 100000
	await process_frame
	await process_frame
	var after := save.get_global_rect()
	var vp_h := float(vpc.size.y)
	check("LU-06", not scroll.is_ancestor_of(save) and not scroll.is_ancestor_of(cancel), "buttons are not inside the scroll list")
	check("LU-06", before == after and scroll.scroll_vertical > 0, "Save stays at %s after scrolling the list by %d" % [after, scroll.scroll_vertical])
	check("LU-06", absf(save.get_global_rect().end.y - (lu.get_global_rect().end.y - 8)) < 1.0, "Save's bottom edge is at the bottom of the screen area (8 px margin)")
	check("LU-06", save.get_global_rect().end.y <= vp_h and cancel.get_global_rect().end.y > scroll.get_global_rect().end.y and save.size.y >= 44 and cancel.size.y >= 44, "Save/Cancel below the list, inside the screen (%s of %s), >= 44 px high" % [save.get_global_rect().end.y, vp_h])
	scroll.scroll_vertical = 0
	await process_frame

	# LU-07: greyed rows show the reason (MOCK stats: Mira Str 8, Dex 17, Int 11).
	var melee := skill_row(lu, "Combat: Melee Weapons")
	check("LU-07", melee.disabled and melee.find_child("ReasonLabel", true, false).visible and melee.find_child("ReasonLabel", true, false).text == "Needs Str 10 (has 8)", "Melee: '%s'" % melee.find_child("ReasonLabel", true, false).text)
	var thiev := skill_row(lu, "Thievery")
	check("LU-07", thiev.disabled and thiev.find_child("ReasonLabel", true, false).text == "Already at level 3", "Thievery: '%s'" % thiev.find_child("ReasonLabel", true, false).text)
	var acro := skill_row(lu, "Acrobatics")
	check("LU-07", not acro.disabled and not acro.find_child("ReasonLabel", true, false).visible, "Acrobatics (Dex 17) can be taken, no reason shown")
	var arc := skill_row(lu, "Arcane Spellcasting")
	check("LU-07", not arc.disabled, "Arcane Spellcasting (Int 11) can be taken for level 1")

	# LU-08: tap a skill: circle fills as an unsaved draft, a level-up is used, every row is now greyed (nothing left to spend).
	await tap_node(vpc, acro)
	check("LU-08", states(acro) == ["draft", "empty", "empty"], "Acrobatics %s" % [states(acro)])
	check("LU-08", "unsaved" in acro.find_child("StatLabel", true, false).text, "row marked unsaved: '%s'" % acro.find_child("StatLabel", true, false).text)
	check("LU-08", pending_text(lu) == "Level-ups to spend: 0", "pending: '%s'" % pending_text(lu))
	check("LU-08", skill_rows(lu).all(func(b): return b.disabled), "no row can be taken with nothing to spend")
	check("LU-08", arc.find_child("ReasonLabel", true, false).text == "No pending level-up", "reason: '%s'" % arc.find_child("ReasonLabel", true, false).text)
	await tap_node(vpc, arc)
	check("LU-08", states(arc) == ["empty", "empty", "empty"], "tapping a greyed row changes nothing")

	# LU-09: Cancel discards and returns to the list; the arrow is still there, skills unchanged.
	await tap_node(vpc, lu.find_child("CancelButton", true, false))
	check("LU-09", screen_of(guild) == null and guild.find_child("List", true, false).is_visible_in_tree(), "back on the guild list")
	mira = row(guild, "mira")
	var chips := mira.find_child("Skills", true, false).get_children().map(func(c): return (c.get_child(0) as Label).text)
	check("LU-09", not ("Acrobatics 1" in chips) and mira.find_child("LevelUpButton", true, false) != null, "Mira unchanged: %s, arrow still shown" % [chips])

	# LU-10: Save commits and returns; Mira's arrow is gone (no pending left), Pim's stays.
	await tap_node(vpc, mira.find_child("LevelUpButton", true, false))
	lu = screen_of(guild)
	await tap_node(vpc, skill_row(lu, "Acrobatics"))
	await tap_node(vpc, lu.find_child("SaveButton", true, false))
	check("LU-10", screen_of(guild) == null and guild.find_child("List", true, false).is_visible_in_tree(), "back on the guild list")
	mira = row(guild, "mira")
	chips = mira.find_child("Skills", true, false).get_children().map(func(c): return (c.get_child(0) as Label).text)
	check("LU-10", "Acrobatics 1" in chips, "Mira now has Acrobatics 1: %s" % [chips])
	check("LU-10", arrow_ids(guild) == ["pim"], "arrow only on %s" % [arrow_ids(guild)])
	# Re-open on Pim: committed level shows as held (not draft).
	await tap_node(vpc, row(guild, "pim").find_child("LevelUpButton", true, false))
	lu = screen_of(guild)
	check("LU-10", states(skill_row(lu, "Persuasion")) == ["held", "held", "held"] and states(skill_row(lu, "Magic Items")) == ["held", "held", "empty"], "Pim circles Persuasion %s, Magic Items %s" % [states(skill_row(lu, "Persuasion")), states(skill_row(lu, "Magic Items"))])
	# Pim has Wis 13: Divine Spellcasting level 2 would need level 1 first, level 1 is allowed (Wis 13 >= 10).
	var rel := skill_row(lu, "Religion")
	check("LU-10", not rel.disabled, "Pim can take Religion 1 (Wis 13)")
	await tap_node(vpc, lu.find_child("CancelButton", true, false))

	# LU-11: tapping the arrow twice quickly opens one screen only.
	var pb: Button = row(guild, "pim").find_child("LevelUpButton", true, false)
	pb.pressed.emit()
	pb.pressed.emit()
	await process_frame
	check("LU-11", scene.find_children("LevelUpScreen", "", true, false).size() == 1, "one level-up screen after a double press")
	await tap_node(vpc, screen_of(guild).find_child("CancelButton", true, false))

	# LU-12: DEBUG control is present in this (debug) build, clearly labelled, with two buttons per row.
	var dbg := row(guild, "brakk").find_child("DebugControl", true, false)
	check("LU-12", OS.is_debug_build() and dbg != null and dbg.find_child("DebugLabel", true, false).text == "DEBUG", "DEBUG control on rows in a debug build")
	check("LU-12", dbg.find_child("DebugAttemptButton", true, false) != null and dbg.find_child("DebugSuccessButton", true, false) != null, "attempt and attempt+success buttons")

	# LU-13: an attempt without success adds one attempt, no level (Brakk starts at level 1, 0 and 0).
	await tap_node(vpc, row(guild, "brakk").find_child("DebugAttemptButton", true, false))
	var bt: String = row(guild, "brakk").find_child("ProgressLabel", true, false).text
	check("LU-13", bt == "Level 1 \u00b7 Missions: 1 attempted, 0 succeeded" and row(guild, "brakk").find_child("LevelUpButton", true, false) == null, "after one attempt: '%s', no arrow" % bt)

	# LU-14: one success gives level 2 (1 success needed at level 1) and the arrow; then 2 more successes give level 3 with 2 pending.
	await tap_node(vpc, row(guild, "brakk").find_child("DebugSuccessButton", true, false))
	bt = row(guild, "brakk").find_child("ProgressLabel", true, false).text
	check("LU-14", bt == "Level 2 \u00b7 Missions: 2 attempted, 1 succeeded" and row(guild, "brakk").find_child("LevelUpButton", true, false) != null, "after one success: '%s', arrow shown" % bt)
	await tap_node(vpc, row(guild, "brakk").find_child("DebugSuccessButton", true, false))
	await tap_node(vpc, row(guild, "brakk").find_child("DebugSuccessButton", true, false))
	bt = row(guild, "brakk").find_child("ProgressLabel", true, false).text
	check("LU-14", bt == "Level 3 \u00b7 Missions: 4 attempted, 3 succeeded", "after three successes: '%s'" % bt)
	await tap_node(vpc, row(guild, "brakk").find_child("LevelUpButton", true, false))
	lu = screen_of(guild)
	check("LU-14", pending_text(lu) == "Level-ups to spend: 2", "two unspent level-ups: '%s'" % pending_text(lu))
	# Brakk: Str 17, Int 10. Melee has level 2: level 3 needs Str 16. Take it, then Alchemy 1 (Int 10); a third is refused.
	await tap_node(vpc, skill_row(lu, "Combat: Melee Weapons"))
	check("LU-14", states(skill_row(lu, "Combat: Melee Weapons")) == ["held", "held", "draft"] and pending_text(lu) == "Level-ups to spend: 1", "Melee level 3 staged, 1 left")
	check("LU-14", not skill_row(lu, "Alchemy").disabled and skill_row(lu, "Deception").find_child("ReasonLabel", true, false).text == "Needs Cha 10 (has 7)", "Alchemy (Int 10) allowed; Deception greyed '%s'" % skill_row(lu, "Deception").find_child("ReasonLabel", true, false).text)
	await tap_node(vpc, skill_row(lu, "Alchemy"))
	check("LU-14", pending_text(lu) == "Level-ups to spend: 0" and skill_rows(lu).all(func(b): return b.disabled), "both spent, every row greyed")
	await tap_node(vpc, lu.find_child("SaveButton", true, false))
	check("LU-14", row(guild, "brakk").find_child("LevelUpButton", true, false) == null, "Brakk's arrow is gone after spending both")

	# LU-15: leaving the Guild tab with the level-up screen open drops the unsaved choice (same as Cancel).
	await tap_node(vpc, row(guild, "pim").find_child("LevelUpButton", true, false))
	lu = screen_of(guild)
	await tap_node(vpc, skill_row(lu, "Religion"))
	await tap_node(vpc, scene.get_node("%HiresTab"))
	await tap_node(vpc, scene.get_node("%GuildTab"))
	chips = row(guild, "pim").find_child("Skills", true, false).get_children().map(func(c): return (c.get_child(0) as Label).text)
	check("LU-15", screen_of(guild) == null and not ("Religion 1" in chips) and row(guild, "pim").find_child("LevelUpButton", true, false) != null, "unsaved choice dropped, list shown, Pim keeps the arrow")

	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
