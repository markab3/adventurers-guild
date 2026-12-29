# Integration check: mission rules the owner stated (REQ-001, REQ-002) driven through the real UI (cases MI-01..MI-06).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/missions_reqs.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Districts, control values, characters and mission lock flags are MOCK placeholders (game/scripts/mock/MockData.cs).
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/mock_city_districts.json"
var failures := 0
var districts := {}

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

func select_district(vpc: SubViewport, scene: Control, id: String) -> Dictionary:
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()   # whole city in view so every label point is on screen
	var pane: Control = scene.get_node("%ActionContent")
	var d: Dictionary = districts[id]
	await tap(vpc, map.get_global_rect().position + map.MapToLocal(Vector2(d["label"][0], d["label"][1])))
	var rows := {}
	for b in pane.find_children("*", "Button", true, false):
		if b.is_in_group("mission_row"):
			rows[b.get_meta("mission")] = b
	return rows

func dialog(scene: Control) -> Control:
	return scene.find_child("MissionDialog", true, false)

func _initialize() -> void:
	for d in JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]:
		districts[d["id"]] = d
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame

	# MI-01: a Pickpocketing-1 character (Doran, the boundary level) can be assigned to Pickpocket in the market.
	var rows := await select_district(vpc, scene, "market_square")
	check("MI-01", rows.has("Pickpocket") and not rows["Pickpocket"].disabled, "Pickpocket row present and enabled in the market")
	await tap_node(vpc, rows["Pickpocket"])
	var dlg := dialog(scene)
	check("MI-01", dlg != null, "dialog opened")
	if dlg == null:
		print("RESULT: FAIL")
		quit(1)
		return
	var doran: Button = dlg.find_child("Row_doran", true, false)
	check("MI-01", not doran.disabled and doran.find_child("ReasonLabel", true, false) == null, "Doran (Pickpocketing 1) enabled, no reason")
	await tap_node(vpc, doran)
	var send: Button = dlg.find_child("SendButton", true, false)
	check("MI-01", doran.button_pressed and not send.disabled, "Doran selected, Send enabled")
	await tap_node(vpc, send)
	check("MI-01", dialog(scene) == null, "Send closed the dialog")

	# MI-01b: the sent character is Away afterwards and is refused for any other mission (away rule).
	await tap_node(vpc, rows["Gather Intel"])
	dlg = dialog(scene)
	var d2: Button = dlg.find_child("Row_doran", true, false)
	var band = d2.find_child("ReasonLabel", true, false)
	check("MI-01b", d2.disabled and band != null and band.text == "Away on a mission: Pickpocket, Market Square", "Doran away for Gather Intel: '%s'" % (band.text if band else "<none>"))
	await tap_node(vpc, d2)
	check("MI-01b", not d2.button_pressed and dlg.find_child("SendButton", true, false).disabled, "tapping the greyed row selects nothing, Send stays disabled")
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))

	# MI-02: Pickpocketing level 0 (Brakk) is refused for Pickpocket and cannot be sent.
	await tap_node(vpc, rows["Pickpocket"])
	dlg = dialog(scene)
	var brakk: Button = dlg.find_child("Row_brakk", true, false)
	var br = brakk.find_child("ReasonLabel", true, false)
	check("MI-02", brakk.disabled and br != null and br.text == "Needs Pickpocketing 1+ (has 0)", "Brakk refused: '%s'" % (br.text if br else "<none>"))
	await tap_node(vpc, brakk)
	check("MI-02", not brakk.button_pressed and dlg.find_child("SendButton", true, false).disabled, "tap on the refused row selects nothing, Send disabled")
	# Same character is fine for a mission with no stated skill rule (no invented thresholds).
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))
	await tap_node(vpc, rows["Gather Intel"])
	dlg = dialog(scene)
	check("MI-02", not dlg.find_child("Row_brakk", true, false).disabled, "Brakk is eligible for Gather Intel (no stated rule)")
	await tap_node(vpc, dlg.find_child("CancelButton", true, false))

	# MI-03: Pickpocket needs no minimum control: unlocked in districts at control 0, 18, 72, 95 (MOCK values).
	for id in ["graveyard", "market_square", "slums"]:
		var r := await select_district(vpc, scene, id)
		check("MI-03 " + id, r.has("Pickpocket") and not r["Pickpocket"].disabled and not r["Pickpocket"].get_meta("locked"), "Pickpocket unlocked (district control per MOCK file)")
	# Dialog can be opened from a control-0 district too.
	var gr := await select_district(vpc, scene, "graveyard")
	await tap_node(vpc, gr["Pickpocket"])
	dlg = dialog(scene)
	check("MI-03 graveyard", dlg != null and dlg.find_child("Row_mira", true, false) != null and not dlg.find_child("Row_mira", true, false).disabled, "dialog opens at control 0 and offers an eligible character")
	if dlg != null:
		await tap_node(vpc, dlg.find_child("CancelButton", true, false))

	# MI-05: Shakedown in the market is locked at control 18 and does not open the dialog (REQ-002, value of 'high' TBD).
	rows = await select_district(vpc, scene, "market_square")
	var sk: Button = rows["Shakedown"]
	check("MI-05", sk.disabled and sk.get_meta("locked"), "Shakedown locked at the market's control")
	await tap_node(vpc, sk)
	check("MI-05", dialog(scene) == null, "tapping locked Shakedown opens nothing")

	# MI-04 observation (spec undefined): which districts offer Pickpocket.
	var offered := []
	for id in districts:
		var r2 := await select_district(vpc, scene, id)
		if r2.has("Pickpocket"):
			offered.append(id)
	print("INFO MI-04: Pickpocket offered in %d of %d districts (spec only names the market as the example): %s" % [offered.size(), districts.size(), offered])

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
