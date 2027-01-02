# Integration check: a character's first name matches the gender of its portrait (cases CG-01..CG-04).
# Owner statement (2027-01-01): "Make sure first names are separated out to male and female and that any generated
# characters match names to portrait gender." Data: res://data/mock_character_names.json, res://data/portrait_gender.json.
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/character_gender.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case. Nothing is drawn.
extends SceneTree

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func rows(screen: Node, prefix: String) -> Array:
	return screen.find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with(prefix) and not c.is_queued_for_deletion())

# "M", "F" or "?" for a portrait id (M? and F? count as M and F, as in Core).
func gender_of(table: Dictionary, pid: int) -> String:
	var v: String = table[str(pid)]
	return v.substr(0, 1)

func judge(id: String, who: String, name: String, pid: int, table: Dictionary, males: Array, females: Array) -> void:
	var first := name.split(" ")[0]
	var g := gender_of(table, pid)
	if g == "M":
		check(id, males.has(first), "%s: portrait %d is male, first name '%s' is in the male list" % [who, pid, first])
	elif g == "F":
		check(id, females.has(first), "%s: portrait %d is female, first name '%s' is in the female list" % [who, pid, first])
	else:
		check(id, males.has(first) or females.has(first), "%s: portrait %d is unspecified, first name '%s' is in one of the lists" % [who, pid, first])

func _initialize() -> void:
	var names: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://data/mock_character_names.json"))
	var table: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://data/portrait_gender.json"))["gender"]
	var males: Array = names["maleFirstNames"]
	var females: Array = names["femaleFirstNames"]

	# CG-01: the data files themselves.
	var both := males.filter(func(n): return females.has(n))
	check("CG-01", males.size() >= 40 and females.size() >= 40 and both.is_empty(), "%d male and %d female first names, %d in both lists" % [males.size(), females.size(), both.size()])
	var ok_ids := true
	for i in range(1, 55):
		ok_ids = ok_ids and table.has(str(i)) and ["M", "F", "?", "M?", "F?"].has(table[str(i)])
	check("CG-01", ok_ids and table.size() == 54, "portrait_gender.json has ids 1..54 with valid values")
	var chatgpt_male := true
	for i in range(28, 37) + range(46, 55):
		chatgpt_male = chatgpt_male and table[str(i)] == "M"
	check("CG-01", chatgpt_male, "ids 28-36 and 46-54 (the ChatGPT sets) are all M")

	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame

	# CG-02: the starting MOCK roster (six characters).
	var guild: Control = scene.get_node("%GuildScreen")
	var grows := rows(guild, "Row_")
	check("CG-02", grows.size() == 6, "%d roster rows" % grows.size())
	for r in grows:
		judge("CG-02", r.name, r.find_child("NameLabel", true, false).text, r.find_child("Portrait", true, false).PortraitId, table, males, females)

	# CG-03: the hire candidates.
	var hires: Control = scene.get_node("%HiresScreen")
	var hrows := rows(hires, "Hire_")
	check("CG-03", hrows.size() >= 3, "%d hire candidates" % hrows.size())
	for r in hrows:
		judge("CG-03", r.name, r.find_child("NameLabel", true, false).text, r.find_child("Portrait", true, false).PortraitId, table, males, females)

	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
