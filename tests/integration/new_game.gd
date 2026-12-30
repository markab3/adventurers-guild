# Integration check: random New Game world, the intel visibility rule on the map and action pane, Holdings (cases NG-01..NG-06).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/new_game.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# The running game uses the MOCK world seed (MockData.WorldSeed = 119) until the New Game wiring card; with it the player starts in the
# Slums and Crimson Hand in Smiths, Silver Serpents in The Stretch, Iron Syndicate in Artisans District (checked by the unit
# tests' generator, which is deterministic per seed). Gather Intel raising intel is covered by the Core unit tests (WorldTests.cs):
# no MOCK roster character has the Gather Information skill, so it cannot be started through this UI.
# Owner statement asserted (docs/features/new-game.md): a level of intel is needed to know whether a rival controls a district.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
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

func select_district(vpc: SubViewport, scene: Control, id: String) -> void:
	scene.get_node("%MapTab").button_pressed = true
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	var d: Dictionary = districts[id]
	await tap(vpc, map.get_global_rect().position + map.MapToLocal(Vector2(d["label"][0], d["label"][1])))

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
	var pane: Control = scene.get_node("%ActionContent")

	# NG-01: the map has the 35 owner districts; the old 28-district MOCK ids (thieves_warren, the_warrens, noble_quarter ...) are gone.
	check("NG-01", districts.size() == 35 and not districts.has("thieves_warren") and not districts.has("the_warrens") and districts["slums"]["type"] == "Slums", "the 35-district Tor-Caelis map: no Thieves' Warren, no Warrens district, Slums is type Slums")

	# NG-02: the player's own starting district is known without any intel: control and territory are shown.
	await select_district(vpc, scene, "slums")
	var own: String = pane.find_child("ControlLabel", true, false).text
	check("NG-02", own == "Control 60  (territory)", "own district: '%s'" % own)
	var pips := pane.find_child("IntelPips", true, false)
	check("NG-02", pips.get_children().filter(func(p): return p.get_meta("on")).size() == 0, "starting intel is 0 even in the own district")

	# NG-03: a rival's starting district, a neutral district and the old HQ district are all unknown with no intel.
	for id in ["smiths", "the_stretch", "artisans_district", "market", "commons", "docks"]:
		await select_district(vpc, scene, id)
		var t: String = pane.find_child("ControlLabel", true, false).text
		check("NG-03", t == "Unknown: need intel" and pane.find_child("RivalNote", true, false) == null, "%s: '%s', no rival note" % [id, t])

	# NG-04: every district, known or not, lists Gather Intel as an open mission.
	for id in ["slums", "smiths", "pearl", "docks", "commons", "temple"]:
		await select_district(vpc, scene, id)
		var found := false
		for b in pane.find_children("*", "Button", true, false):
			if b.is_in_group("mission_row") and b.get_meta("mission") == "Gather Intel":
				found = not b.disabled and not b.get_meta("locked")
		check("NG-04", found, "%s lists Gather Intel, open" % id)

	# NG-05: Holdings shows exactly one holding, the Headquarters, in the player's starting district.
	scene.get_node("%HoldingsTab").button_pressed = true
	await process_frame
	await process_frame
	var holdings: Control = scene.get_node("%HoldingsScreen")
	var rows := holdings.find_children("Building_*", "Button", true, false)
	check("NG-05", rows.size() == 1 and rows[0].find_child("NameLabel", true, false).text == "Headquarters" and rows[0].find_child("DetailLabel", true, false).text == "Slums", "one holding, Headquarters, in Slums")

	# NG-06: no 'Thieves' Warren' text anywhere in the Holdings screen.
	var texts := []
	for l in holdings.find_children("*", "Label", true, false):
		texts.append(l.text)
	check("NG-06", not (" ".join(texts)).contains("Thieves"), "Holdings labels %s" % [texts])

	# NG-07: the maps folder holds the map files (file name = map id); each has a name, unique district ids and at least 20 districts;
	# "tor_caelis" (name "Tor-Caelis") is there. The old file name no longer exists. A file whose name starts with an underscore is
	# not a map (the city file template, docs/city-files.md), so it is skipped here like the game skips it.
	var files := Array(DirAccess.get_files_at("res://data/maps")).filter(func(f): return f.ends_with(".json") and not f.begins_with("_"))
	var ok7 := files.has("tor_caelis.json") and not FileAccess.file_exists("res://data/mock_city_districts.json")
	for f in files:
		var m: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://data/maps/" + f))
		var ids := {}
		for d in m["districts"]:
			ids[d["id"]] = true
		ok7 = ok7 and m["districts"].size() >= 20 and ids.size() == m["districts"].size() and str(m.get("name", "")) != ""
		if f == "tor_caelis.json":
			ok7 = ok7 and m["name"] == "Tor-Caelis"
	check("NG-07", ok7, "map files %s" % [files])

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
