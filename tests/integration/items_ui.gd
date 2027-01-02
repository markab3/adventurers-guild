# Integration check: items, Storehouse inventory and supplier contacts on the Holdings screen (cases IC-01..IC-09).
# Run from the repo root (after `godot --headless --path game --import` and `dotnet build game`):
#   godot --headless --path game --script "$PWD/tests/integration/items_ui.gd"
# Exit code 0 = all checks passed, 1 = at least one failed. Prints PASS/FAIL per case.
# Card "Items, storehouse inventory and supplier contacts" (docs/features/guild-assets.md). Items, values, capacity (40) and stock
# lists are MOCK. Items and contacts are put in with the DEBUG controls of the Holdings screen (debug builds), as no mission yields them yet:
#   IC-01 no Storehouse: the Contacts section is at the bottom of the list ("No supplier contacts yet"); the DEBUG item button answers "No storehouse space"
#   IC-02 a Storehouse drill-down shows the capacity "0 of 40", "Empty" and the same Back button
#   IC-03..IC-04 items listed with name, kind, quantity and value; the capacity line counts units ("6 of 40")
#   IC-05 fourteen adds fill exactly 40 of 40 with one row per item id; the 15th is refused and changes nothing (stacking is in the xUnit tests)
#   IC-06 a full Storehouse refuses (message "No storehouse space"), capacity never above 40
#   IC-07..IC-08 contacts listed with district and item kinds (1 or 2 kinds from the district's stock), one per district
#   IC-09 the Guild screen is unaffected (no Contacts section, no item rows); the Holdings list scrolls (touch scroll component)
# Headless uses the dummy renderer: nodes, text and state are real, nothing is drawn.
extends SceneTree

var failures := 0

func check(id: String, ok: bool, detail: String) -> void:
	print("%s %s: %s" % ["PASS" if ok else "FAIL", id, detail])
	if not ok:
		failures += 1

func frames() -> void:
	for i in 3:
		await process_frame

func label(n: Node, node_name: String) -> String:
	var l: Node = n.find_child(node_name, true, false)
	return "" if l == null else l.text

func press(n: Node, node_name: String) -> void:
	var b: Button = n.find_child(node_name, true, false)
	b.pressed.emit()
	await frames()

func list_names(screen: Node) -> Array:
	return screen.find_child("List", true, false).get_children().filter(func(c): return not c.is_queued_for_deletion()).map(func(c): return String(c.name))

func _initialize() -> void:
	var vpc := SubViewport.new()
	vpc.size = Vector2i(390, 844)
	root.add_child(vpc)
	var scene: Control = load("res://scenes/main.tscn").instantiate()
	vpc.add_child(scene)
	await frames()
	var hs: Control = scene.get_node("%HoldingsScreen")
	var guild: Control = scene.get_node("%GuildScreen")
	scene.get_node("%HoldingsTab").button_pressed = true
	await frames()

	# IC-01: no Storehouse yet.
	var names := list_names(hs)
	var contacts_at := names.find("Contacts")
	var last_building := -1
	for i in names.size():
		if names[i].begins_with("Building_"):
			last_building = i
	check("IC-01", contacts_at > last_building and last_building >= 0, "the Contacts section (%d) comes after the holdings (%d)" % [contacts_at, last_building])
	check("IC-01", label(hs, "ContactsHeading") == "Contacts" and label(hs, "NoContactsLabel") == "No supplier contacts yet", "heading '%s', empty line '%s'" % [label(hs, "ContactsHeading"), label(hs, "NoContactsLabel")])
	check("IC-01", hs.find_child("DebugAddItem", true, false) != null and hs.find_child("DebugAddContact", true, false) != null, "the DEBUG buttons exist in this debug build")
	await press(hs, "DebugAddItem")
	check("IC-01", label(hs, "DebugResult") == "No storehouse space", "DEBUG add with no Storehouse says '%s'" % label(hs, "DebugResult"))

	# IC-02: a Storehouse in the Docks, opened.
	scene.get_node("%MapScreen").DebugAddHolding("Storehouse", "docks")
	scene.get_node("%MapTab").button_pressed = true
	await frames()
	scene.get_node("%HoldingsTab").button_pressed = true
	await frames()
	var store_id: String = ""
	for b in hs.find_children("Building_*", "Button", true, false):
		if b.get_meta("kind") == "Storehouse" and not b.is_queued_for_deletion():
			store_id = b.get_meta("building")
	check("IC-02", store_id != "", "the Holdings list has the Storehouse row (%s)" % store_id)
	check("IC-02", hs.OpenHolding(store_id), "opens the Storehouse")
	await frames()
	check("IC-02", hs.find_child("InventoryView", true, false) != null and label(hs, "CapacityLabel") == "0 of 40" and label(hs, "EmptyInventoryLabel") == "Empty", "capacity '%s', '%s'" % [label(hs, "CapacityLabel"), label(hs, "EmptyInventoryLabel")])
	check("IC-02", hs.find_child("BackButton", true, false) != null and label(hs, "NoInventoryLabel") == "", "the same Back button, the old 'No inventory system yet' line is gone")
	hs.CloseHolding()
	await frames()

	# IC-03, IC-04: three debug adds: 1 x Smuggled Spirits, 2 x Fine Silks, 3 x Forbidden Tomes = 6 units.
	for i in 3:
		await press(hs, "DebugAddItem")
	check("IC-03", label(hs, "DebugResult") == "Added 3 x Forbidden Tomes", "last DEBUG message '%s'" % label(hs, "DebugResult"))
	hs.OpenHolding(store_id)
	await frames()
	var silks: Node = hs.find_child("Item_fine_silks", true, false)
	check("IC-03", hs.find_child("Item_smuggled_spirits", true, false) != null and silks != null and hs.find_child("Item_forbidden_tomes", true, false) != null, "three item rows")
	check("IC-03", silks != null and label(silks, "NameLabel") == "Fine Silks" and silks.find_child("Tag", true, false).get_child(0).text == "CONTRABAND" and label(silks, "QuantityLabel") == "x2" and label(silks, "ValueLabel") == "90 gold", "Fine Silks: name, kind tag, quantity '%s', value '%s' (2 x 45 MOCK)" % [label(silks, "QuantityLabel") if silks else "", label(silks, "ValueLabel") if silks else ""])
	check("IC-04", label(hs, "CapacityLabel") == "6 of 40", "capacity line '%s'" % label(hs, "CapacityLabel"))
	hs.CloseHolding()
	await frames()

	# IC-05: stacking. Fill the catalogue round (14 items), then the first item again: still one row per id.
	for i in 11:
		await press(hs, "DebugAddItem")   # items 4..14 (quantities 4,5,1,2,3,4,5,1,2,3,4)
	await press(hs, "DebugAddItem")         # the 15th add is Smuggled Spirits again, 5 more
	hs.OpenHolding(store_id)
	await frames()
	var rows := hs.find_children("Item_*", "HBoxContainer", true, false).filter(func(r): return not r.is_queued_for_deletion())
	var spirits: Node = hs.find_child("Item_smuggled_spirits", true, false)
	var used := int(label(hs, "CapacityLabel").split(" ")[0])
	# Adds 4 to 14 bring the Storehouse to exactly 40 of 40 (quantities 1..14 cycle 1,2,3,4,5), so Spirits stay x1 (the refusal of a 15th add is IC-06).
	check("IC-05", spirits != null and label(spirits, "QuantityLabel") == "x1" and used == 40, "Smuggled Spirits is x1, capacity %d" % used)
	var ids := rows.map(func(r): return r.name)
	var unique := {}
	for i in ids:
		unique[i] = true
	check("IC-05", ids.size() == unique.size() and ids.size() <= 14, "%d rows, one per item id" % ids.size())

	# IC-06: keep adding until refused; never more than 40.
	hs.CloseHolding()
	await frames()
	var refused := false
	for i in 40:
		await press(hs, "DebugAddItem")
		if label(hs, "DebugResult") == "No storehouse space":
			refused = true
			break
	hs.OpenHolding(store_id)
	await frames()
	used = int(label(hs, "CapacityLabel").split(" ")[0])
	check("IC-06", refused and used <= 40 and used >= 36, "a full Storehouse refuses with 'No storehouse space'; capacity line '%s' (the add is at most 5 units)" % label(hs, "CapacityLabel"))
	hs.CloseHolding()
	await frames()

	# IC-07, IC-08: contacts.
	await press(hs, "DebugAddContact")
	check("IC-07", label(hs, "DebugResult").begins_with("New supplier contact: Docks"), "DEBUG message '%s'" % label(hs, "DebugResult"))
	var c1: Node = hs.find_child("Contact_player_contact_docks", true, false)
	var kinds := label(c1, "DetailLabel").split(", ") if c1 != null else PackedStringArray()
	var docks_stock := ["Smuggled Spirits", "Rare Spices", "Poppy Tar", "Fine Silks"]
	var all_in_stock := kinds.size() > 0
	for k in kinds:
		if not docks_stock.has(k):
			all_in_stock = false
	check("IC-07", c1 != null and label(c1, "NameLabel") == "Docks" and kinds.size() in [1, 2] and all_in_stock, "contact in Docks with item kinds '%s' (1 or 2 from the Docks stock list)" % (label(c1, "DetailLabel") if c1 else ""))
	check("IC-07", hs.find_child("NoContactsLabel", true, false) == null, "the empty line is gone")
	await press(hs, "DebugAddContact")
	check("IC-08", hs.find_child("Contact_player_contact_smugglers_shore", true, false) != null and hs.find_child("Contact_player_contact_docks", true, false) != null, "a second contact in another district; the Docks one stays (at most one per district)")
	var n_contacts := hs.find_children("Contact_*", "PanelContainer", true, false).filter(func(c): return not c.is_queued_for_deletion()).size()
	check("IC-08", n_contacts == 2, "%d contact cards" % n_contacts)

	# IC-09: the Guild screen is unaffected; the Holdings list is scrollable (StoneScroll).
	scene.get_node("%GuildTab").button_pressed = true
	await frames()
	check("IC-09", guild.find_child("Contacts", true, false) == null and guild.find_children("Item_*", "", true, false).is_empty() and guild.find_child("CapacityLabel", true, false) == null, "no Contacts, item rows or capacity on the Guild screen")
	scene.get_node("%HoldingsTab").button_pressed = true
	await frames()
	var scroll: Node = hs.find_child("Scroll", true, false)
	check("IC-09", scroll is ScrollContainer and scroll.get_script() != null, "the Holdings list scrolls with the touch scroll component (%s)" % (scroll.get_script().resource_path if scroll and scroll.get_script() else "none"))

	print("RESULT: %s (%d failures)" % ["PASS" if failures == 0 else "FAIL", failures])
	quit(1 if failures > 0 else 0)
