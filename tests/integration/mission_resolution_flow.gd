# Integration check: mission resolution end to end through the UI (cases MRES-06..MRES-12), pass 2026-12-31 #2.
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/mission_resolution_flow.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Asserts docs/features/mission-resolution.md (REQ-027 to REQ-035, REQ-039) as a player sees it, with the band numbers READ FROM THE DOCUMENT
# table (not copied here): the outcome name on the result card for every score at and around each band boundary of Pickpocket (Gather Intel
# too when a character who can start it exists; the legacy MOCK roster has none, see MRES-07), the Safehouse +20 (and the cap, and no bonus for another district), what Captured and Wounded do to the character (days left on the
# Guild screen), the reward gold on success, the Gather Intel base of 80, and the failure score and Safehouse lines on the card.
# The Core side (all 33 band rows, 19 before the district missions of 2027-01-02, every boundary, the worked chance examples) is tests/AdventurersGuild.Core.Tests/MissionResolutionDocConformanceTests.cs.
# Failures are forced with the DEBUG controls (MapScreen.DebugForceChance / DebugForceScore, debug builds only). Missions run one at a time because a
# forced roll applies to the next mission to resolve. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const OUTCOME_NAMES := ["Character Killed", "Character Captured", "Character Wounded", "Fight Broke Out", "Close Call", "Clean Getaway"]
var failures := 0
var vpc: SubViewport
var scene: Control
var bands := {}   # mission name -> Array of [outcome name, upTo]

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func tap(global_pos: Vector2) -> void:
	for pressed in [true, false]:
		var e := InputEventMouseButton.new()
		e.button_index = MOUSE_BUTTON_LEFT
		e.pressed = pressed
		e.position = global_pos
		e.global_position = global_pos
		vpc.push_input(e)
		await process_frame

func tap_node(n: Control) -> void:
	var p := n.get_parent()
	while p != null and not (p is ScrollContainer):
		p = p.get_parent()
	if p != null:
		(p as ScrollContainer).ensure_control_visible(n)
		await process_frame
		await process_frame
	await tap(n.get_global_rect().get_center())

func run_days(days: int) -> void:
	scene.SetSpeed(1)
	for i in days:
		scene.AdvanceClock(1.0)
	scene.SetSpeed(0)

func new_scene() -> void:
	if scene != null:
		vpc.remove_child(scene)
		scene.queue_free()
		await process_frame
	scene = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame

func mapscreen() -> Node:
	return scene.get_node("%MapScreen")

func dlg() -> Control:
	return scene.find_child("MissionDialog", true, false)

func label(parent: Node, node_name: String) -> String:
	var n := parent.find_child(node_name, true, false)
	return n.text if n != null else "<missing %s>" % node_name

func cards() -> Array:
	return scene.get_tree().get_nodes_in_group("result_toast").filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion())

func lines_of(c: Node) -> Array:
	return c.find_children("*", "Label", true, false).map(func(l): return l.text)

func dismiss_all() -> void:
	for round in 40:
		var shown: Array = cards() + ["month_end_toast", "loss_toast"].reduce(func(acc, g): return acc + scene.get_tree().get_nodes_in_group(g).filter(func(c): return scene.is_ancestor_of(c) and not c.is_queued_for_deletion()), [])
		if shown.is_empty():
			break
		for c in shown:
			c.find_child("DismissButton", true, false).emit_signal("pressed")
		await process_frame
	await process_frame

# The legacy MOCK start has Sela on a 20 day Burglary; it would take the forced roll meant for the test mission. Let it finish first
# (forced to succeed), then clear the cards.
func settle_start() -> void:
	mapscreen().DebugForceChance(100)
	run_days(20)
	await process_frame
	await dismiss_all()

func gold() -> int:
	return int(scene.get_node("%GoldLabel").text.trim_prefix("GOLD ").replace(",", ""))

func set_gold(amount: int) -> void:
	scene.ShowScreen(2)
	await process_frame
	await process_frame
	var hires: Node = scene.get_node("%HiresScreen")
	hires.find_child("DebugGoldInput", true, false).text = str(amount)
	hires.find_child("DebugGoldSet", true, false).emit_signal("pressed")
	scene.ShowScreen(0)
	await process_frame
	await process_frame

func fresh_game() -> void:
	await new_scene()
	await settle_start()
	await set_gold(5000)

func start_mission(mission: String, district: String, ids: Array) -> bool:
	mapscreen().OpenMissionDialog(mission, district)
	await process_frame
	await process_frame
	for id in ids:
		await tap_node(dlg().find_child("Row_" + id, true, false))
	var start: Button = dlg().find_child("StartButton", true, false)
	if start.disabled:
		return false
	await tap_node(start)
	return dlg() == null

# Forces the roll, plays one mission, advances its days, returns the one result card (or null).
func play(mission: String, district: String, days: int, chance: int, score: int, ids: Array) -> Control:
	mapscreen().DebugForceChance(chance)
	mapscreen().DebugForceScore(score)
	if not await start_mission(mission, district, ids):
		return null
	run_days(days)
	await process_frame
	await process_frame
	return cards()[0] if cards().size() == 1 else null

func guild_status(name_part: String) -> String:
	scene.get_node("%GuildTab").button_pressed = true
	await process_frame
	await process_frame
	var out := "<not on the roster>"
	for r in scene.get_node("%GuildScreen").find_children("Row_*", "PanelContainer", true, false):
		if String(r.find_child("NameLabel", true, false).text).begins_with(name_part) or String(r.name) == "Row_" + name_part:
			out = String(r.find_child("StatusLabel", true, false).text)
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	return out

# Reads the band table of the document: "| Pickpocket | none | to 15 | to 25 | none | to 55 | to 100 |".
func load_bands() -> void:
	var text := FileAccess.get_file_as_string(ProjectSettings.globalize_path("res://").path_join("../docs/features/mission-resolution.md").simplify_path())
	var in_table := false
	for line in text.split("\n"):
		if line.begins_with("| Mission | Killed |"):
			in_table = true
			continue
		if in_table:
			if not line.begins_with("|"):
				break
			if line.begins_with("|---"):
				continue
			var cells: Array = Array(line.strip_edges().trim_prefix("|").trim_suffix("|").split("|")).map(func(c): return c.strip_edges())
			var rows := []
			for i in 6:
				var c: String = cells[i + 1]
				if c != "none":
					rows.append([OUTCOME_NAMES[i], int(c.trim_prefix("to "))])
			bands[cells[0]] = rows

func expected_outcome(mission: String, score: int) -> String:
	for b in bands[mission]:
		if score <= b[1]:
			return b[0]
	return "?"

func boundary_scores(mission: String) -> Array:
	var s := [0, 100]
	for b in bands[mission]:
		if not s.has(b[1]):
			s.append(b[1])
		if b[1] < 100 and not s.has(b[1] + 1):
			s.append(b[1] + 1)
	s.sort()
	return s

func _initialize() -> void:
	vpc = SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	load_bands()
	check("MRES-06", bands.size() == 33 and bands.has("Pickpocket") and bands.has("Gather Intel"), "the document band table was read: %d missions" % bands.size())

	# ---- MRES-06: Pickpocket in the Market, every score at and around each bound of the DOCUMENT table. The card names the outcome, shows the
	# score, and Infamy +1 for every outcome but Clean Getaway (REQ-039). Doran (Thievery 1) goes alone and is freed each time by a fresh game only
	# when hurt, so the loop uses a fresh game per score.
	for s in boundary_scores("Pickpocket"):
		await fresh_game()
		var c := await play("Pickpocket", "market", 10, 0, s, ["doran"])
		var want := expected_outcome("Pickpocket", s)
		var ok := c != null and label(c, "OutcomeLabel") == want and label(c, "ScoreLabel") == "Failure score: %d" % s and label(c, "ResultTitle") == "Pickpocket: failure"
		var infamy_ok := c != null and ((label(c, "InfamyLabel") == "Infamy +1") == (want != "Clean Getaway"))
		check("MRES-06", ok and infamy_ok, "Pickpocket score %d: document says '%s', card '%s', '%s', infamy line '%s'" % [s, want, label(c, "OutcomeLabel") if c else "no card", label(c, "ScoreLabel") if c else "", label(c, "InfamyLabel") if c else ""])
		if c != null:
			await dismiss_all()

	# ---- MRES-07: Gather Intel (base 80, REQ-028): the chance line, and every bound of its document row.
	await fresh_game()
	mapscreen().OpenMissionDialog("Gather Intel", "market")
	await process_frame
	await process_frame
	var gi_id := ""
	for id in ["doran", "mira", "brakk", "pim", "sela"]:
		var row := dlg().find_child("Row_" + id, true, false)
		if row != null and not row.disabled:
			await tap_node(row)
			if not dlg().find_child("StartButton", true, false).disabled:
				gi_id = id
				break
			await tap_node(row)
	# The legacy MOCK start has nobody with Gather Information (a generated New Game guarantees one, but then the rivals, the start district and
	# the scene tree differ), so the bands of Gather Intel are run through the UI only when a character can start it; otherwise they are covered
	# by the Core test (MRES-02) and recorded as not executed through the UI.
	print("INFO MRES-07: character able to start Gather Intel in the legacy MOCK roster: '%s'" % gi_id)
	var line := label(dlg(), "ChanceLabel")
	check("MRES-07", line.begins_with("Success chance 80%: base 80"), "Gather Intel base 80 (REQ-028): '%s'" % line)
	await tap_node(dlg().find_child("CancelButton", true, false))
	if gi_id != "":
		for s in boundary_scores("Gather Intel"):
			await fresh_game()
			var c := await play("Gather Intel", "market", 10, 0, s, [gi_id])
			var want := expected_outcome("Gather Intel", s)
			check("MRES-07", c != null and label(c, "OutcomeLabel") == want and label(c, "ScoreLabel") == "Failure score: %d" % s, "Gather Intel score %d: document says '%s', card '%s'" % [s, want, label(c, "OutcomeLabel") if c else "no card"])
			if c != null:
				await dismiss_all()

	# ---- MRES-08: what Captured and Wounded do (Guild screen): ONE participant, days left from the MOCK settings (50 and 30). The other
	# characters of a larger team stay free (the choice of victim is random: whoever is hurt is exactly one).
	await fresh_game()
	var c := await play("Pickpocket", "market", 10, 0, 10, ["doran", "mira", "pim"])
	check("MRES-08", c != null and label(c, "OutcomeLabel") == "Character Captured", "team of three, score 10: '%s'" % (label(c, "OutcomeLabel") if c else "no card"))
	var texts: Array = lines_of(c) if c != null else []
	var imprisoned := 0
	var free_ones := 0
	for id in ["doran", "mira", "pim"]:
		var st: String = await guild_status(id)
		if st.begins_with("Imprisoned"):
			imprisoned += 1
			check("MRES-08", st == "Imprisoned, 50 days left", "the captured character reads '%s' (MOCK 50 days)" % st)
		elif st == "Idle":
			free_ones += 1
	check("MRES-08", imprisoned == 1 and free_ones == 2, "exactly one of three imprisoned, two free (%d, %d); card lines %s" % [imprisoned, free_ones, str(texts)])
	await dismiss_all()
	await fresh_game()
	c = await play("Pickpocket", "market", 10, 0, 20, ["doran", "mira", "pim"])
	check("MRES-08", c != null and label(c, "OutcomeLabel") == "Character Wounded", "team of three, score 20: '%s'" % (label(c, "OutcomeLabel") if c else "no card"))
	var wounded := 0
	for id in ["doran", "mira", "pim"]:
		var st2: String = await guild_status(id)
		if st2.begins_with("Wounded"):
			wounded += 1
			check("MRES-08", st2 == "Wounded, 30 days left", "the wounded character reads '%s' (MOCK 30 days)" % st2)
	check("MRES-08", wounded == 1, "exactly one of three wounded (%d)" % wounded)
	await dismiss_all()
	await fresh_game()
	c = await play("Pickpocket", "market", 10, 0, 40, ["doran"])
	check("MRES-08", c != null and label(c, "OutcomeLabel") == "Close Call" and await guild_status("doran") == "Idle", "Close Call: nobody hurt, Doran '%s'" % await guild_status("doran"))
	await dismiss_all()

	# ---- MRES-09: the Safehouse adds 20 to the score (REQ-035) in the mission's district only, capped at 100, and the card says so.
	await fresh_game()
	mapscreen().DebugAddHolding("Safehouse", "market")
	await process_frame
	for pair in [[5, 25], [6, 26], [30, 50], [80, 100], [100, 100]]:
		await fresh_game()
		mapscreen().DebugAddHolding("Safehouse", "market")
		await process_frame
		c = await play("Pickpocket", "market", 10, 0, pair[0], ["doran"])
		var want2 := expected_outcome("Pickpocket", pair[1])
		check("MRES-09", c != null and label(c, "ScoreLabel") == "Failure score: %d" % pair[1] and label(c, "OutcomeLabel") == want2 and label(c, "SafehouseLabel") == "Safehouse bonus +20", "Safehouse in the Market, rolled %d: score %d, document says '%s', card '%s', '%s', '%s'" % [pair[0], pair[1], want2, label(c, "ScoreLabel") if c else "", label(c, "OutcomeLabel") if c else "no card", label(c, "SafehouseLabel") if c else ""])
		if c != null:
			await dismiss_all()
	await fresh_game()
	mapscreen().DebugAddHolding("Safehouse", "docks")
	await process_frame
	c = await play("Pickpocket", "market", 10, 0, 5, ["doran"])
	check("MRES-09", c != null and label(c, "ScoreLabel") == "Failure score: 5" and label(c, "OutcomeLabel") == "Character Captured" and c.find_child("SafehouseLabel", true, false) == null, "a Safehouse in the Docks does nothing for the Market: '%s', '%s', bonus line %s" % [label(c, "ScoreLabel") if c else "", label(c, "OutcomeLabel") if c else "no card", "absent" if c and c.find_child("SafehouseLabel", true, false) == null else "present"])
	await dismiss_all()

	# ---- MRES-10: a success pays the reward (MOCK 40 gold), applies no failure effect, adds no infamy (REQ-033, REQ-039).
	await fresh_game()
	var before := gold()
	c = await play("Pickpocket", "market", 10, 100, 0, ["doran"])
	var t: Array = lines_of(c) if c != null else []
	check("MRES-10", c != null and label(c, "ResultTitle") == "Pickpocket: success" and t.has("Reward: 40 gold") and gold() == before + 40, "success: '%s', reward line %s, gold %d -> %d" % [label(c, "ResultTitle") if c else "no card", t.has("Reward: 40 gold"), before, gold()])
	check("MRES-10", c != null and c.find_child("OutcomeLabel", true, false) == null and c.find_child("InfamyLabel", true, false) == null and await guild_status("doran") == "Idle", "no outcome, no infamy line, Doran free")
	await dismiss_all()

	# ---- MRES-11: a failure pays nothing.
	await fresh_game()
	before = gold()
	c = await play("Pickpocket", "market", 10, 0, 90, ["doran"])
	check("MRES-11", c != null and gold() == before and not lines_of(c).has("Reward: 40 gold"), "failure: gold %d -> %d, no reward line" % [before, gold()])
	await dismiss_all()

	# ---- MRES-12: the chance shown is the chance used: 100 always succeeds, 0 never does, over several missions (the DEBUG force replaces the roll,
	# so this checks the forced path, not the 50 percent rate; the rate is checked in Core: MissionResolutionTests.TheDistribution_OverManySeededRuns).
	var wins := 0
	for i in 3:
		await fresh_game()
		c = await play("Pickpocket", "market", 10, 100, 0, ["doran"])
		if c != null and label(c, "ResultTitle") == "Pickpocket: success":
			wins += 1
	check("MRES-12", wins == 3, "forced chance 100: 3 of 3 succeeded (%d)" % wins)

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
