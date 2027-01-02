# Integration check: lose condition "no characters left": dissolved popover, back to the title, fresh New Game (cases LC-01..LC-15).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/lose_condition.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Uses the REAL scene flow: the title scene is loaded as the current scene, New Game is pressed (change_scene_to_file to
# res://scenes/main.tscn), the popover's OK changes the scene back to the title. Time is advanced with Main.AdvanceClock (what
# Main._Process calls) while no frame is awaited, so real time never leaks into the game clock.
# Owner statement asserted (docs/features/victory-and-rivals.md): when the guild runs out of characters a popover says exactly
# "You no longer have any more characters and your guild is dissolved." with an OK button, and OK goes back to the main menu
# (the Underhanded Empire title screen). Gold, wages, seeds and the roster are MOCK (game/scripts/mock/MockData.cs).
# The DEBUG controls on the Hires screen (debug builds only, marked for removal) set gold 0 and shrink the roster.
# Not covered here (needs a device): the Android back button, how the popover looks on a phone.
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const LC_SEED := 7
const MESSAGE := "You no longer have any more characters and your guild is dissolved."
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames(n: int = 3) -> void:
	for i in n:
		await process_frame

func rows(screen: Node, prefix: String) -> Array:
	return screen.find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with(prefix) and not c.is_queued_for_deletion())

func run_days(scene: Node, days: int) -> void:
	scene.SetSpeed(1)
	for i in days:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)

func cards_now(scene: Node, group: String) -> Array:
	return scene.get_tree().get_nodes_in_group(group).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func popover(scene: Node) -> Node:
	return scene.get_node_or_null("DissolvedPopover")

func income_on_card(scene: Node) -> int:
	# Gold the month-end card lists as district income (lines like "Market: +25 gold"; the New Game start district may pay MOCK income, card: rival world rules).
	var total := 0
	for c in cards_now(scene, "month_end_toast"):
		for l in c.find_children("*", "Label", true, false):
			if ": +" in l.text and l.text.ends_with(" gold"):
				total += int(l.text.get_slice(": +", 1).get_slice(" ", 0).replace(",", ""))
	return total

func gold_status(scene: Node) -> int:
	return int(scene.get_node("%GoldLabel").text.trim_prefix("GOLD ").replace(",", ""))

func guild_count(scene: Node) -> int:
	return rows(scene.get_node("%GuildScreen"), "Row_").size()

func press(n: Node) -> void:
	n.emit_signal("pressed")
	await frames(2)

# A real left click (press, release) pushed into a SubViewport.
func vp_tap(vpc: SubViewport, pos: Vector2) -> void:
	for pressed in [true, false]:
		var e := InputEventMouseButton.new()
		e.button_index = MOUSE_BUTTON_LEFT
		e.pressed = pressed
		e.position = pos
		e.global_position = pos
		vpc.push_input(e)
		await process_frame
	await process_frame

func start_new_game() -> Node:
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	var title := current_scene
	title.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	current_scene.find_child("StartButton", true, false).emit_signal("pressed")   # the New Game settings screen
	await frames()
	return current_scene

func _initialize() -> void:
	var cfg_quit_before: bool = quit_on_go_back

	# LC-01: a normal game: no popover, 1 January 1312, two characters (the default), 160 gold.
	root.size = Vector2i(390, 844)   # the headless window starts with size 0: give the UI a phone-sized screen so touches have somewhere to land
	var scene := await start_new_game()
	# A fixed seed keeps the start district the same every run: a random start district that pays gold at month end (Docks) would pay the lone character's wage and LC-03 would not see a dissolved guild.
	current_scene.get_node("%MapScreen").DebugNewGame(LC_SEED)
	await frames()
	scene = current_scene
	await frames()
	var guild: Control = scene.get_node("%GuildScreen")
	var hires: Control = scene.get_node("%HiresScreen")
	scene.ShowScreen(1)
	await frames()
	check("LC-01", scene.name == "Main" and popover(scene) == null and not scene.GameOver and scene.DateText == "1 January 1312" and guild_count(scene) == 2 and gold_status(scene) == 160,
		"%s, popover absent, date '%s', %d characters, status '%s'" % [scene.name, scene.DateText, guild_count(scene), scene.get_node("%GoldLabel").text])

	# LC-02: one character is left (debug 'Keep one'): not dissolved, no popover, the clock still runs.
	scene.ShowScreen(2)
	await frames()
	await press(hires.find_child("DebugRosterOne", true, false))
	scene.ShowScreen(1)
	await frames()
	scene.SetSpeed(1)
	check("LC-02", guild_count(scene) == 1 and popover(scene) == null and not scene.GameOver and scene.get_node("%TimeControls").SpeedValue == 1,
		"%d character left, popover absent, game not over, speed still Play" % guild_count(scene))
	scene.SetSpeed(0)

	# LC-03: that last character is dropped at month end (no gold): month-end card first, the popover is NOT there yet.
	scene.ShowScreen(2)
	await frames()
	hires.find_child("DebugGoldInput", true, false).text = "0"
	await press(hires.find_child("DebugGoldSet", true, false))
	# The Headquarters grants 80 gold a month (owner 2026-12-30), enough to pay a lone character, so the pay drop needs the Headquarters gone.
	scene.get_node("%MapScreen").DebugLoseHeadquarters()
	run_days(scene, 31)   # 1 January -> 1 February
	await frames()
	check("LC-03", scene.DateText == "1 February 1312" and scene.GameOver and gold_status(scene) == income_on_card(scene), "date '%s', game over, gold %d" % [scene.DateText, gold_status(scene)])
	var toasts: Control = scene.get_node("%ResultToasts")
	# Any mission result card (none expected: the lone character left the mission) sits before the month-end card.
	var shown := cards_now(scene, "result_toast")
	check("LC-03", shown.is_empty() and cards_now(scene, "month_end_toast").size() == 1 and popover(scene) == null,
		"%d mission cards, one month-end card showing, popover waits (absent)" % shown.size())
	if cards_now(scene, "month_end_toast").is_empty():
		print("RESULT: FAIL (no month-end card after the month end, cannot continue)")
		quit(1)
		return
	var card: Control = cards_now(scene, "month_end_toast")[0]
	check("LC-03", card.find_child("EmptyLine", true, false) != null and card.find_child("EmptyLine", true, false).text == "The guild has no characters left.", "the card says the guild has no characters left")

	# LC-04: clock forced to Paused, locked: time buttons and code cannot start it; the date does not move.
	var tc: Node = scene.get_node("%TimeControls")
	var date_before: String = scene.DateText
	scene.SetSpeed(2)
	for b in ["PlayButton", "FastButton"]:
		tc.find_child(b, true, false).emit_signal("pressed")
	await frames()
	scene.AdvanceClock(1.0)
	scene.AdvanceClock(1.0)
	check("LC-04", tc.SpeedValue == 0 and scene.DateText == date_before and tc.find_child("PauseButton", true, false).button_pressed and not tc.find_child("PlayButton", true, false).button_pressed,
		"speed %d after Play/2x presses and SetSpeed(2); date '%s' (was '%s'); Pause shown selected" % [tc.SpeedValue, scene.DateText, date_before])

	# LC-05: dismissing the month-end card shows the popover with the exact text, one OK button of at least 44 px.
	await press(card.find_child("DismissButton", true, false))
	await frames()
	var pop := popover(scene)
	check("LC-05", pop != null and scene.PopoverShowing, "popover shows right after the month-end card is dismissed")
	var label: Label = pop.find_child("MessageLabel", true, false)
	var ok: Button = pop.find_child("OkButton", true, false)
	var buttons := pop.find_children("*", "Button", true, false)
	check("LC-05", label.text == MESSAGE, "text is exactly '%s'" % label.text)
	check("LC-05", buttons.size() == 1 and ok.text == "OK" and ok.size.y >= 44.0 and ok.get_global_rect().size.x >= 44.0,
		"%d button 'OK', %s px" % [buttons.size(), ok.size])

	# LC-06: modal: the popover is the last child, covers the whole screen, its scrim stops touches; a real tap on the Play glyph does nothing.
	var scrim: Control = pop.find_child("Scrim", true, false)
	check("LC-06", scene.get_child(scene.get_child_count() - 1) == pop and scrim.mouse_filter == Control.MOUSE_FILTER_STOP and pop.mouse_filter == Control.MOUSE_FILTER_STOP
		and pop.get_global_rect() == scene.get_global_rect() and scrim.get_global_rect() == scene.get_global_rect(),
		"popover last child (over everything), covers the scene %s with the scrim %s (scene %s), both stop the mouse" % [pop.get_global_rect(), scrim.get_global_rect(), scene.get_global_rect()])
	check("LC-06", pop.get_global_rect().size.x >= 390.0 and pop.get_global_rect().size.y >= 844.0, "the popover is the size of the phone screen")
	# (Real touches under the scrim are pushed in LC-15, in a SubViewport: the headless root window does not deliver pushed input.)

	# LC-07: no further month-end: more game days pass nothing (speed locked at 0, and the clock itself would not run).
	check("LC-07", toasts.QueuedMonthCardCount() == 0 and cards_now(scene, "month_end_toast").is_empty() and cards_now(scene, "result_toast").is_empty(), "no new result cards while the popover shows")

	# LC-08: Android back does nothing while the popover shows (the tree does not quit on go-back).
	check("LC-08", quit_on_go_back == false, "SceneTree.quit_on_go_back is false while the popover shows (was %s)" % cfg_quit_before)

	# LC-09: OK returns to the title screen: Underhanded Empire, New Game and Continue Game.
	await press(ok)
	await frames()
	var title := current_scene
	check("LC-09", title != null and title.name == "Title" and title.find_child("TitleLabel", true, false).text == "Underhanded Empire"
		and title.find_child("NewGameButton", true, false) != null and title.find_child("ContinueButton", true, false) != null,
		"current scene '%s' with title '%s', New Game and Continue Game" % [title.name if title else "<none>", title.find_child("TitleLabel", true, false).text if title else ""])
	check("LC-09", quit_on_go_back == cfg_quit_before, "go-back behaviour restored on the title (%s)" % quit_on_go_back)

	# LC-10: Continue Game stays a no-op.
	title.find_child("ContinueButton", true, false).emit_signal("pressed")
	await frames()
	check("LC-10", current_scene == title and current_scene.name == "Title", "Continue Game did nothing: still on the title")

	# LC-11: New Game afterwards starts a FRESH game: gold, roster, date, clock, hires, no cards, no popover.
	title.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	current_scene.find_child("StartButton", true, false).emit_signal("pressed")   # the New Game settings screen
	await frames()
	scene = current_scene
	guild = scene.get_node("%GuildScreen")
	hires = scene.get_node("%HiresScreen")
	scene.ShowScreen(1)
	await frames()
	tc = scene.get_node("%TimeControls")
	check("LC-11", scene.name == "Main" and popover(scene) == null and not scene.GameOver, "%s, popover absent, game not over" % scene.name)
	check("LC-11", gold_status(scene) == 160 and guild_count(scene) == 2 and scene.DateText == "1 January 1312",
		"gold %d, %d characters, date '%s'" % [gold_status(scene), guild_count(scene), scene.DateText])
	scene.ShowScreen(2)
	await frames()
	check("LC-11", rows(hires, "Hire_").size() == 3 and tc.SpeedValue == 0 and cards_now(scene, "month_end_toast").is_empty() and cards_now(scene, "result_toast").is_empty(),
		"%d candidates, speed %d, no result cards" % [rows(hires, "Hire_").size(), tc.SpeedValue])
	# The clock and time buttons work again in the fresh game.
	tc.find_child("PlayButton", true, false).emit_signal("pressed")
	await frames()
	scene.AdvanceClock(1.0)
	check("LC-11", tc.SpeedValue == 1 and scene.DateText == "2 January 1312", "Play works again: speed %d, date '%s'" % [tc.SpeedValue, scene.DateText])
	scene.SetSpeed(0)

	# LC-12: the debug 'Empty roster' control on a fresh game: popover at once (no month-end card), clock paused.
	await press(hires.find_child("DebugRosterEmpty", true, false))
	await frames()
	check("LC-12", scene.GameOver and popover(scene) != null and popover(scene).find_child("MessageLabel", true, false).text == MESSAGE and tc.SpeedValue == 0,
		"popover shown immediately with the exact text, speed %d" % tc.SpeedValue)

	# LC-13: hiring is impossible after dissolution (forced press on a Hire button): roster and gold unchanged.
	var gold0 := gold_status(scene)
	var hire_rows := rows(hires, "Hire_")
	if not hire_rows.is_empty():
		hire_rows[0].find_child("HireButton", true, false).emit_signal("pressed")
		await frames()
	scene.ShowScreen(1)
	await frames()
	check("LC-13", guild_count(scene) == 0 and gold_status(scene) == gold0, "forced Hire press after game over: %d characters, gold %d (was %d)" % [guild_count(scene), gold_status(scene), gold0])

	# LC-14: OK again returns to the title, and a third New Game is fresh as well.
	await press(popover(scene).find_child("OkButton", true, false))
	await frames()
	check("LC-14", current_scene.name == "Title", "OK on a debug-triggered popover returns to the title")
	current_scene.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	current_scene.find_child("StartButton", true, false).emit_signal("pressed")   # the New Game settings screen
	await frames()
	scene = current_scene
	scene.ShowScreen(1)
	await frames()
	check("LC-14", scene.name == "Main" and popover(scene) == null and guild_count(scene) == 2 and gold_status(scene) == 160 and scene.DateText == "1 January 1312",
		"third game: %d characters, gold %d, date '%s'" % [guild_count(scene), gold_status(scene), scene.DateText])

	# LC-15: real touches. The same Main in a phone-sized SubViewport: a tap on the Play glyph works in a normal game and is
	# swallowed by the scrim once the popover shows (also for the Guild tab and for the map area behind it).
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var main2: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(main2)
	await frames()
	var tc2: Node = main2.get_node("%TimeControls")
	var play: Button = tc2.find_child("PlayButton", true, false)
	await vp_tap(vpc, play.get_global_rect().get_center())
	check("LC-15", tc2.SpeedValue == 1 and play.button_pressed, "before game over a real tap on Play selects it (speed %d)" % tc2.SpeedValue)
	await vp_tap(vpc, tc2.find_child("PauseButton", true, false).get_global_rect().get_center())
	main2.ShowScreen(2)
	await frames()
	await press(main2.get_node("%HiresScreen").find_child("DebugRosterEmpty", true, false))
	await frames()
	main2.ShowScreen(0)
	await frames()
	check("LC-15", popover(main2) != null and tc2.SpeedValue == 0, "popover shown after the debug empty-roster press, speed %d" % tc2.SpeedValue)
	await vp_tap(vpc, play.get_global_rect().get_center())
	check("LC-15", tc2.SpeedValue == 0 and not play.button_pressed, "a real tap on the Play glyph under the scrim: speed %d, Play not pressed" % tc2.SpeedValue)
	await vp_tap(vpc, tc2.find_child("FastButton", true, false).get_global_rect().get_center())
	check("LC-15", tc2.SpeedValue == 0, "a real tap on the 2x glyph under the scrim: speed %d" % tc2.SpeedValue)
	var tab_before: bool = main2.get_node("%GuildScreen").visible
	await vp_tap(vpc, main2.get_node("%GuildTab").get_global_rect().get_center())
	check("LC-15", main2.get_node("%GuildScreen").visible == tab_before and main2.get_node("%MapScreen").visible, "a real tap on the Guild tab under the scrim: still on the Map")
	var okb: Button = popover(main2).find_child("OkButton", true, false)
	check("LC-15", okb.get_global_rect().size.y >= 44.0 and okb.get_global_rect().size.x >= 44.0 and popover(main2).get_global_rect().size == Vector2(390, 844),
		"OK button %s px, popover covers %s" % [okb.get_global_rect().size, popover(main2).get_global_rect().size])
	vpc.queue_free()
	await frames()

	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(0 if failures == 0 else 1)
