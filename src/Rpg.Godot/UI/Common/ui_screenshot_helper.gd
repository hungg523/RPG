extends CanvasLayer
## Companion GDScript screenshot & UI inspection script embedded directly in every .tscn scene.
## Allows running any single screen directly via F6 in Godot Editor with working F12 / Shift+F12 / F11 tools
## even before compiling C#, while cleanly yielding to C# UiScreenshotHelper when active.

@export var screen_id: String = "Screen"
var _grid_enabled: bool = false
var _toolbar: PanelContainer
var _grid_control: Control
var _toast: Label
var _hover_label: Label
var _scale_pct: float = 100.0

func _ready() -> void:
	layer = 121
	process_mode = Node.PROCESS_MODE_ALWAYS
	var parent_node := get_parent()
	# If the parent C# UiScreenBase hasn't claimed ownership yet, register GDScript fallback mode.
	if parent_node and not parent_node.has_meta("ui_screenshot_handler_owner"):
		parent_node.set_meta("ui_screenshot_handler_owner", "gdscript")
	else:
		# C# toolbar renders inside CSharpScreenshotHelper; hide duplicate GDScript toolbar cleanly.
		visible = false
		return

	_build_gd_overlay()

func _unhandled_input(event: InputEvent) -> void:
	var parent_node := get_parent()
	if parent_node and parent_node.get_meta("ui_screenshot_handler_owner", "gdscript") != "gdscript":
		return
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_F11:
			_toggle_grid()
			get_viewport().set_input_as_handled()
		elif event.keycode == KEY_F12 and event.shift_pressed:
			_capture_png(true)
			get_viewport().set_input_as_handled()
		elif event.keycode == KEY_F12:
			_capture_png(false)
			get_viewport().set_input_as_handled()

func _toggle_grid() -> void:
	_grid_enabled = not _grid_enabled
	if _grid_control:
		_grid_control.visible = _grid_enabled
		_grid_control.queue_redraw()
	if _hover_label:
		_hover_label.visible = _grid_enabled

func _capture_png(export_json: bool) -> void:
	if _toolbar: _toolbar.visible = false
	if _grid_control: _grid_control.visible = false
	await RenderingServer.frame_post_draw
	var out_dir := ProjectSettings.globalize_path("res://screenshots")
	DirAccess.make_dir_recursive_absolute(out_dir)
	var stamp := Time.get_datetime_string_from_system(true).replace(":", "").replace("-", "")
	var png_path := out_dir.path_join("%s_%s.png" % [screen_id, stamp])
	var img := get_viewport().get_texture().get_image()
	if img.get_width() != 1920 or img.get_height() != 1080:
		img.resize(1920, 1080, Image.INTERPOLATE_LANCZOS)
	img.save_png(png_path)
	if export_json:
		var manifest := {"screenId": screen_id, "scalePercent": _scale_pct, "panels": _collect_rects(get_parent(), 0)}
		var jf := FileAccess.open(out_dir.path_join("%s_%s.layout.json" % [screen_id, stamp]), FileAccess.WRITE)
		if jf:
			jf.store_string(JSON.stringify(manifest, "\t"))
	if _toolbar: _toolbar.visible = true
	if _grid_control: _grid_control.visible = _grid_enabled
	if _toast:
		_toast.text = "Captured -> %s" % png_path
		_toast.visible = true

func _collect_rects(node: Node, depth: int) -> Array:
	var list := []
	if depth > 3: return list
	if node is Control:
		var r: Rect2 = (node as Control).get_global_rect()
		list.append({"name": node.name, "rect": {"x": r.position.x, "y": r.position.y, "w": r.size.x, "h": r.size.y}})
	for c in node.get_children():
		list.append_array(_collect_rects(c, depth + 1))
	return list

func _build_gd_overlay() -> void:
	_grid_control = Control.new()
	_grid_control.set_anchors_preset(Control.PRESET_FULL_RECT)
	_grid_control.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_grid_control.visible = false
	add_child(_grid_control)

	_toolbar = PanelContainer.new()
	_toolbar.set_anchors_preset(Control.PRESET_TOP_RIGHT)
	_toolbar.offset_left = -360
	_toolbar.offset_top = 12
	_toolbar.offset_right = -12
	_toolbar.offset_bottom = 52
	add_child(_toolbar)

	var hbox := HBoxContainer.new()
	_toolbar.add_child(hbox)
	var b1 := Button.new(); b1.text = "📷 F12"; b1.pressed.connect(func(): _capture_png(false))
	var b2 := Button.new(); b2.text = "🔍 JSON"; b2.pressed.connect(func(): _capture_png(true))
	var b3 := Button.new(); b3.text = "📐 F11"; b3.pressed.connect(_toggle_grid)
	hbox.add_child(b1); hbox.add_child(b2); hbox.add_child(b3)

	_toast = Label.new()
	_toast.visible = false
	_toast.position = Vector2(24, 24)
	add_child(_toast)
