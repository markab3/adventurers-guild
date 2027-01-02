# Integration check: the mission dialog's chance line shows the Infamy and Intel terms of a stealthy mission (cases ST-01..ST-06).
# Run from the repo root (after `godot --headless --path game --import` and `dotnet build game`):
#   godot --headless --path game --script "$PWD/tests/integration/stealthy_ui.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner 2027-01-02: "Infamy makes stealthy missions harder. Intel makes them easier." Chosen readings (MOCK numbers, docs/features/mission-resolution.md):
# a stealthy mission (Burglary) takes -2 per infamy point and +4 per level of the player's intel in the district; Patrol (not stealthy) shows neither
# line. Infamy is set with the DEBUG setter (debug builds), intel with the DEBUG intel setter. Headless uses the dummy renderer: nodes, text and state are real.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
const WHERE := "the_heights"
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

func chance_text(scene: Control) -> String:
	var dlg: Control = scene.find_child("MissionDialog", true, false)
	if dlg == null:
		return "<no dialog>"
	return dlg.find_child("ChanceLabel", true, false).text

func open_mission(vpc: SubViewport, scene: Control, map: Control, district: Dictionary, mission: String) -> bool:
	var pane: Control = scene.get_node("%ActionContent")
	var origin := map.get_global_rect().position
	await tap(vpc, origin + map.MapToLocal(Vector2(district["label"][0], district["label"][1])))
	for r in pane.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("mission_row")):
		if r.get_meta("mission") == mission:
			await tap_node(vpc, r)
			return scene.find_child("MissionDialog", true, false) != null
	return false

func close_dialog(vpc: SubViewport, scene: Control) -> void:
	var dlg: Control = scene.find_child("MissionDialog", true, false)
	if dlg != null:
		await tap_node(vpc, dlg.find_child("CancelButton", true, false))

func pct(text: String) -> int:
	return int(text.split("%")[0].trim_prefix("Success chance "))

func _initialize() -> void:
	var districts: Array = JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]
	var where := {}
	for d in districts:
		if d["id"] == WHERE:
			where = d
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	var screen: Node = scene.get_node("%MapScreen")
	screen.DebugSetIntelLevel(WHERE, 1)   # intel 1: the missions are listed, and intel level 1 is +4
	screen.DebugSetInfamy(0)
	await process_frame

	# ST-01: Burglary (stealthy) at infamy 0 and intel 1: only the Intel line (a zero term is not listed).
	var opened: bool = await open_mission(vpc, scene, map, where, "Burglary")
	check("ST-01", opened, "Burglary dialog opened in The Heights")
	if not opened:
		print("RESULT: FAIL")
		quit(1)
		return
	var t := chance_text(scene)
	check("ST-01", not t.contains("Infamy") and t.contains("Intel +4 (level 1)"), "no infamy line at infamy 0 (a zero term is not listed), intel line at level 1: '%s'" % t)
	var base := pct(t)
	await close_dialog(vpc, scene)

	# ST-02: infamy 3, intel 2: "Infamy -6 (infamy 3)" and "Intel +8 (level 2)", chance = base - 6 + 4 (intel 2 against 1), within 0..100.
	screen.DebugSetInfamy(3)
	screen.DebugSetIntelLevel(WHERE, 2)
	await process_frame
	opened = await open_mission(vpc, scene, map, where, "Burglary")
	t = chance_text(scene)
	check("ST-02", opened and t.contains("Infamy -6 (infamy 3)") and t.contains("Intel +8 (level 2)"), "text at infamy 3, intel 2: '%s'" % t)
	check("ST-03", pct(t) == clamp(base - 6 + 4, 0, 100), "chance %d%% = %d%% at infamy 0, intel 1, less 6 plus 4 (clamped)" % [pct(t), base])
	await close_dialog(vpc, scene)

	# ST-04: the extremes: infamy 10 (-20) and intel 5 (+20).
	screen.DebugSetInfamy(10)
	screen.DebugSetIntelLevel(WHERE, 5)
	await process_frame
	opened = await open_mission(vpc, scene, map, where, "Burglary")
	t = chance_text(scene)
	check("ST-04", opened and t.contains("Infamy -20 (infamy 10)") and t.contains("Intel +20 (level 5)"), "text at infamy 10, intel 5: '%s'" % t)
	await close_dialog(vpc, scene)

	# ST-05: Patrol (not stealthy) shows neither line, at the same infamy and intel.
	opened = await open_mission(vpc, scene, map, where, "Patrol")
	t = chance_text(scene)
	check("ST-05", opened and not t.contains("Infamy") and not t.contains("Intel"), "no Infamy or Intel line on Patrol: '%s'" % t)
	check("ST-05", pct(t) == 50, "Patrol chance is the owner's formula only: '%s'" % t)
	await close_dialog(vpc, scene)

	# ST-06: infamy 10 and intel 0 lower a stealthy chance by 20 against infamy 0 and intel 0.
	screen.DebugSetInfamy(0)
	screen.DebugSetIntelLevel(WHERE, 0)
	await process_frame
	opened = await open_mission(vpc, scene, map, where, "Burglary")
	var zero := chance_text(scene)
	await close_dialog(vpc, scene)
	screen.DebugSetInfamy(10)
	opened = await open_mission(vpc, scene, map, where, "Burglary")
	var ten := chance_text(scene)
	check("ST-06", pct(ten) == max(0, pct(zero) - 20) and ten.contains("Infamy -20 (infamy 10)") and not ten.contains("Intel") and not zero.contains("Infamy") and not zero.contains("Intel"),
		"infamy 0 '%s' against infamy 10 '%s'" % [zero, ten])

	print("RESULT: %s" % ("PASS" if failures == 0 else "FAIL"))
	quit(1 if failures else 0)
