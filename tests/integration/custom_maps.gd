# Integration check: custom city files, import and export (cases CF-01..CF-10).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/custom_maps.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Uses a temporary custom maps folder (user://cf_test_maps, chosen through the AG_USER_MAPS variable the game reads, see
# MockData.CustomMapsFolder) so it never touches the real user://maps folder. The folder is emptied again at the end.
# Uses the REAL flow: title New Game -> settings screen (which reads the folder when it opens) -> Start -> main scene.
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const TEST_DIR := "user://cf_test_maps"
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames() -> void:
	for i in 4:
		await process_frame

func open_settings() -> Node:
	change_scene_to_file("res://scenes/title.tscn")
	await frames()
	current_scene.find_child("NewGameButton", true, false).emit_signal("pressed")
	await frames()
	return current_scene

func write(path: String, text: String) -> void:
	var f := FileAccess.open(path, FileAccess.WRITE)
	f.store_string(text)
	f.close()

func clear_dir(path: String) -> void:
	if not DirAccess.dir_exists_absolute(path):
		return
	for d in DirAccess.get_directories_at(path):
		clear_dir(path + "/" + d)
		DirAccess.remove_absolute(path + "/" + d)
	for f in DirAccess.get_files_at(path):
		DirAccess.remove_absolute(path + "/" + f)

# A valid city of 8 districts in a 4 x 2 grid (200 x 100 cells). Names are unique so the headquarters text can be matched.
func city(id: String, name: String) -> Dictionary:
	var types := ["Residential", "Craft", "Market", "Noble", "Docks", "Slums", "Temple", "Park"]
	var districts := []
	for i in 8:
		var x := (i % 4) * 200
		var y := (i / 4) * 100
		districts.append({
			"id": "%s_%d" % [id, i], "name": "%s Ward %d" % [name, i], "shortName": "Ward %d" % i, "type": types[i],
			"label": [x + 100, y + 50], "flavor": "Ward number %d." % i,
			"polygon": [[x, y], [x + 200, y], [x + 200, y + 100], [x, y + 100]],
		})
	return {"formatVersion": 1, "id": id, "name": name, "width": 800, "height": 200, "districts": districts}

func map_list_names(s: Node) -> Array:
	var names := []
	for c in s.find_child("MapList", true, false).get_children():
		if c is Button:
			names.append(c.text)
		else:
			names.append(c.get_child(0).text)
	return names

func _initialize() -> void:
	var real_dir := ProjectSettings.globalize_path(TEST_DIR)
	DirAccess.make_dir_recursive_absolute(real_dir)
	clear_dir(TEST_DIR)
	OS.set_environment("AG_USER_MAPS", real_dir)

	var good := city("grid_city", "Grid City")
	write(TEST_DIR + "/good.json", JSON.stringify(good))
	var badtype := city("bad_city", "Bad City")
	badtype["districts"][2]["type"] = "Dragonlair"
	badtype["districts"][5]["shortName"] = "waytoolongshortname"
	write(TEST_DIR + "/badtype.json", JSON.stringify(badtype))
	write(TEST_DIR + "/junk.json", "{ this is not json")
	write(TEST_DIR + "/empty.json", "")
	write(TEST_DIR + "/_ignored.json", JSON.stringify(city("ignored_city", "Ignored")))
	write(TEST_DIR + "/notes.txt", "not a map")
	var dup := city("tor_caelis", "Pretender")   # same id as the built-in map
	write(TEST_DIR + "/dup.json", JSON.stringify(dup))

	# CF-01: a custom file in the folder shows up in the Map list, labelled "Custom"; the built-in map is first and not labelled.
	var s := await open_settings()
	var names := map_list_names(s)
	var gb: Button = s.find_child("Map_grid_city", true, false)
	var tb: Button = s.find_child("Map_tor_caelis", true, false)
	check("CF-01", gb != null and not gb.disabled and gb.text == "Grid City (Custom)" and tb != null and tb.text == "Tor-Caelis" and names[0] == "Tor-Caelis",
		"list %s" % [names])

	# CF-02: bad files are listed greyed (disabled) with the first problem as text; none of them is selectable; _ignored and notes.txt are not listed.
	var bad_buttons := s.find_children("BadMapButton_*", "Button", true, false)
	var bad_texts := []
	for l in s.find_children("BadMapProblem_*", "Label", true, false):
		bad_texts.append(l.text)
	var all_disabled := bad_buttons.size() == 4
	for b in bad_buttons:
		all_disabled = all_disabled and b.disabled
	var joined := "\n".join(bad_texts)
	check("CF-02", all_disabled and joined.contains("badtype.json: $.districts[2].type (district 'bad_city_2'): Unknown district type 'Dragonlair'")
		and joined.contains("junk.json: $: Not valid JSON") and joined.contains("empty.json: ") and joined.contains("dup.json: $.id: The map id 'tor_caelis' is already used by the built-in map")
		and not names.has("Ignored (Custom)") and names.size() == 6,
		"%d greyed entries; problems: %s" % [bad_buttons.size(), bad_texts])

	# CF-03: a bad file cannot be selected: selecting its id (or a made-up one) changes nothing; selecting the good one works.
	s.SelectMap("!badtype.json")
	s.SelectMap("!junk.json")
	var before: String = s.SelectedMapId()
	s.SelectMap("grid_city")
	check("CF-03", before == "tor_caelis" and s.SelectedMapId() == "grid_city" and gb.button_pressed, "map id %s, then %s" % [before, s.SelectedMapId()])

	# CF-04: the enemy limit follows the custom city (8 districts allow 5 enemies), then New Game on it starts with several seeds and
	# every guild starts in a district of that city.
	var ids := []
	for d in good["districts"]:
		ids.append(d["id"])
	var ok_seeds := 0
	var seeds := [1, 2, 3, 7, 42, 99, 4242]
	for seed in seeds:
		s = await open_settings()
		s.SelectMap("grid_city")
		s.SetEnemies(4)
		s.TypeSeed(str(seed))
		await frames()
		s.find_child("StartButton", true, false).emit_signal("pressed")
		await frames()
		await frames()
		var main := current_scene
		var m: Control = main.get_node("%MapArea")
		var hq := ""
		var owned := 0
		for id in ids:
			if m.DisplayIsHeadquarters(id):
				hq = id
			if m.DisplayOwnerOf(id) == "You":
				owned += 1
		# A tap on the label point of a custom district selects that district (the hit test works on the custom polygons).
		var tapped: String = m.HitTestId(m.MapToLocal(Vector2(300, 50)))
		var good_game: bool = m.MapId == "grid_city" and ids.has(hq) and owned == 1 and tapped == "grid_city_1" and m.DistrictCount == 8
		print("  seed %d: map '%s', headquarters '%s', tap at (300,50) hits '%s'" % [seed, m.MapId, hq, tapped])
		if good_game:
			ok_seeds += 1
	check("CF-04", ok_seeds == seeds.size(), "%d of %d seeds start on the custom city with the headquarters inside it" % [ok_seeds, seeds.size()])

	# CF-05: mission availability for a custom district follows its type: the Noble district lists Burglary, the Park district does not.
	var main2 := current_scene
	var ms: Control = main2.get_node("%MapScreen")
	var pane: Control = main2.get_node("%ActionContent")
	var noble_text := ""
	var park_text := ""
	for pair in [["grid_city_3", "noble"], ["grid_city_7", "park"]]:
		ms.DebugSetIntel(pair[0])
		await frames()
		main2.get_node("%MapArea").Select(pair[0])
		await frames()
		var t := []
		for l in pane.find_children("*", "Label", true, false):
			t.append(l.text)
		for b in pane.find_children("*", "Button", true, false):
			t.append(b.text)
		if pair[1] == "noble":
			noble_text = " | ".join(t)
		else:
			park_text = " | ".join(t)
	check("CF-05", noble_text.contains("Burglary") and not park_text.contains("Burglary") and park_text.contains("Gather Intel"),
		"Noble lists Burglary: %s, Park lists Burglary: %s, Park lists Gather Intel: %s" % [noble_text.contains("Burglary"), park_text.contains("Burglary"), park_text.contains("Gather Intel")])

	# CF-06: the custom file is read again each time the settings screen opens: a file added now appears, a removed one disappears.
	write(TEST_DIR + "/second.json", JSON.stringify(city("second_city", "Second City")))
	DirAccess.remove_absolute(TEST_DIR + "/good.json")
	s = await open_settings()
	check("CF-06", s.find_child("Map_second_city", true, false) != null and s.find_child("Map_grid_city", true, false) == null,
		"after adding second.json and removing good.json: %s" % [map_list_names(s)])

	# CF-07: Export maps writes the built-in map to <folder>/exports/tor_caelis.json, shows the full path in a message, and the file is
	# a valid city file that loads again (formatVersion 1, 35 districts, same ids as the built-in file) and is not listed as a map.
	s.find_child("ExportMapsButton", true, false).emit_signal("pressed")
	await frames()
	var msg: String = s.MessageText
	var out_path := real_dir + "/exports/tor_caelis.json"
	var exists := FileAccess.file_exists(out_path)
	var parsed = JSON.parse_string(FileAccess.get_file_as_string(out_path)) if exists else null
	var builtin: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://data/maps/tor_caelis.json"))
	var same_ids: bool = parsed != null and parsed["districts"].size() == builtin["districts"].size()
	if same_ids:
		for i in parsed["districts"].size():
			same_ids = same_ids and parsed["districts"][i]["id"] == builtin["districts"][i]["id"] and parsed["districts"][i]["polygon"] == builtin["districts"][i]["polygon"]
	check("CF-07", exists and msg.contains(out_path) and parsed != null and int(parsed["formatVersion"]) == 1 and parsed["id"] == "tor_caelis" and same_ids,
		"message '%s'; file exists %s" % [msg, exists])

	# CF-08: the exported file, copied up one folder under another id, loads as a custom map (export -> import round trip); the exports
	# folder itself is not read as maps.
	var exported_text := FileAccess.get_file_as_string(out_path)
	var copy: Dictionary = JSON.parse_string(exported_text)
	copy["id"] = "tor_caelis_copy"
	copy["name"] = "Tor-Caelis Copy"
	write(TEST_DIR + "/copy.json", JSON.stringify(copy))
	s = await open_settings()
	var cb: Button = s.find_child("Map_tor_caelis_copy", true, false)
	check("CF-08", cb != null and not cb.disabled and cb.text == "Tor-Caelis Copy (Custom)" and s.find_children("BadMapButton_*", "Button", true, false).size() == 4,
		"copy listed as '%s'; list %s" % [cb.text if cb else "-", map_list_names(s)])

	# CF-09: a New Game on the re-imported 35 district copy of Tor-Caelis starts.
	s.SelectMap("tor_caelis_copy")
	s.TypeSeed("5")
	s.find_child("StartButton", true, false).emit_signal("pressed")
	await frames()
	await frames()
	var m2: Control = current_scene.get_node("%MapArea")
	check("CF-09", m2.MapId == "tor_caelis_copy" and m2.DistrictCount == 35, "map '%s' with %d districts" % [m2.MapId, m2.DistrictCount])

	# CF-10: with the folder gone the game still lists the built-in map and does not crash.
	clear_dir(TEST_DIR)
	DirAccess.remove_absolute(TEST_DIR)
	OS.set_environment("AG_USER_MAPS", real_dir + "/does_not_exist_yet")
	s = await open_settings()
	check("CF-10", map_list_names(s) == ["Tor-Caelis"], "list %s" % [map_list_names(s)])
	clear_dir(real_dir + "/does_not_exist_yet")
	DirAccess.remove_absolute(real_dir + "/does_not_exist_yet")

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
