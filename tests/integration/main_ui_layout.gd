# Integration check for docs/integration-tests/main-ui.md (cases MUI-01..MUI-04).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/main_ui_layout.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
extends SceneTree

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func run_at(size: Vector2i, tag: String, informational := false) -> void:
	# Instantiate in a SubViewport of exact size so the project's window stretch settings
	# (720x1280, canvas_items) do not change the size under test.
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	var map: Control = scene.get_node_or_null("Split/MapArea")
	var panel: Control = scene.get_node_or_null("Split/ControlPanel")
	check("MUI-01 " + tag, map != null and panel != null, "map area and control panel nodes exist")
	if map == null or panel == null:
		vpc.queue_free()
		return
	var mr := map.get_global_rect()
	var pr := panel.get_global_rect()
	check("MUI-02 " + tag, mr.position.x < pr.position.x, "map x=%s < panel x=%s" % [mr.position.x, pr.position.x])
	check("MUI-03 " + tag, mr.end.x <= pr.position.x + 0.5, "map right edge %s <= panel left edge %s (no overlap)" % [mr.end.x, pr.position.x])
	var vp := Rect2(Vector2.ZERO, Vector2(size))
	var inside := vp.encloses(mr) and vp.encloses(pr)
	if informational:
		# Behaviour on small screens is an open question in docs/features/main-ui.md: record, do not judge.
		print("INFO MUI-04 %s: map %s panel %s viewport %s -> both inside viewport: %s" % [tag, mr, pr, vp, inside])
	else:
		check("MUI-04 " + tag, inside, "map %s and panel %s inside viewport %s" % [mr, pr, vp])
	vpc.queue_free()
	await process_frame

func _initialize() -> void:
	check("MUI-05", ProjectSettings.get_setting("application/run/main_scene") == "res://scenes/main.tscn", "project main scene is res://scenes/main.tscn")
	await run_at(Vector2i(720, 1280), "portrait 720x1280 (project design size)")
	await run_at(Vector2i(1080, 1920), "portrait 1080x1920")
	await run_at(Vector2i(1920, 1080), "landscape 1920x1080")
	await run_at(Vector2i(360, 640), "raw 360x640 viewport, no stretch", true)
	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
