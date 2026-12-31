# Integration check: the coastal city map look and the district flavor text (cases CST-01..CST-12).
# Run from the repo root:
#   godot --headless --path game --script "$PWD/tests/integration/coastal_map.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case, then the measured numbers (INFO lines).
# Taps are real mouse events pushed into a SubViewport. Expected district for a tap is computed here with Geometry2D from the
# data file, independently of the C# hit test (probe points are nudged by (0.37, 0.61) off the shared borders, as in map_select.gd).
# Headless uses the dummy renderer: nodes, state, counters and timings are real, nothing is rasterised, so the INFO timings are
# CPU time of the draw code and NOT a device frame time.
# Owner statements asserted (docs/features/main-ui.md, city-map.md): water, river and walls never take a tap ("I like water and
# walls", the river "makes the map more immersive" and has no gameplay effect); "Each district should get this flavor text shown
# when you select it."
extends SceneTree

const DATA := "res://data/maps/tor_caelis.json"
const NUDGE := Vector2(0.37, 0.61)
var failures := 0
var data: Dictionary
var districts: Array
var polys := []
var seas := []

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func mouse(vpc: SubViewport, pos: Vector2, pressed: bool) -> void:
	var e := InputEventMouseButton.new()
	e.button_index = MOUSE_BUTTON_LEFT
	e.pressed = pressed
	e.position = pos
	e.global_position = pos
	if pressed:
		e.button_mask = MOUSE_BUTTON_MASK_LEFT
	vpc.push_input(e)
	await process_frame

func tap(vpc: SubViewport, global_pos: Vector2) -> void:
	await mouse(vpc, global_pos, true)
	await mouse(vpc, global_pos, false)

func drag(vpc: SubViewport, from: Vector2, delta: Vector2, steps := 3) -> void:
	await mouse(vpc, from, true)
	var pos := from
	for i in steps:
		pos += delta / steps
		var m := InputEventMouseMotion.new()
		m.position = pos
		m.global_position = pos
		m.relative = delta / steps
		m.button_mask = MOUSE_BUTTON_MASK_LEFT
		vpc.push_input(m)
		await process_frame
	await mouse(vpc, pos, false)

func expected_district(p: Vector2) -> String:
	for i in districts.size():
		if Geometry2D.is_point_in_polygon(p, polys[i]):
			return districts[i]["id"]
	return ""

func in_sea(p: Vector2) -> bool:
	for s in seas:
		if Geometry2D.is_point_in_polygon(p, s):
			return true
	return false

func selected(map: Control) -> String:
	var s = map.get("SelectedId")
	return "" if s == null else str(s)

func find_district(id: String) -> Dictionary:
	for d in districts:
		if d["id"] == id:
			return d
	return {}

func open_scene(size: Vector2i) -> Array:
	var vpc := SubViewport.new()
	vpc.size = size
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	return [vpc, scene]

func pane_flavor(pane: Node) -> Node:
	return pane.find_child("FlavorLabel", true, false)

func ctr(map: Control, name: String) -> int:
	return int(map.RendererCounter(name))

func _initialize() -> void:
	data = JSON.parse_string(FileAccess.get_file_as_string(DATA))
	districts = data["districts"]
	for d in districts:
		var poly := PackedVector2Array()
		for p in d["polygon"]:
			poly.append(Vector2(p[0], p[1]))
		polys.append(poly)
	for s in data["sea"]:
		var poly := PackedVector2Array()
		for p in s:
			poly.append(Vector2(p[0], p[1]))
		seas.append(poly)

	var made := await open_scene(Vector2i(390, 844))
	var vpc: SubViewport = made[0]
	var scene: Control = made[1]
	var map: Control = scene.get_node("%MapArea")
	var pane: Control = scene.get_node("%ActionContent")
	var origin := map.get_global_rect().position
	var time_rect: Rect2 = scene.get_node("%TimeControls").get_global_rect()
	map.ShowAll()
	await process_frame
	await process_frame

	# CST-01: the coastal renderer is the default and builds for the new map; its layers exist and none can take input.
	check("CST-01", map.RendererName == "CoastalMapRenderer" and map.HitTestId(map.MapToLocal(Vector2(700, 300))) != "",
		"renderer %s, %d districts in the data, hit test answers" % [map.RendererName, districts.size()])
	var names := ["SeaLayer", "LandLayer", "DistrictLayer", "DecorationLayer", "LabelLayer"]
	var layers_ok := true
	for n in names:
		var l := map.get_node_or_null(n)
		layers_ok = layers_ok and l != null and l is Node2D and not (l is Control)
	check("CST-01", layers_ok, "layers %s exist and are Node2D (no mouse input possible)" % [names])
	check("CST-01", ctr(map, "geometry_builds") >= 1, "geometry built %d time(s) for the map" % ctr(map, "geometry_builds"))

	# CST-02: tapping each district (at its label point) selects it, with the coastal look on.
	var wrong := 0
	var skipped := 0
	var tapped := 0
	for d in districts:
		var local: Vector2 = map.MapToLocal(Vector2(d["label"][0], d["label"][1]))
		if time_rect.has_point(origin + local):
			skipped += 1   # the floating time controls take taps by design (title_time_controls.gd TC-06)
			continue
		await tap(vpc, origin + local)
		tapped += 1
		if selected(map) != d["id"] or expected_district(Vector2(d["label"][0], d["label"][1])) != d["id"]:
			wrong += 1
			print("  wrong: tapped %s selected '%s'" % [d["id"], selected(map)])
	check("CST-02", wrong == 0 and tapped + skipped == districts.size(), "%d districts tapped, %d under the time controls skipped, %d wrong" % [tapped, skipped, wrong])
	vpc.queue_free()
	await process_frame

	var fresh := await open_scene(Vector2i(390, 844))
	var vpc2: SubViewport = fresh[0]
	var scene2: Control = fresh[1]
	var map2: Control = scene2.get_node("%MapArea")
	var pane2: Control = scene2.get_node("%ActionContent")
	var origin2 := map2.get_global_rect().position
	var time2: Rect2 = scene2.get_node("%TimeControls").get_global_rect()
	map2.ShowAll()
	await process_frame

	# CST-03: a tap on the sea selects nothing, and leaves an existing selection alone.
	var sea_points := [Vector2(100, 100), Vector2(200, 500), Vector2(60, 900), Vector2(80, 1100), Vector2(300, 700)]
	var sea_bad := 0
	var sea_tapped := 0
	for p in sea_points:
		if not (in_sea(p) and expected_district(p) == ""):
			check("CST-03", false, "test point %s is not open sea in the data" % p)
			continue
		var local: Vector2 = map2.MapToLocal(p)
		if time2.has_point(origin2 + local) or not Rect2(Vector2.ZERO, map2.size).has_point(local):
			continue
		await tap(vpc2, origin2 + local)
		sea_tapped += 1
		if selected(map2) != "":
			sea_bad += 1
	check("CST-03", sea_tapped >= 3 and sea_bad == 0, "%d sea taps, %d selected something (expected 0)" % [sea_tapped, sea_bad])
	map2.Select("slums")
	await tap(vpc2, origin2 + map2.MapToLocal(sea_points[1]))
	check("CST-03", selected(map2) == "slums", "a sea tap leaves the selection alone ('%s')" % selected(map2))

	# CST-12: land outside the wall (the land margin and the south-east beyond the wall) is open ground, not sea and not a
	# district: a tap there selects nothing and leaves the selection alone (owner statement 2026-12-30, docs/features/city-map.md).
	var ground_points := [Vector2(700, 40), Vector2(1200, 30), Vector2(1450, 300), Vector2(1440, 700), Vector2(1400, 1050), Vector2(1300, 1100), Vector2(500, 1130)]
	var ground_bad := 0
	var ground_tapped := 0
	map2.Select("slums")
	for p in ground_points:
		if in_sea(p) or expected_district(p) != "":
			check("CST-12", false, "test point %s is not open ground in the data" % p)
			continue
		var local: Vector2 = map2.MapToLocal(p)
		if time2.has_point(origin2 + local) or not Rect2(Vector2.ZERO, map2.size).has_point(local):
			continue
		await tap(vpc2, origin2 + local)
		ground_tapped += 1
		if selected(map2) != "slums":
			ground_bad += 1
	check("CST-12", ground_tapped >= 3 and ground_bad == 0, "%d taps on the open ground outside the wall, %d changed the selection (expected 0)" % [ground_tapped, ground_bad])
	check("CST-12", map2.get_node_or_null("SeaLayer") != null and int(map2.RendererCounter("ground_fields")) > 0 and int(map2.RendererCounter("ground_tufts")) > 0,
		"the open ground is drawn in the cached back layer: %d field plots, %d grass tufts" % [ctr(map2, "ground_fields"), ctr(map2, "ground_tufts")])

	# CST-04: the river never takes a tap: along the river centre line a tap selects the district the polygons give, or
	# nothing where the river is over open water, exactly as without a river; the mouth in the sea selects nothing.
	var river: Array = data["river"]["points"]
	var river_bad := 0
	var river_tapped := 0
	var river_nothing := 0
	for i in river.size():
		var a := Vector2(river[i][0], river[i][1])
		var b := Vector2(river[min(i + 1, river.size() - 1)][0], river[min(i + 1, river.size() - 1)][1])
		for q in [a + NUDGE, a.lerp(b, 0.5) + NUDGE]:
			var local: Vector2 = map2.MapToLocal(q)
			if time2.has_point(origin2 + local) or not Rect2(Vector2.ZERO, map2.size).has_point(local):
				continue
			var want := expected_district(q)
			map2.Select("slums")
			await tap(vpc2, origin2 + local)
			river_tapped += 1
			var got := selected(map2)
			if want == "":
				river_nothing += 1
			if (want == "" and got != "slums") or (want != "" and got != want):
				river_bad += 1
				print("  river probe %s wanted '%s' got '%s'" % [q, want, got])
	check("CST-04", river_tapped >= 20 and river_bad == 0, "%d taps along the river centre line, %d differ from the polygon answer (%d on open water: selection unchanged)" % [river_tapped, river_bad, river_nothing])
	var last := Vector2(river[river.size() - 1][0], river[river.size() - 1][1])
	var mouth := last + Vector2(0, 12)
	check("CST-04", in_sea(mouth) and expected_district(mouth) == "", "river mouth point %s is open sea in the data" % mouth)
	map2.Select("slums")
	await tap(vpc2, origin2 + map2.MapToLocal(mouth))
	check("CST-04", selected(map2) == "slums", "tap on the river mouth in the sea selected nothing ('%s')" % selected(map2))

	# CST-05: walls and gates never take a tap: every gate icon and points along the walls give the polygon answer.
	var wall_bad := 0
	var wall_tapped := 0
	var probes := []
	for g in data["gates"]:
		probes.append(Vector2(g["point"][0], g["point"][1]) + NUDGE)
	for w in data["walls"]:
		var pts: Array = w["points"]
		for i in range(0, pts.size(), 2):
			probes.append(Vector2(pts[i][0], pts[i][1]) + NUDGE)
	for q in probes:
		var local: Vector2 = map2.MapToLocal(q)
		if time2.has_point(origin2 + local) or not Rect2(Vector2.ZERO, map2.size).has_point(local):
			continue
		map2.Select("slums")
		var want := expected_district(q)
		await tap(vpc2, origin2 + local)
		wall_tapped += 1
		var got := selected(map2)
		if (want == "" and got != "slums") or (want != "" and got != want):
			wall_bad += 1
			print("  wall probe %s wanted '%s' got '%s'" % [q, want, got])
	check("CST-05", wall_tapped >= 8 and wall_bad == 0, "%d taps on gates and walls, %d differ from the polygon answer" % [wall_tapped, wall_bad])

	# CST-06: flavor text. Every district selected by id: a district with flavor shows exactly its text, italic stone style,
	# wrapped, right under the name and type tag and inside the scrolling pane; a district with none shows no flavor node.
	var scroll_ok := pane2.get_parent() is ScrollContainer
	var with_text := 0
	var without := 0
	var bad := 0
	for d in districts:
		map2.Select(d["id"])
		await process_frame
		var fl := pane_flavor(pane2)
		var panel := pane2.get_node("DistrictPanel")
		if str(d["flavor"]) != "":
			with_text += 1
			var head: Node = panel.find_child("Head", true, false)
			var ok: bool = fl != null and fl.text == d["flavor"] and fl.autowrap_mode != TextServer.AUTOWRAP_OFF \
				and fl.theme_type_variation == "FlavorLabel" and head != null and head.get_parent() == fl.get_parent() \
				and fl.get_index() == head.get_index() + 1
			if not ok:
				bad += 1
				print("  flavor problem in %s" % d["id"])
		else:
			without += 1
			if fl != null:
				bad += 1
				print("  unexpected flavor in %s" % d["id"])
	check("CST-06", bad == 0 and with_text == 31 and without == 4 and scroll_ok, "%d districts with flavor text shown, %d without show none, %d problems, pane inside a ScrollContainer: %s" % [with_text, without, bad, scroll_ok])

	# CST-06b: the owner's three flavor texts of 2026-12-31, literal here (not read from the data file), shown on selection.
	var owner_flavor := {
		"docks": "The docks are a hub of shipping activity where ships from all over stop to offload goods and passengers. Amongst so much activity, it is often easy to overlook a few missing items - or people.",
		"artisans_district": "Nestled close to both the docks and the market, artisans congregated where raw materials and customers were plentiful. Today it hosts a great number of skilled workers making all sorts of goods.",
		"smiths": "Every city needs blacksmiths, and here they have been gathered near to the military and administrative institutions. There the output of weapons and armor can be secured and preserved for security purposes.",
	}
	var owner_ok := 0
	for oid in owner_flavor:
		map2.Select(oid)
		await process_frame
		var ofl := pane_flavor(pane2)
		if ofl != null and ofl.text == owner_flavor[oid]:
			owner_ok += 1
		else:
			print("  owner flavor mismatch in %s" % oid)
	check("CST-06b", owner_ok == 3, "%d of 3 owner flavor texts (Docks, Artisans District, Smiths) shown exactly on selection" % owner_ok)

	# CST-07: flavor does not depend on intel (chosen): an Unknown district still shows its text while the pane says Unknown.
	var unknown_id := ""
	for d in districts:
		if map2.DisplayOwnerOf(d["id"]) == "Unknown" and str(d["flavor"]) != "":
			unknown_id = d["id"]
			break
	map2.Select(unknown_id)
	await process_frame
	var fl2 := pane_flavor(pane2)
	var ctl: String = pane2.find_child("ControlLabel", true, false).text
	check("CST-07", unknown_id != "" and fl2 != null and fl2.text == find_district(unknown_id)["flavor"] and ctl == "Unknown: need intel", "unknown district '%s' shows its flavor text; control line '%s'" % [unknown_id, ctl])
	map2.Select("oerwall")
	await process_frame
	await process_frame
	var fl3 := pane_flavor(pane2)
	check("CST-07", fl3 != null and fl3.size.x <= pane2.size.x + 0.5 and fl3.size.y > 30, "Oerwall flavor label %d px wide in a pane %d px wide, wrapped to %d px tall" % [fl3.size.x, pane2.size.x, int(fl3.size.y)])

	# CST-08: labels do not crash at minimum and maximum zoom, over several focus points; label passes run.
	var passes0 := ctr(map2, "label_passes")
	map2.ShowAll()
	await process_frame
	await process_frame
	var zmin: float = map2.ZoomScale
	for pt in [Vector2(700, 500), Vector2(300, 300), Vector2(1200, 900), Vector2(700, 100)]:
		map2.FocusMap(pt, map2.MaxZoomScale)
		await process_frame
		await process_frame
	var zmax: float = map2.ZoomScale
	map2.ShowAll()
	await process_frame
	check("CST-08", is_instance_valid(map2) and zmin <= zmax and absf(zmax - map2.MaxZoomScale) < 0.001, "min zoom %.3f, max zoom %.3f, no crash (label passes %d)" % [zmin, zmax, ctr(map2, "label_passes") - passes0])

	# CST-09: pan does not redraw the static layers: only labels.
	map2.FocusMap(Vector2(700, 500), 1.0)
	await process_frame
	await process_frame
	var b0 := ctr(map2, "back_builds")
	var l0 := ctr(map2, "land_builds")
	var o0 := ctr(map2, "overlay_builds")
	var d0 := ctr(map2, "district_builds")
	var lp0 := ctr(map2, "label_passes")
	var draws0 := ctr(map2, "draw_calls")
	var t_start := Time.get_ticks_usec()
	for i in 10:
		await drag(vpc2, origin2 + map2.size * 0.5, Vector2(-14, 9), 3)
	var pan_wall := Time.get_ticks_usec() - t_start
	var d1 := ctr(map2, "district_builds")
	check("CST-09", ctr(map2, "back_builds") == b0 and ctr(map2, "land_builds") == l0 and ctr(map2, "overlay_builds") == o0,
		"10 pan drags: sea/land/decoration layers redrawn 0 times (builds %d/%d/%d unchanged)" % [b0, l0, o0])
	check("CST-09", d1 == d0, "10 pan drags: district layer redrawn %d times" % (d1 - d0))
	check("CST-09", ctr(map2, "draw_calls") > draws0, "renderer Draw ran %d times during the drags, label passes %d" % [ctr(map2, "draw_calls") - draws0, ctr(map2, "label_passes") - lp0])
	map2.Select("market")
	await process_frame
	await process_frame
	check("CST-09", ctr(map2, "back_builds") == b0 and ctr(map2, "land_builds") == l0 and ctr(map2, "overlay_builds") == o0 and ctr(map2, "district_builds") > d1,
		"selecting a district redraws the district layer only (district builds %d -> %d)" % [d1, ctr(map2, "district_builds")])
	print("INFO static layers, per build: sea %d us, land %d us (incl. building texture), decoration %d us, geometry %d us (headless CPU time, dummy renderer; NOT a device frame time)" % [
		ctr(map2, "back_us") / maxi(1, ctr(map2, "back_builds")), ctr(map2, "land_us") / maxi(1, ctr(map2, "land_builds")),
		ctr(map2, "overlay_us") / maxi(1, ctr(map2, "overlay_builds")), ctr(map2, "geometry_us") / maxi(1, ctr(map2, "geometry_builds"))])
	print("INFO per change: district layer %d us per redraw (%d redraws), labels %d us per pass (%d passes), last MapView draw call %d us, 10 pan drags %d ms wall incl. input and frames" % [
		ctr(map2, "district_us") / maxi(1, ctr(map2, "district_builds")), ctr(map2, "district_builds"),
		ctr(map2, "label_us") / maxi(1, ctr(map2, "label_passes")), ctr(map2, "label_passes"), map2.LastDrawMicroseconds, pan_wall / 1000])

	# CST-10: the flat renderer stays available for the debug toggle, and taps work with it.
	map2.UseFlatRenderer(true)
	await process_frame
	await process_frame
	var flat_ok: bool = map2.RendererName == "FlatMapRenderer" and map2.get_node_or_null("SeaLayer") == null
	map2.ShowAll()
	await process_frame
	var mk := find_district("market")
	map2.Select("slums")
	await tap(vpc2, origin2 + map2.MapToLocal(Vector2(mk["label"][0], mk["label"][1])))
	check("CST-10", flat_ok and selected(map2) == "market", "flat renderer in use, coastal layers removed, tap selects Market")
	map2.UseFlatRenderer(false)
	await process_frame
	await process_frame
	check("CST-10", map2.RendererName == "CoastalMapRenderer" and map2.get_node_or_null("SeaLayer") != null and map2.get_node_or_null("LabelLayer") != null, "switched back to the coastal look, layers rebuilt")
	var dbg := scene2.find_child("DebugFlatMap", true, false)
	check("CST-10", dbg != null and dbg is Button, "DEBUG panel has the 'Flat map renderer' toggle")

	# CST-11: New Game with several seeds: the map builds with the coastal look and opens on the starting territory at zoom 1.
	vpc2.queue_free()
	await process_frame
	var ok_seeds := 0
	var seeds := [3, 7, 62, 119, 4242]
	for seed in seeds:
		change_scene_to_file("res://scenes/main.tscn")
		for i in 3:
			await process_frame
		current_scene.get_node("%MapScreen").DebugNewGame(seed)
		for i in 4:
			await process_frame
		var m: Control = current_scene.get_node("%MapArea")
		var hq := ""
		for d in districts:
			if m.DisplayIsHeadquarters(d["id"]):
				hq = d["id"]
		var lp := Vector2(-1, -1)
		if hq != "":
			var dh := find_district(hq)
			lp = m.MapToLocal(Vector2(dh["label"][0], dh["label"][1]))
		var good: bool = m.RendererName == "CoastalMapRenderer" and hq != "" and abs(m.ZoomScale - 1.0) < 0.01 and Rect2(Vector2.ZERO, m.size).has_point(lp) and m.get_node_or_null("DecorationLayer") != null
		print("  seed %d: headquarters '%s', label at %s in a view %s, zoom %.2f" % [seed, hq, lp, m.size, m.ZoomScale])
		if good:
			ok_seeds += 1
	check("CST-11", ok_seeds == seeds.size(), "%d of %d seeds start with the coastal map, zoom 1 and the headquarters in view" % [ok_seeds, seeds.size()])

	print("RESULT: %s (%d failure(s))" % ["FAIL" if failures else "PASS", failures])
	quit(1 if failures else 0)
