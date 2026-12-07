extends Node
## Localization Pack for Melvor Idle 2: runtime helper.
##
## Godot translates most texts itself through the .po files. Some texts, however, are assembled in the
## game's C# code ("3 Turns", "10 minutes", "Stab, Slash") or set on controls without automatic
## translation. This script checks visible texts and replaces remaining English text.
## It only works while one of this pack's languages is selected and restores the original text when
## switching back. Always active: renaming the language buttons to the language's own name.
## It does not change game files or save games.

const MOD_DIR := "Mods/Localization Pack"
const CHECKS_PER_FRAME := 200   # known text controls re-checked per frame
const MAX_TEMPLATE_LEN := 300   # longer texts are not used as patterns
const LOG_IGNORE := ["Games by Malcs (C)"]  # texts that stay English on purpose (start of text)
const LOADER_NOTE := "Mod loader: "  # Melvor Mod Loader notes: this prefix and one or more messages

var _languages: PackedStringArray = []    # language codes of this pack, e.g. ["de"]
var _loading_label: Control
const ENGLISH_UNITS := {"units": {"day": ["day", "days"], "hour": ["hour", "hours"], "minute": ["minute", "minutes"], "second": ["second", "seconds"], "turn": ["turn", "turns"]}}
const PLURAL_SELF_TEST := "nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);"  # Russian rule for the self-check in _read_config
const LOADING_MESSAGES := ["Loading...", "Loading Game View...", "Loading Offline Progress...", "Loading Save...", "Preloading Base Game Data...", "Loading Entity Resources...", "Loading Data Editor..."]
var _loading_messages := {}
var _log_missing := false
var _log_file: FileAccess
var _logged := {}

var _active := ""          # currently active pack language ("" = off)
var _nodes: Array = []     # tracked text controls (WeakRef)
var _queue: Array = []     # newly added controls
var _pos := 0
var _written := {}         # instance_id -> text we wrote last
var _original := {}        # instance_id -> original English text
var _wrap_modes := {}      # instance_id -> [control, original autowrap mode] (wrap_anywhere only)
var _cache := {}
var _templates := {}       # keyword -> array of {re, tokens, dst}
var _rich_sources := {}
var _rich_style := RegEx.create_from_string("\\[(?:/?[bu]|/color|color=(?:#[0-9A-Fa-f]+|[A-Za-z]+))\\]")
var _rich_icon := RegEx.create_from_string("\\[img(?: [^\\]]*)?\\]res://[^\\[]+\\[/img\\]")
var _less_than_prefix := RegEx.create_from_string("(?i)less than\\s+$")
var _units := {}           # language -> settings from mod.json (time units etc.)
var _lang_names := {}      # Godot's English language name -> display name ("German, Germany" -> "Deutsch, Deutschland")
var _words_en := {}        # words from English source texts (log_missing only)
var _words_tr := {}        # words from translations (log_missing only)
var _re_digits := RegEx.create_from_string("\\d[\\d.,]*")

var _re_latin := RegEx.create_from_string("[A-Za-z]{3,}")
var _re_word := RegEx.create_from_string("[A-Za-z]{4,}")
var _re_token := RegEx.create_from_string("\\{[^{}]+\\}")
var _re_unit: RegEx      # number + time unit in English or any pack language (built in _read_config)
var _re_short_time := RegEx.create_from_string("(?<![\\p{L}\\d])\\d+[hms](?: \\d+[hms])*(?![\\p{L}\\d])")  # "1m 11s"
var _re_short_part := RegEx.create_from_string("(\\d+)([hms])")
var _item_texts := {}     # popup instance_id -> {item index: [original, written]}
var _version_bar: Control  # background panel of the game version label
var _version_home := []    # its original anchors and offsets
var _game_logo: Control    # logo in the top left corner of the game view
var _unit_words := {}     # lower-case unit word -> unit key ("sekunden" -> "second")


func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	process_priority = 100
	_read_config()
	get_tree().node_added.connect(_on_node_added)
	_add_tree(get_tree().root)


func _mod_dir() -> String:
	# Folder next to the game first: a res:// script path makes the runtime templates fail (texts stay English).
	var exe_dir := OS.get_executable_path().get_base_dir()
	for rel in [MOD_DIR, "mods/Localization Pack"]:
		var candidate := exe_dir.path_join(rel)
		if FileAccess.file_exists(candidate.path_join("mod.json")):
			return candidate
	var s = get_script()
	if s != null and not s.resource_path.is_empty():
		var script_dir: String = s.resource_path.get_base_dir()
		if FileAccess.file_exists(script_dir.path_join("mod.json")):
			return script_dir
	return exe_dir.path_join(MOD_DIR)


func _read_config() -> void:
	var base := _mod_dir()
	var f := FileAccess.open(base.path_join("mod.json"), FileAccess.READ)
	if f == null:
		push_warning("Localization Pack: mod.json not found in " + base)
		return
	var cfg = JSON.parse_string(f.get_as_text())
	if typeof(cfg) != TYPE_DICTIONARY:
		push_warning("Localization Pack: mod.json is not valid JSON")
		return
	for lang in cfg.get("languages", {}):
		_languages.append(lang)
		var catalog := _game_catalog(lang, cfg.languages[lang])
		if catalog != null:
			for source in LOADING_MESSAGES:
				_loading_messages[source] = source
				var translated := String(catalog.get_message(source))
				if not translated.is_empty():
					_loading_messages[translated] = source
		var native: String = cfg.languages[lang].get("display", cfg.languages[lang].get("name", ""))
		if not native.is_empty():  # otherwise the language list shows Godot's English name ("German, Germany")
			_lang_names[TranslationServer.get_locale_name(lang)] = native
			_lang_names[TranslationServer.get_language_name(lang.get_slice("_", 0))] = native
	_units = cfg.get("languages", {})
	# The game formats durations in the Windows language, not the game language, so accept unit words
	# of English and of every pack language and replace them with the active language's words.
	for unit in ["day", "hour", "minute", "second", "turn"]:
		_unit_words[unit] = unit
		_unit_words[unit + "s"] = unit
	for lang in _units:
		var names: Dictionary = _units[lang].get("units", {})
		for unit in names:
			for form in names[unit]:
				_unit_words[String(form).to_lower()] = unit
	var words := _unit_words.keys()
	words.sort_custom(func(a, b): return a.length() > b.length())
	var alternatives := PackedStringArray()
	for w in words:
		alternatives.append(_escape(w))
	_re_unit = RegEx.create_from_string("(?i)(?<![\\p{Latin}\\d])(\\d+(?:[.,]\\d+)?) ?(" + "|".join(alternatives) + ")(?!\\p{Latin})")
	_log_missing = cfg.get("log_missing", false)
	# Self-check of the plural rule evaluation (Russian rule): 1, 2, 5, 11, 12, 21, 22, 111
	var got := []
	for n in [1, 2, 5, 11, 12, 21, 22, 111]:
		got.append(_plural_rule_index(PLURAL_SELF_TEST, n))
	if got != [0, 1, 2, 2, 2, 0, 1, 2]:
		push_warning("Localization Pack: plural rule self-check failed: %s" % [got])
	print("Localization Pack %s loaded, languages: %s" % [cfg.get("version", "?"), ", ".join(_languages)])


func _process(_delta: float) -> void:
	if is_instance_valid(_loading_label):
		_update_loading_message(_loading_label)
	var lang := _pack_language(TranslationServer.get_locale())
	if lang != _active:
		if _active != "":
			_restore_all()
		_active = lang
		_cache.clear()
		_written.clear()
		if lang != "":
			_build_templates(lang)
		_refresh_language_views()
	for n in _queue:
		_check(n)
	_queue.clear()
	var count := mini(CHECKS_PER_FRAME, _nodes.size())
	for i in count:
		if _pos >= _nodes.size():
			_pos = 0
		var n = _nodes[_pos].get_ref()
		if n == null:
			_nodes.remove_at(_pos)
		else:
			_check(n)
			_pos += 1


func _pack_language(locale: String) -> String:
	if locale in _languages:  # exact first: zh_CN and zh_TW share the language part
		return locale
	for lang in _languages:
		# Same language part is enough: a saved setting "de" still activates the pack language "de_DE"
		if locale.get_slice("_", 0) == lang.get_slice("_", 0):
			return lang
	return ""


func _add_tree(n: Node) -> void:
	_on_node_added(n)
	for c in n.get_children():
		_add_tree(c)


func _on_node_added(n: Node) -> void:
	if n is Control and "TimeUpdateTimer" in n and "LastSavedTime" in n and "LastCloudSavedTime" in n:
		if n.is_node_ready():
			_bind_save_times(n)
		else:
			n.ready.connect(_bind_save_times.bind(n), CONNECT_ONE_SHOT)
	elif n is PanelContainer and n.has_method("UpdatePurchaseQuantity") and "_purchaseQuantity" in n:
		n.add_to_group(&"LocalizationPackShopCards")
	elif n is Control and n.has_method("PopulateCategoryList") and "ShowHiddenCheckBox" in n and n.has_method("Update"):
		n.add_to_group(&"LocalizationPackCategoryFilters")
	elif n is Control and n.has_method("UpdateStats") and "AccuracyStanceLabel" in n:
		n.add_to_group(&"LocalizationPackOffensiveStats")
	elif n is Control and n.name == &"Container" and n.get_parent() != null and n.get_parent().name == &"GameVersion":
		_move_version_info.call_deferred(n)
	elif n is TextureRect and n.get_parent() != null and n.get_parent().name == &"LogoContainer":
		_game_logo = n
		n.item_rect_changed.connect(_place_version_info, CONNECT_DEFERRED)
		n.visibility_changed.connect(_place_version_info, CONNECT_DEFERRED)
		_place_version_info.call_deferred()
	elif n is Control and n.has_method("UpdateDisplaySizeOptions") and n.has_method("GetMsaaLevelText") and "ScreenDropdown" in n:
		n.add_to_group(&"LocalizationPackDisplaySettings")
	elif n is SpinBox:  # tracker target level: prefix "Level"
		n.add_to_group(&"LocalizationPackSpinBoxes")
		_translate_spin_box.call_deferred(n)
	if n is OptionButton:  # tracker period list: items "1 minute", "10 minutes" set by the game
		var popup: PopupMenu = n.get_popup()
		popup.about_to_popup.connect(_translate_items.bind(popup))
	if n is Label or n is RichTextLabel or n is Button:
		if n.name == &"Message" and n.get_path() == ^"/root/Main/LoadingScreen/ColorRect/Message":
			_loading_label = n
		_nodes.append(weakref(n))
		_queue.append(n)


func _bind_save_times(menu: Control) -> void:
	var timer: Timer = menu.get("TimeUpdateTimer")
	var local_time: Label = menu.get("LastSavedTime")
	var cloud_time: Label = menu.get("LastCloudSavedTime")
	if timer == null or local_time == null or cloud_time == null:
		return
	var refresh := _refresh_save_times.bind(local_time, cloud_time)
	if not timer.timeout.is_connected(refresh):
		timer.timeout.connect(refresh, CONNECT_DEFERRED)
	if not menu.visibility_changed.is_connected(refresh):
		menu.visibility_changed.connect(refresh, CONNECT_DEFERRED)


func _refresh_save_times(local_time: Label, cloud_time: Label) -> void:
	_check(local_time)
	_check(cloud_time)


# The game version ("Melvor Idle 2: v0.11.7-alpha") sits at the top centre over the window title and the
# skill header. In the game view, show it right of the logo in the top left corner, centred on the logo.
func _move_version_info(container: Control) -> void:
	var bar = container.get_node_or_null(^"Control/Background") if is_instance_valid(container) else null
	if bar is Control:
		_version_bar = bar
		_version_home = [bar.anchor_left, bar.anchor_top, bar.anchor_right, bar.anchor_bottom, bar.offset_left, bar.offset_top, bar.offset_right, bar.offset_bottom]
		_place_version_info()


func _place_version_info() -> void:
	if not is_instance_valid(_version_bar) or _version_home.is_empty():
		return
	var home: Array = _version_home
	var values := home
	if is_instance_valid(_game_logo) and _game_logo.is_visible_in_tree():
		var logo := _game_logo.get_global_rect()
		var width: float = home[6] - home[4]
		var height: float = home[7] - home[5]
		var left := logo.end.x + 8.0
		var top := logo.get_center().y - height / 2.0
		values = [0.0, 0.0, 0.0, 0.0, left, top, left + width, top + height]
	for k in 4:
		_version_bar.set(["anchor_left", "anchor_top", "anchor_right", "anchor_bottom"][k], values[k])
	for k in 4:
		_version_bar.set(["offset_left", "offset_top", "offset_right", "offset_bottom"][k], values[k + 4])


func _translate_items(popup: PopupMenu) -> void:
	var items: Dictionary = _item_texts.get(popup.get_instance_id(), {})
	for i in popup.item_count:
		var s := popup.get_item_text(i)
		var entry: Array = items.get(i, [])
		var original: String = entry[0] if not entry.is_empty() and entry[1] == s else s
		var t := _convert(original) if _active != "" else original
		items[i] = [original, t]
		if t != s:
			popup.set_item_text(i, t)
	_item_texts[popup.get_instance_id()] = items


func _translate_spin_box(box) -> void:
	if not is_instance_valid(box):
		return
	for property in ["prefix", "suffix"]:
		var meta: String = "localization_pack_" + property
		var s: String = box.get(property)
		var entry: Array = box.get_meta(meta, [])
		var original: String = entry[0] if not entry.is_empty() and entry[1] == s else s
		var t := _convert(original) if _active != "" and not original.is_empty() else original
		box.set_meta(meta, [original, t])
		if t != s:
			box.set(property, t)


func _refresh_language_views() -> void:
	for box in get_tree().get_nodes_in_group(&"LocalizationPackSpinBoxes"):
		_translate_spin_box(box)
	for card in get_tree().get_nodes_in_group(&"LocalizationPackShopCards"):
		var quantity: int = card.get("_purchaseQuantity")
		if card.is_node_ready() and quantity >= 0:
			card.set("_purchaseQuantity", -1)
			card.call("UpdatePurchaseQuantity")
			if card.get("_purchaseQuantity") == -1:
				card.set("_purchaseQuantity", quantity)
	for view in get_tree().get_nodes_in_group(&"LocalizationPackCategoryFilters"):
		if view.is_node_ready():
			view.call("Update")
	for view in get_tree().get_nodes_in_group(&"LocalizationPackOffensiveStats"):
		if view.is_node_ready():
			view.call("UpdateStats")
	# The game's own update (DisplaySettingsView.UpdateTranslations) stops with an exception at the window
	# size list (it expects all sizes, the list only holds those that fit the screen), so the size, screen
	# and anti-aliasing lists keep the previous language. Fill them again the way the game does.
	for view in get_tree().get_nodes_in_group(&"LocalizationPackDisplaySettings"):
		if not view.is_node_ready():
			continue
		view.call("UpdateDisplaySizeOptions")
		var screens = view.get("ScreenDropdown")
		if screens != null:
			for i in int(screens.get("ItemCount")):  # FormatScreenOption cannot be called from here: same text "Monitor {0}"
				screens.call("SetItemText", i, _t("Monitor {0}").replace("{0}", str(i)))
		var msaa = view.get("MsaaDropdown")
		if msaa != null:
			for i in int(msaa.get("ItemCount")):  # items in the order of Viewport.MSAA: off, 2x, 4x, 8x
				msaa.call("SetItemText", i, view.call("GetMsaaLevelText", i))


func _update_loading_message(n) -> void:
	if not n.is_visible_in_tree() or not _loading_messages.has(n.text):
		return
	var loading := String(TranslationServer.translate(_loading_messages[n.text]))
	if n.text != loading:
		n.text = loading


func _check(n) -> void:
	if not is_instance_valid(n) or not n.is_visible_in_tree():
		return
	if _active != "":
		_apply_wrap(n)
	var s: String = n.text
	if s.is_empty():
		if _active != "" and n is RichTextLabel:
			var rendered: String = n.get_parsed_text()
			# Labels filled with append_text (quest requirements, for example) have no readable source text
			if not _rich_sources.has(rendered) and not n.name in [&"Description", &"CustomDescription", &"InstructionLabel", &"CustomRewardsLabel"]:
				return
			var rich_id: int = n.get_instance_id()
			if _written.get(rich_id) == rendered:
				return
			_written[rich_id] = rendered
			_original.erase(rich_id)
			var source: String = _rich_sources.get(rendered, rendered)
			var translated := _t(source)
			if translated != source:
				_original[rich_id] = source
				_written[rich_id] = translated
				n.text = translated
		return
	if n is Button and _lang_names.has(s):
		n.text = _lang_names[s]
		return
	# English: the game writes durations in the Windows language ("19 Minuten"), so only the units are replaced.
	var english := _active == "" and TranslationServer.get_locale().begins_with("en")
	if _active == "" and not english:
		return
	var id: int = n.get_instance_id()
	if _written.get(id, "") == s:
		return
	var t := _replace_units(s) if english else _convert(s)
	if t != s:
		_original[id] = s
		n.text = t
	else:
		_original.erase(id)
	_written[id] = t


# Languages without spaces (wrap_anywhere in mod.json) never break at word boundaries, so long
# texts run past their box. Let word-wrapping controls break anywhere while such a language is active.
func _apply_wrap(n) -> void:
	if not _units.get(_active, {}).get("wrap_anywhere", false) or not "autowrap_mode" in n:
		return
	var mode: int = n.autowrap_mode
	if mode == TextServer.AUTOWRAP_WORD or mode == TextServer.AUTOWRAP_WORD_SMART:
		_wrap_modes[n.get_instance_id()] = [weakref(n), mode]
		n.autowrap_mode = TextServer.AUTOWRAP_ARBITRARY


func _restore_all() -> void:
	for entry in _wrap_modes.values():
		var c = entry[0].get_ref()
		if c != null and c.autowrap_mode == TextServer.AUTOWRAP_ARBITRARY:
			c.autowrap_mode = entry[1]
	_wrap_modes.clear()
	for ref in _nodes:
		var n = ref.get_ref()
		if n == null:
			continue
		var id: int = n.get_instance_id()
		if _original.has(id) and n.text == _written.get(id, ""):
			n.text = _original[id]
	_original.clear()


func _convert(s: String) -> String:
	if _cache.has(s):
		return _cache[s]
	var t := _short_units(_translate(s))
	if _cache.size() > 20000:
		_cache.clear()
	_cache[s] = t
	if _log_missing and t == s and _looks_english(s) and not _ignored(s):
		var key := _re_digits.sub(s, "#", true)  # report counters like "(5 / 11,258)" only once
		if not _logged.has(key):
			_logged[key] = true
			_log_line(s)
	return t


## "1m 11s" (tracker time to level, game formats it in English) with the unit letters of the active
## language, taken from its translation of "--h --m --s" ("--ч --м --с", "-- giờ -- phút -- giây").
func _short_units(s: String) -> String:
	var matches := _re_short_time.search_all(s)
	if matches.is_empty():
		return s
	var units := _t("--h --m --s")
	var parts := units.split("--")
	if parts.size() != 4 or units == "--h --m --s":
		return s
	var letters := {"h": parts[1].strip_edges(false, true), "m": parts[2].strip_edges(false, true), "s": parts[3].strip_edges(false, true)}
	for i in range(matches.size() - 1, -1, -1):
		var m: RegExMatch = matches[i]
		var pieces := PackedStringArray()
		for p in _re_short_part.search_all(m.get_string()):
			pieces.append(p.get_string(1) + letters[p.get_string(2)])
		s = s.substr(0, m.get_start()) + " ".join(pieces) + s.substr(m.get_end())
	return s


func _ignored(s: String) -> bool:
	for prefix in LOG_IGNORE:
		if s.begins_with(prefix):
			return true
	return false


## More words that only occur in English source texts than words that only occur in translations.
func _looks_english(s: String) -> bool:
	var en := 0
	var other := 0
	for m in _re_latin.search_all(s):
		var w := m.get_string().to_lower()
		var in_en := _words_en.has(w)
		var in_tr := _words_tr.has(w)
		if in_en and not in_tr:
			en += 1
		elif in_tr and not in_en:
			other += 1
	return en > other


func _translate(s: String) -> String:
	if not _re_latin.search(s):
		return s
	var t := _t(s)
	if t != s:
		return t
	if s.begins_with(LOADER_NOTE):
		return _translate_note(s)
	var core := s.strip_edges()
	if core != s and _t(core) != core:
		return s.replace(core, _t(core))
	if ", " in core:
		var parts := core.split(", ")
		var out := PackedStringArray()
		for p in parts:
			var tp := _t(p)
			if tp == p:
				break
			out.append(tp)
		if out.size() == parts.size():
			return s.replace(core, ", ".join(out))
	t = _from_template(core)
	if t != core:
		return s.replace(core, _replace_units(t))
	return _replace_units(s)


## A Mod Loader note: "Mod loader: " and messages joined by spaces, each translated on its own (exact text or
## pattern). The note stays as it is unless every message is known.
func _translate_note(s: String) -> String:
	var out := PackedStringArray([_t(LOADER_NOTE.strip_edges())])
	var rest := s.substr(LOADER_NOTE.length())
	while not rest.is_empty():
		var end := rest.find(". ")
		while true:  # shortest piece ending in "." that is a known message
			var piece := rest if end < 0 else rest.substr(0, end + 1)
			var t := _t(piece)
			if t == piece:
				t = _from_template(piece)
			if t != piece:
				out.append(t)
				rest = "" if end < 0 else rest.substr(end + 2)
				break
			if end < 0:
				return s
			end = rest.find(". ", end + 1)
	return " ".join(out)


## Build patterns from all translated entries with placeholders, e.g. "{0:N0} Unlocks Available".
func _build_templates(lang: String) -> void:
	_templates.clear()
	_rich_sources.clear()
	var trans := _game_catalog(lang, _units.get(lang, {}))
	if trans == null:
		return
	_words_en.clear()
	_words_tr.clear()
	# Other mods' texts (Languages/Mods/<Mod>/<same file name>) can hold patterns as well.
	var catalogs: Array[Translation] = [trans]
	var mods_dir := _mod_dir().path_join("Languages/Mods")
	var file_name := String(_units.get(lang, {}).get("file", "")).get_file()
	if not file_name.is_empty() and DirAccess.dir_exists_absolute(mods_dir):
		for d in DirAccess.get_directories_at(mods_dir):
			var path := mods_dir.path_join(d).path_join(file_name)
			if FileAccess.file_exists(path):
				var extra = load(path)
				if extra is Translation:
					catalogs.append(extra)
	for catalog in catalogs:
		for src in catalog.get_message_list():
			var dst := String(catalog.get_message(src))
			if "[" in src and "{" not in src and dst != src:
				var plain := _rich_style.sub(_rich_icon.sub(src, " ", true), "", true)
				if plain != src and "[" not in plain and not _rich_sources.has(plain):
					_rich_sources[plain] = src
			if _log_missing:
				for m in _re_latin.search_all(src):
					_words_en[m.get_string().to_lower()] = true
				for m in _re_latin.search_all(dst):
					_words_tr[m.get_string().to_lower()] = true
			if src.length() > MAX_TEMPLATE_LEN or not "{" in src:
				continue
			if dst.is_empty() or dst == src:
				continue
			var pattern := "^"
			var tokens := []
			var literal := ""
			var pos := 0
			for m in _re_token.search_all(src):
				var lit := src.substr(pos, m.get_start() - pos)
				pattern += _escape(lit) + "(.+?)"
				literal += lit + " "
				tokens.append(m.get_string())
				pos = m.get_end()
			pattern += _escape(src.substr(pos)) + "$"
			literal += src.substr(pos)
			var key := ""
			for w in _re_word.search_all(literal):
				if w.get_string().length() > key.length():
					key = w.get_string()
			if key.is_empty() or tokens.is_empty():
				continue
			var re := RegEx.new()
			if re.compile(pattern) != OK:
				continue
			key = key.to_lower()
			if not _templates.has(key):
				_templates[key] = []
			_templates[key].append({"re": re, "tokens": tokens, "dst": dst})


## The pack's catalog of the game's texts for lang. TranslationServer.get_translation_object() may return
## another catalog of the same language instead (Languages/Mods/ModLoader).
func _game_catalog(lang: String, entry: Dictionary) -> Translation:
	var path := _mod_dir().path_join(String(entry.get("file", "")))
	var catalog = load(path) if FileAccess.file_exists(path) else null
	return catalog if catalog is Translation else TranslationServer.get_translation_object(lang)


func _from_template(s: String) -> String:
	var tried := {}
	for w in _re_word.search_all(s):
		var key := w.get_string().to_lower()
		if tried.has(key) or not _templates.has(key):
			continue
		tried[key] = true
		for tpl in _templates[key]:
			var m: RegExMatch = tpl.re.search(s)
			if m == null:
				continue
			var out: String = tpl.dst
			for i in tpl.tokens.size():
				var v := m.get_string(i + 1)
				out = out.replace(tpl.tokens[i], _t(v))
			return out
	return s


## "10 minutes" or "10 Minuten" -> words of the active language, using the units from mod.json.
func _replace_units(s: String) -> String:
	var settings: Dictionary = _units.get(_active, {}) if _active != "" else ENGLISH_UNITS
	var names: Dictionary = settings.get("units", {})
	if names.is_empty() or _re_unit == null:
		return s
	var matches := _re_unit.search_all(s)
	var out := s
	var separator: String = settings.get("unit_separator", " ")
	var less_than: String = settings.get("less_than", "")
	if _active == "":
		# English: leave texts the game wrote in English ("3 Turns"); fix those with a unit word of another
		# language ("1 Minute 1 Sekunde"; "Minute" alone is the same word in German and English).
		var foreign := false
		for m in matches:
			var word := m.get_string(2).to_lower()
			var unit: String = _unit_words.get(word, "")
			if not (unit in names and word in names[unit]):
				foreign = true
		if not foreign:
			return s
	for i in range(matches.size() - 1, -1, -1):
		var m: RegExMatch = matches[i]
		var unit: String = _unit_words.get(m.get_string(2).to_lower(), "")
		if not names.has(unit):
			continue
		var forms: Array = names[unit]
		var value := m.get_string(1) + separator + String(forms[_plural_index(m.get_string(1), forms.size())])
		var prefix := out.substr(0, m.get_start())
		if not less_than.is_empty():
			var qualifier := _less_than_prefix.search(prefix)
			if qualifier != null:
				prefix = prefix.substr(0, qualifier.get_start())
				value = less_than.replace("{0}", value)
		out = prefix + value + out.substr(m.get_end())
	return out


## Which of the unit forms in mod.json fits the number. Two forms: "1" singular, else plural (as before).
## More forms (Polish: 1 / 2-4 / 5+): the "plural_forms" rule from mod.json, so no language is named here.
## Not Godot's get_plural_message: Godot 4.7 returns wrong forms for the Russian rule ("1 минуты").
func _plural_index(number: String, count: int) -> int:
	if count <= 2 or not number.is_valid_int():
		# Decimals ("1.5") take the second form: plural in two-form languages, Polish "1,5 sekundy".
		return 0 if number == "1" else mini(1, count - 1)
	var index := _plural_rule_index(String(_units.get(_active, {}).get("plural_forms", "")), number.to_int())
	return clampi(index, 0, count - 1) if index >= 0 else mini(1, count - 1)


## Form index for n from a gettext rule ("nplurals=3; plural=(n==1 ? 0 : ...);"), -1 if it cannot be read.
func _plural_rule_index(forms: String, n: int) -> int:
	var start := forms.find("plural=")
	if start < 0:
		return -1
	return _eval_plural(forms.substr(start + 7).strip_edges().trim_suffix(";"), n)


## Evaluates a C ternary chain "c1 ? 0 : c2 ? 1 : 2"; the conditions go to Godot's Expression.
func _eval_plural(rule: String, n: int) -> int:
	var e := rule.strip_edges()
	while e.begins_with("(") and _paren_end(e) == e.length() - 1:
		e = e.substr(1, e.length() - 2).strip_edges()
	var question := -1
	var colon := -1
	var depth := 0
	var nested := 0
	for i in e.length():
		var c := e[i]
		if c == "(":
			depth += 1
		elif c == ")":
			depth -= 1
		elif depth == 0 and c == "?":
			if question < 0:
				question = i
			else:
				nested += 1
		elif depth == 0 and c == ":" and question >= 0:
			if nested == 0:
				colon = i
				break
			nested -= 1
	if question < 0:
		var value = _eval_condition(e, n)
		return -1 if value == null else int(value)
	if colon < 0:
		return -1
	var condition = _eval_condition(e.substr(0, question), n)
	if condition == null:
		return -1
	return _eval_plural(e.substr(question + 1, colon - question - 1) if condition else e.substr(colon + 1), n)


## Index of the bracket that closes the "(" at position 0.
func _paren_end(e: String) -> int:
	var depth := 0
	for i in e.length():
		if e[i] == "(":
			depth += 1
		elif e[i] == ")":
			depth -= 1
			if depth == 0:
				return i
	return -1


func _eval_condition(code: String, n: int) -> Variant:
	var expr := Expression.new()
	if expr.parse(code.replace("&&", " and ").replace("||", " or "), ["n"]) != OK:
		return null
	var value = expr.execute([n])
	return null if expr.has_execute_failed() else value


func _escape(s: String) -> String:
	var out := ""
	for c in s:
		if c in "\\.^$|?*+()[]{}":
			out += "\\"
		out += c
	return out


func _log_line(s: String) -> void:
	if _log_file == null:
		# Append across game sessions; tools/add_texts.py --missing collects the file later.
		var path := "user://localization_pack_missing.txt"
		if FileAccess.file_exists(path):
			_log_file = FileAccess.open(path, FileAccess.READ_WRITE)
			if _log_file != null:
				_log_file.seek_end()
		else:
			_log_file = FileAccess.open(path, FileAccess.WRITE)
		if _log_file == null:
			_log_missing = false
			return
	_log_file.store_line(s.c_escape())
	_log_file.flush()


func _t(s: String) -> String:
	return String(TranslationServer.translate(s))
