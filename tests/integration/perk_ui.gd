# Integration check: the mission dialog's chance line shows a district perk line (cases PK-01..PK-05).
# Run from the repo root (after `godot --headless --path game --import` and `dotnet build game`):
#   godot --headless --path game --script "$PWD/tests/integration/perk_ui.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Card "Perk engine A" (docs/features/district-rewards.md): a perk belongs to the district HELD. Artisans District (MOCK +10 chance for
# Burglary and Heist anywhere) is held with the DEBUG control setter (debug builds); the Burglary dialog in The Heights then lists
# "Perk: Artisans District +10" in the success chance line, the chance is 10 higher, and the line is gone once control drops below the
# threshold. Numbers are MOCK. Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
const PERK_DISTRICT := "artisans_district"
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

func open_burglary(vpc: SubViewport, scene: Control, map: Control, district: Dictionary) -> bool:
	var pane: Control = scene.get_node("%ActionContent")
	var origin := map.get_global_rect().position
	await tap(vpc, origin + map.MapToLocal(Vector2(district["label"][0], district["label"][1])))
	for r in pane.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("mission_row")):
		if r.get_meta("mission") == "Burglary":
			await tap_node(vpc, r)
			return scene.find_child("MissionDialog", true, false) != null
	return false

func close_dialog(vpc: SubViewport, scene: Control) -> void:
	var dlg: Control = scene.find_child("MissionDialog", true, false)
	if dlg != null:
		await tap_node(vpc, dlg.find_child("CancelButton", true, false))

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
	# Intel 1 in The Heights so the missions are listed for the player there.
	screen.DebugSetIntel(WHERE)
	await process_frame

	# PK-01: perk district not held: the Burglary dialog has no perk line.
	var opened: bool = await open_burglary(vpc, scene, map, where)
	check("PK-01", opened, "Burglary dialog opened in The Heights")
	if not opened:
		print("RESULT: FAIL")
		quit(1)
		return
	var off := chance_text(scene)
	check("PK-01", off.begins_with("Success chance ") and not off.contains("Perk:"), "no perk line while Artisans District is not held: '%s'" % off)
	var off_pct := int(off.split("%")[0].trim_prefix("Success chance "))
	await close_dialog(vpc, scene)

	# PK-02: held (control 60 is at or above the threshold 50): the line shows and the chance is 10 higher.
	screen.DebugSetControl(PERK_DISTRICT, 60)
	await process_frame
	opened = await open_burglary(vpc, scene, map, where)
	check("PK-02", opened, "dialog opened again")
	var on := chance_text(scene)
	check("PK-02", on.contains("Perk: Artisans District +10"), "perk line in the chance line: '%s'" % on)
	var on_pct := int(on.split("%")[0].trim_prefix("Success chance "))
	check("PK-03", on_pct == min(100, off_pct + 10), "chance %d%% with the perk against %d%% without (clamped at 100)" % [on_pct, off_pct])
	await close_dialog(vpc, scene)

	# PK-04: one point below the threshold the perk is gone again.
	screen.DebugSetControl(PERK_DISTRICT, 49)
	await process_frame
	opened = await open_burglary(vpc, scene, map, where)
	var below := chance_text(scene)
	check("PK-04", opened and not below.contains("Perk:"), "no perk line at control 49: '%s'" % below)
	await close_dialog(vpc, scene)

	# PK-05: exactly at the threshold (50) the perk is on.
	screen.DebugSetControl(PERK_DISTRICT, 50)
	await process_frame
	opened = await open_burglary(vpc, scene, map, where)
	var at := chance_text(scene)
	check("PK-05", opened and at.contains("Perk: Artisans District +10"), "perk line at control 50: '%s'" % at)

	print("RESULT: %s" % ("PASS" if failures == 0 else "FAIL"))
	quit(1 if failures > 0 else 0)
