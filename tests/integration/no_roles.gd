# Integration check: characters have no role (cases NR-01..NR-06; owner statement 2027-01-01, docs/features/characters.md).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/no_roles.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Scans every label under a character in the Guild, Hires, level-up and mission dialog screens for the old role words.
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"

# The old MOCK role pool (HirePool.Roles and the MOCK starting roster before 2027-01-01): Pickpocket, Burglar, Strong-arm,
# Lookout, Fence; "Enforcer" is the extra word named on the card. Matched as whole words, case-insensitive, so the skill
# "Pickpocketing" and a mission name in a status ("Busy: Pickpocket in Market") are not confused with a role: labels that
# carry a mission name (status lines starting "Busy: ") are skipped, every other label under a character must be clean.
const ROLE_WORDS := ["Pickpocket", "Burglar", "Strong-arm", "Strong arm", "Lookout", "Fence", "Enforcer"]

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func tap(vpc: SubViewport, global_pos: Vector2) -> void:
	var e := InputEventMouseButton.new()
	e.button_index = MOUSE_BUTTON_LEFT
	e.pressed = true
	e.position = global_pos
	e.global_position = global_pos
	vpc.push_input(e)
	await process_frame
	var r := InputEventMouseButton.new()
	r.button_index = MOUSE_BUTTON_LEFT
	r.pressed = false
	r.position = global_pos
	r.global_position = global_pos
	vpc.push_input(r)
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

# Every label text under the given nodes, skipping status lines that name a mission ("Busy: ...") and the reason band.
func texts_under(nodes: Array) -> Array:
	var out := []
	for n in nodes:
		for l in n.find_children("*", "Label", true, false):
			var t: String = l.text
			if t.begins_with("Busy: ") or l.name == "ReasonLabel":
				continue
			out.append(t)
	return out

func role_hits(texts: Array) -> Array:
	var hits := []
	for t in texts:
		for w in ROLE_WORDS:
			var re := RegEx.new()
			re.compile("(?i)(^|[^A-Za-z])" + w + "($|[^A-Za-z])")
			if re.search(t) != null:
				hits.append("'%s' in '%s'" % [w, t])
	return hits

func _initialize() -> void:
	var market := {}
	for d in JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]:
		if d["id"] == "market":
			market = d
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame

	# The scan itself must work: it finds a role word in a made-up label and ignores skills and mission names.
	check("NR-00", role_hits(["Burglar · Idle", "Fence", "A strong-arm type", "Pickpocketing 2", "Thievery 3", "Idle", "Market"]).size() == 3, "scan catches role words only: %s" % [role_hits(["Burglar · Idle", "Fence", "A strong-arm type", "Pickpocketing 2"])])

	# NR-01: Guild rows carry no role word; the second line is the status alone.
	var guild: Control = scene.get_node("%GuildScreen")
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var grows: Array = guild.find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Row_"))
	check("NR-01", grows.size() == 6, "%d Guild rows" % grows.size())
	check("NR-01", role_hits(texts_under(grows)).is_empty(), "Guild rows: no role word %s" % [role_hits(texts_under(grows))])
	var status_ok := grows.all(func(r): return r.find_child("StatusLabel", true, false) != null and r.find_child("RoleStatusLabel", true, false) == null and not " \u00b7 " in r.find_child("StatusLabel", true, false).text)
	check("NR-01", status_ok, "every row has a StatusLabel with the status alone, no RoleStatusLabel")

	# NR-02: the level-up screen header (the info card repeats the row).
	var mira: Control = guild.find_child("Row_mira", true, false)
	await tap_node(vpc, mira.find_child("LevelUpButton", true, false))
	var lu: Node = guild.find_child("LevelUpScreen", true, false)
	check("NR-02", lu != null and lu.is_visible_in_tree(), "level-up screen open")
	var info: Node = lu.find_child("InfoCard", true, false)
	check("NR-02", info != null and role_hits(texts_under([info])).is_empty(), "level-up header: no role word %s" % [role_hits(texts_under([info]))])
	check("NR-02", role_hits(texts_under([lu])).is_empty(), "whole level-up screen: no role word")
	var back := lu.find_child("CancelButton", true, false)
	if back != null:
		await tap_node(vpc, back)

	# NR-03: Hires cards.
	var hires: Control = scene.get_node("%HiresScreen")
	await tap_node(vpc, scene.get_node("%HiresTab"))
	var hrows: Array = hires.find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Hire_"))
	check("NR-03", hrows.size() >= 3, "%d hire cards" % hrows.size())
	check("NR-03", role_hits(texts_under(hrows)).is_empty(), "Hires cards: no role word %s" % [role_hits(texts_under(hrows))])
	check("NR-03", hrows.all(func(r): return r.find_child("RoleLabel", true, false) == null), "no RoleLabel on a hire card")

	# NR-04: the mission dialog character rows (Pickpocket at the Market; the mission name is not a role and is not in a row).
	await tap_node(vpc, scene.get_node("%MapTab"))
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	var pane: Control = scene.get_node("%ActionContent")
	await tap(vpc, map.get_global_rect().position + map.MapToLocal(Vector2(market["label"][0], market["label"][1])))
	var rows := pane.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("mission_row"))
	var pick: Button = null
	for r in rows:
		if r.get_meta("mission") == "Pickpocket":
			pick = r
	check("NR-04", pick != null, "Pickpocket mission row found (a mission name, not a role)")
	await tap_node(vpc, pick)
	var dlg: Control = scene.find_child("MissionDialog", true, false)
	check("NR-04", dlg != null, "dialog opened")
	var crows: Array = dlg.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("character_row"))
	check("NR-04", crows.size() == 6 and role_hits(texts_under(crows)).is_empty(), "mission dialog: %d character rows, no role word %s" % [crows.size(), role_hits(texts_under(crows))])
	var mira_row: Control = dlg.find_child("Row_mira", true, false)
	check("NR-04", mira_row.find_child("DetailLabel", true, false).text == "Thievery 3", "detail line is only the skills that count: '%s'" % mira_row.find_child("DetailLabel", true, false).text)
	var brakk: Control = dlg.find_child("Row_brakk", true, false)
	check("NR-04", not brakk.find_child("DetailLabel", true, false).visible, "a character with no counting skill shows no detail line")

	print("RESULT: %s" % ("PASS" if failures == 0 else "FAIL"))
	quit(0 if failures == 0 else 1)
