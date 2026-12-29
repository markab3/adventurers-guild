# Integration check: Guild screen layout with and without a pending level-up (cases GL-01..GL-09).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/guild_layout.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Owner statement 2026-12-29 (docs/features/main-ui.md): the level-up arrow goes under the portrait; the layout must
# not break (clipped header, "75g/m", stat box on the screen edge, cut DEBUG text, rows of different width).
# Checked at 360x740 and 390x844 in a SubViewport. Headless uses the dummy renderer: geometry is real, text metrics
# are inflated, nothing is drawn. Mira and Pim have a pending level-up in the MOCK roster; the others have none.
extends SceneTree

const MIN_TOUCH := 44.0
const MARGIN := 4.0   # minimum gap between the stat grid and the card edge on each side
var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func row_list(guild: Node) -> Array:
	return guild.find_child("List", true, false).get_children().filter(func(c): return c.name.begins_with("Row_") and not c.is_queued_for_deletion())

func text_column(row: Node) -> Control:
	return row.find_child("NameLabel", true, false).get_parent().get_parent()

# A label "fits" when its rectangle is inside its card and, unless it clips or wraps on purpose, its text is not wider than the label.
func label_problems(card: Control, root_node: Node) -> Array:
	var bad := []
	var cr := card.get_global_rect()
	for n in root_node.find_children("*", "Label", true, false):
		var l := n as Label
		if not l.is_visible_in_tree():
			continue
		if not cr.encloses(l.get_global_rect()):
			bad.append("%s outside card %s" % [l.get_global_rect(), cr])
		if l.autowrap_mode == TextServer.AUTOWRAP_OFF and not l.clip_text and l.get_combined_minimum_size().x > l.size.x + 0.5:
			bad.append("'%s' text %s wider than label %s" % [l.text, l.get_combined_minimum_size().x, l.size.x])
	return bad

func test_size(size: Vector2i, tag: String) -> void:
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	scene.get_node("%GuildTab").button_pressed = true
	await process_frame
	await process_frame
	await process_frame
	var guild: Control = scene.get_node("%GuildScreen")
	var vr := Rect2(Vector2.ZERO, Vector2(size))
	var rows := row_list(guild)
	var with_arrow := rows.filter(func(r): return r.find_child("LevelUpButton", true, false) != null)
	var without := rows.filter(func(r): return r.find_child("LevelUpButton", true, false) == null)
	check("GL-00 " + tag, with_arrow.size() >= 1 and without.size() >= 1, "%d rows with a level-up arrow, %d without" % [with_arrow.size(), without.size()])

	# GL-01: the text column is exactly as wide in every row, with or without the arrow.
	var widths := rows.map(func(r): return text_column(r).size.x)
	var same := widths.all(func(w): return is_equal_approx(w, widths[0]))
	check("GL-01 " + tag, same, "text column widths %s" % [widths])

	# GL-02: the arrow button sits under the portrait in the left column, same width, at least 44 px high; nothing on the right.
	var ok2 := true
	var d2 := ""
	for r in with_arrow:
		var b: Button = r.find_child("LevelUpButton", true, false)
		var p: Control = r.find_child("Portrait", true, false)
		var br := b.get_global_rect()
		var pr := p.get_global_rect()
		var good := b.get_parent() == p.get_parent() and br.position.y >= pr.end.y and br.position.y - pr.end.y <= 8.0 \
			and is_equal_approx(br.position.x, pr.position.x) and is_equal_approx(br.size.x, pr.size.x) and br.size.y >= MIN_TOUCH
		if not good:
			ok2 = false
		d2 += "[button %s portrait %s] " % [br, pr]
	check("GL-02 " + tag, ok2, d2)

	# GL-03: no label wider than its container, in rows, header.
	var problems := []
	for r in rows:
		problems.append_array(label_problems(r, r))
	var aside: Label = guild.find_child("Aside", true, false)
	if not vr.encloses(aside.get_global_rect()):
		problems.append("header aside %s outside viewport" % aside.get_global_rect())
	if aside.autowrap_mode == TextServer.AUTOWRAP_OFF and aside.get_combined_minimum_size().x > aside.size.x + 0.5:
		problems.append("header text wider than its label")
	var title: Label = guild.find_child("Title", true, false)
	if title.get_global_rect().intersects(aside.get_global_rect()):
		problems.append("title and header text overlap")
	check("GL-03 " + tag, problems.is_empty(), "labels inside their containers: %s; header '%s' (%d lines)" % [problems, aside.text, aside.get_line_count()])

	# GL-04: wage text is complete ("NNg/mo") and fully shown in every row.
	var ok4 := true
	var d4 := []
	for r in rows:
		var w: Label = r.find_child("WageLabel", true, false)
		var good4 := w.text.ends_with("g/mo") and w.get_combined_minimum_size().x <= w.size.x + 0.5 and not w.clip_text
		if not good4:
			ok4 = false
		d4.append(w.text)
	check("GL-04 " + tag, ok4, "wages %s" % [d4])

	# GL-05: six stat boxes inside the card padding with a margin on both sides, none touching the screen edge.
	var ok5 := true
	var d5 := ""
	for r in rows:
		var stats: Control = r.find_child("Stats", true, false)
		var cells := stats.get_children()
		var sr := stats.get_global_rect()
		var cardr := (r as Control).get_global_rect()
		var inside := sr.position.x - cardr.position.x >= MARGIN and cardr.end.x - sr.end.x >= MARGIN and sr.end.x <= vr.end.x - MARGIN
		var fit: bool = cells.size() == 6 and cells.all(func(c): return c.get_combined_minimum_size().x <= c.size.x + 0.5)
		if not (inside and fit):
			ok5 = false
			d5 += "%s: stats %s card %s cells %d; " % [r.name, sr, cardr, cells.size()]
	check("GL-05 " + tag, ok5, "six stat boxes inside the padding with >= %s px each side %s" % [MARGIN, d5])

	# GL-06: DEBUG buttons stacked (one under the other), full text shown, inside the card. Debug builds only.
	if OS.is_debug_build():
		var ok6 := true
		var d6 := ""
		for r in rows:
			var a: Button = r.find_child("DebugAttemptButton", true, false)
			var s: Button = r.find_child("DebugSuccessButton", true, false)
			var cr := (r as Control).get_global_rect()
			var good6 := a != null and s != null and s.get_global_rect().position.y >= a.get_global_rect().end.y - 0.5 \
				and cr.encloses(a.get_global_rect()) and cr.encloses(s.get_global_rect()) \
				and a.get_combined_minimum_size().x <= a.size.x + 0.5 and s.get_combined_minimum_size().x <= s.size.x + 0.5
			if not good6:
				ok6 = false
				d6 += "%s: %s / %s; " % [r.name, a.get_global_rect() if a else "-", s.get_global_rect() if s else "-"]
		check("GL-06 " + tag, ok6, "DEBUG buttons stacked, text not cut %s" % d6)

	# GL-07: the last row can be scrolled fully into view, clear of the bottom edge of the scroll area.
	var scroll: ScrollContainer = guild.find_child("Scroll", true, false)
	scroll.scroll_vertical = 100000
	await process_frame
	await process_frame
	var last: Control = rows[rows.size() - 1]
	var pad: Control = guild.find_child("BottomPad", true, false)
	var sr7 := scroll.get_global_rect()
	check("GL-07 " + tag, pad != null and pad.size.y >= 44.0 and last.get_global_rect().end.y <= sr7.end.y - pad.size.y + 1.0,
		"last row ends at %s, scroll area ends at %s, bottom pad %s px" % [last.get_global_rect().end.y, sr7.end.y, pad.size.y if pad else -1])

	# GL-08: no horizontal scrolling or overflow: the list is as wide as the scroll area.
	var list: Control = guild.find_child("List", true, false)
	check("GL-08 " + tag, list.size.x <= scroll.size.x + 0.5 and list.get_global_rect().position.x >= 0.0 and list.get_global_rect().end.x <= vr.end.x,
		"list width %s, scroll width %s, viewport %s" % [list.size.x, scroll.size.x, size.x])

	vpc.queue_free()
	await process_frame

func _initialize() -> void:
	await test_size(Vector2i(360, 740), "360x740")
	await test_size(Vector2i(390, 844), "390x844")
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
