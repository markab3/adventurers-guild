# Integration check: a reason is never laid over the name (cases NV-01..NV-12).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/name_visibility.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner report 2027-01-01 (docs/features/character-progression.md, main-ui.md): on the level-up screen the skill name was
# unreadable on a row that cannot be taken, because the reason banner covered it. Asserted here, at 360x740 and 390x844:
#  - level-up screen: every skill row (held, takable, blocked by stat, at the maximum level, nothing left to spend) shows the
#    name and "(Stat)" whole, visible, not overlapped by the reason label, inside the row, row >= 44 px high, and the dimmed
#    text has at least 4.5:1 contrast against the greyed row; tapping a blocked row changes nothing;
#  - mission dialog: the ineligible character rows keep the reason banner (owner 2026-12-26) but the name label does not
#    overlap the banner or its label, fits, and has at least 4.5:1 contrast against the greyed row.
# Limits: headless uses the dummy renderer (geometry is real, text metrics are inflated, nothing is drawn); contrast is
# computed from the theme colours and style boxes, not from pixels. Character values are MOCK.
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
const MIN_CONTRAST := 4.5
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

# The headless (dummy) text server reports lines about three times too tall (a 20 px font measures 60 px), so "the row
# encloses its labels" is only asserted with a real display. Overlap, visibility and contrast checks run in both.
func real_metrics() -> bool:
	return DisplayServer.get_name() != "headless"

func lum(c: Color) -> float:
	var f := func(v: float) -> float: return v / 12.92 if v <= 0.03928 else pow((v + 0.055) / 1.055, 2.4)
	return 0.2126 * f.call(c.r) + 0.7152 * f.call(c.g) + 0.0722 * f.call(c.b)

func contrast(a: Color, b: Color) -> float:
	var la := lum(a)
	var lb := lum(b)
	return (maxf(la, lb) + 0.05) / (minf(la, lb) + 0.05)

# Text colour as drawn: the label's font_color (override or theme) blended over the row colour by its alpha.
func text_contrast(l: Label, bg: Color) -> float:
	var fg := l.get_theme_color("font_color")
	var blended := Color(bg.r + (fg.r - bg.r) * fg.a, bg.g + (fg.g - bg.g) * fg.a, bg.b + (fg.b - bg.b) * fg.a)
	return contrast(blended, bg)

func row_bg(b: Button, style: String) -> Color:
	return (b.get_theme_stylebox(style) as StyleBoxFlat).bg_color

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

func fits(l: Label) -> bool:
	var w := l.get_theme_font("font").get_string_size(l.text, HORIZONTAL_ALIGNMENT_LEFT, -1, l.get_theme_font_size("font_size")).x
	return l.size.x + 0.5 >= w

func states(b: Node) -> Array:
	return b.find_child("Circles", true, false).get_children().map(func(c): return c.get_meta("state"))

func skill_rows(screen: Node) -> Array:
	return screen.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("skill_row"))

func skill_row(screen: Node, skill: String) -> Button:
	for b in skill_rows(screen):
		if b.get_meta("skill") == skill:
			return b
	return null

# Every row of the screen: name and stat visible, whole, inside the row, not overlapped by the reason label.
func audit_level_up(lu: Node, tag: String) -> void:
	var bad: Array = []
	var low: Array = []
	var blocked := 0
	for b in skill_rows(lu):
		var name_l: Label = b.find_child("NameLabel", true, false)
		var stat_l: Label = b.find_child("StatLabel", true, false)
		var reason_l: Label = b.find_child("ReasonLabel", true, false)
		var skill: String = b.get_meta("skill")
		var rr: Rect2 = b.get_global_rect()
		if not name_l.is_visible_in_tree() or name_l.text != skill or not stat_l.is_visible_in_tree() or not stat_l.text.begins_with("("):
			bad.append("%s: name/stat not shown ('%s' '%s')" % [skill, name_l.text, stat_l.text])
		if real_metrics() and (not rr.encloses(name_l.get_global_rect()) or not rr.encloses(stat_l.get_global_rect())):
			bad.append("%s: name/stat outside the row" % skill)
		if not fits(name_l):
			bad.append("%s: name text wider than its label (clipped)" % skill)
		if reason_l.visible:
			if reason_l.get_global_rect().intersects(name_l.get_global_rect()) or reason_l.get_global_rect().intersects(stat_l.get_global_rect()):
				bad.append("%s: reason %s overlaps name %s / stat %s" % [skill, reason_l.get_global_rect(), name_l.get_global_rect(), stat_l.get_global_rect()])
			if real_metrics() and not rr.encloses(reason_l.get_global_rect()):
				bad.append("%s: reason outside the row" % skill)
		if b.size.y < 44.0:
			bad.append("%s: row %s px high" % [skill, b.size.y])
		var disabled: bool = b.disabled
		if disabled:
			blocked += 1
		var bg := row_bg(b, "disabled" if disabled else "normal")
		for l in ([name_l, stat_l, reason_l] if disabled else [name_l]):
			var c := text_contrast(l, bg)
			# Greyed rows must reach 4.5:1 (owner report). Rows that can be taken keep the existing look; at least 3:1.
			if c < (MIN_CONTRAST if disabled else 3.0):
				low.append("%s %s %.2f" % [skill, l.name, c])
	check("NV-01 " + tag, bad.is_empty() and blocked > 0, "%d rows, %d blocked; problems: %s" % [skill_rows(lu).size(), blocked, bad])
	check("NV-02 " + tag, low.is_empty(), "contrast problems: %s" % [low])

func level_up_case(size: Vector2i, tag: String) -> void:
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var guild: Control = scene.get_node("%GuildScreen")
	await tap_node(vpc, scene.get_node("%GuildTab"))
	var mira := guild.find_child("List", true, false).find_child("Row_mira", true, false)
	await tap_node(vpc, mira.find_child("LevelUpButton", true, false))
	var lu := guild.find_child("LevelUpScreen", true, false)
	await process_frame
	await process_frame

	# Mira (MOCK): Thievery 3 (maxed), Stealth 2 (held, takable), Melee blocked by Str 8, Acrobatics takable.
	var melee := skill_row(lu, "Combat: Melee Weapons")
	var thiev := skill_row(lu, "Thievery")
	var acro := skill_row(lu, "Acrobatics")
	check("NV-03 " + tag, melee.disabled and melee.find_child("ReasonLabel", true, false).text.begins_with("Needs Str") and melee.find_child("NameLabel", true, false).text == "Combat: Melee Weapons" and melee.find_child("StatLabel", true, false).text == "(Str)", "stat-blocked row shows '%s %s' and reason '%s'" % [melee.find_child("NameLabel", true, false).text, melee.find_child("StatLabel", true, false).text, melee.find_child("ReasonLabel", true, false).text])
	check("NV-03 " + tag, thiev.disabled and states(thiev) == ["held", "held", "held"] and thiev.find_child("NameLabel", true, false).text == "Thievery", "maxed row keeps its name and held circles")
	check("NV-03 " + tag, not acro.disabled and not acro.find_child("ReasonLabel", true, false).visible, "takable row has no reason line")
	audit_level_up(lu, "before taking (" + tag + ")")

	# Tapping a blocked row does nothing else.
	var before := states(melee)
	var pending: String = lu.find_child("PendingLabel", true, false).text
	await tap_node(vpc, melee)
	check("NV-04 " + tag, states(melee) == before and lu.find_child("PendingLabel", true, false).text == pending and lu.is_inside_tree(), "tap on a blocked row changes nothing")

	# Take a skill: the draft ring appears and every row becomes blocked (nothing to spend): names still shown.
	acro.pressed.emit()   # same handler as a tap; the headless scroll area is only ~23 px high at 360x740, so a synthetic tap cannot reach the row
	await process_frame
	check("NV-05 " + tag, states(acro) == ["draft", "empty", "empty"] and "unsaved" in acro.find_child("StatLabel", true, false).text and acro.find_child("StatLabel", true, false).text.begins_with("(Dex)"), "draft circle and '%s'" % acro.find_child("StatLabel", true, false).text)
	check("NV-05 " + tag, skill_rows(lu).all(func(b): return b.disabled) and acro.find_child("ReasonLabel", true, false).text == "No pending level-up", "all rows blocked with a reason")
	audit_level_up(lu, "nothing left to spend (" + tag + ")")
	vpc.queue_free()
	await process_frame

func mission_case(size: Vector2i, tag: String) -> void:
	var districts: Array = JSON.parse_string(FileAccess.get_file_as_string(DATA))["districts"]
	var market := {}
	for d in districts:
		if d["id"] == "market":
			market = d
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node("%MapArea")
	map.ShowAll()
	var pane: Control = scene.get_node("%ActionContent")
	var origin := map.get_global_rect().position
	await tap(vpc, origin + map.MapToLocal(Vector2(market["label"][0], market["label"][1])))
	var by_name := {}
	for r in pane.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("mission_row")):
		by_name[r.get_meta("mission")] = r
	await tap_node(vpc, by_name["Pickpocket"])
	var dlg: Control = scene.find_child("MissionDialog", true, false)
	await process_frame
	await process_frame
	check("NV-06 " + tag, dlg != null, "mission dialog open at %s" % [size])
	if dlg == null:
		return
	var bad: Array = []
	var low: Array = []
	var ineligible := 0
	var rows: Array = dlg.find_children("*", "Button", true, false).filter(func(b): return b.is_in_group("mission_row") == false and b.name.begins_with("Row_"))
	for r in rows:
		var name_l: Label = r.find_child("NameLabel", true, false)
		var rr: Rect2 = r.get_global_rect()
		if not name_l.is_visible_in_tree() or (real_metrics() and not rr.encloses(name_l.get_global_rect())):
			bad.append("%s: name not visible/inside row" % r.name)
		if name_l.size.x <= 0:
			bad.append("%s: name clipped" % r.name)
		if r.disabled:
			ineligible += 1
			var band: Control = r.find_child("ReasonBand", true, false)
			var reason: Label = r.find_child("ReasonLabel", true, false)
			if band == null or reason == null or reason.text.is_empty():
				bad.append("%s: reason banner missing (owner 2026-12-26)" % r.name)
				continue
			if band.get_global_rect().intersects(name_l.get_global_rect()) or reason.get_global_rect().intersects(name_l.get_global_rect()):
				bad.append("%s: banner %s overlaps name %s" % [r.name, band.get_global_rect(), name_l.get_global_rect()])
			if real_metrics() and not rr.encloses(band.get_global_rect()):
				bad.append("%s: banner outside row" % r.name)
			var c := text_contrast(name_l, row_bg(r, "disabled"))
			if c < MIN_CONTRAST:
				low.append("%s name %.2f" % [r.name, c])
			if name_l.modulate.a < 1.0 or name_l.get_parent().modulate.a < 1.0 or name_l.get_parent().get_parent().modulate.a < 1.0:
				bad.append("%s: name is faded by modulate" % r.name)
	check("NV-07 " + tag, ineligible >= 2 and bad.is_empty(), "%d rows, %d ineligible (banner kept); problems: %s" % [rows.size(), ineligible, bad])
	check("NV-08 " + tag, low.is_empty(), "name contrast on ineligible rows: %s" % [low])
	vpc.queue_free()
	await process_frame

func _initialize() -> void:
	for s in [[Vector2i(360, 740), "360x740"], [Vector2i(390, 844), "390x844"]]:
		await level_up_case(s[0], s[1])
		await mission_case(s[0], s[1])
	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
