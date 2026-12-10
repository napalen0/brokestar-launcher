using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Foxhound
{
	// LARP's mouse and keyboard: the controls.ini F10 -> Controls edits (crates/larp-hle/src/modules/gameinput/mouse.rs),
	// by the same rules: a binding edited makes the profile Custom; Modern takes every binding out of the file (the
	// built-in defaults), Classic writes its whole preset; key names as LARP writes them (vk_name).
	internal static class LarpControls
	{
		private sealed class Control
		{
			public string Key;
			public string Group;
			public string Default;
			public string[] Aliases;

			public Control(string key, string group, string otherwise, params string[] aliases)
			{
				Key = key;
				Group = group;
				Default = otherwise;
				Aliases = aliases;
			}
		}

		// LARP's CONTROLS (its order inside each group), with their default keys and old names.
		private static readonly Control[] Controls = new Control[]
		{
			new Control("move_up", "foot", "W", "moveup"),
			new Control("move_down", "foot", "S", "movedown"),
			new Control("move_left", "foot", "A", "moveleft"),
			new Control("move_right", "foot", "D", "moveright"),
			new Control("sprint", "foot", "Shift", "a"),
			new Control("jump", "foot", "Space", "x"),
			new Control("reload", "foot", "R", "b"),
			new Control("enter_vehicle", "foot", "F", "y"),
			new Control("interact", "foot", "E"),
			new Control("weapon_wheel", "foot", "Tab", "lb"),
			new Control("cover", "foot", "Q", "rb"),
			new Control("crouch", "foot", "Ctrl", "ls"),
			new Control("look_behind", "foot", "C", "rs"),
			new Control("focus", "foot", "CapsLock"),
			new Control("shoot_key", "foot", "X", "rt"),
			new Control("aim_key", "foot", "Z", "lt"),
			new Control("walk", "foot", "none"),
			new Control("handbrake", "vehicle", "Space"),
			new Control("horn", "vehicle", "none"),
			new Control("radio_wheel", "vehicle", "none"),
			new Control("headlights", "vehicle", "none"),
			new Control("menu", "menus", "Esc", "start"),
			new Control("view", "menus", "V", "back", "select"),
			new Control("dpad_up", "menus", "Up", "dpadup"),
			new Control("dpad_down", "menus", "Down", "dpaddown"),
			new Control("dpad_left", "menus", "Left", "dpadleft"),
			new Control("dpad_right", "menus", "Right", "dpadright"),
			new Control("right_stick_mouse", "menus", "Alt", "rightstickmouse"),
			new Control("left_stick_drag", "menus", "none"),
			new Control("right_stick_drag", "menus", "none"),
			new Control("flight_throttle_up", "flight", "none"),
			new Control("flight_throttle_down", "flight", "none"),
			new Control("flight_yaw_left", "flight", "none"),
			new Control("flight_yaw_right", "flight", "none"),
			new Control("flight_pitch_down", "flight", "none"),
			new Control("flight_pitch_up", "flight", "none"),
			new Control("flight_roll_left", "flight", "none"),
			new Control("flight_roll_right", "flight", "none"),
			new Control("flight_fire", "flight", "none"),
			new Control("flight_gear", "flight", "none")
		};

		// LARP's CLASSIC_PRESET.
		private static readonly string[][] Classic = new string[][]
		{
			new string[] { "move_up", "W" }, new string[] { "move_down", "S" }, new string[] { "move_left", "A" }, new string[] { "move_right", "D" },
			new string[] { "walk", "G" }, new string[] { "sprint", "SPACE" }, new string[] { "jump", "MOUSE3, B" }, new string[] { "crouch", "SHIFT" },
			new string[] { "reload", "CTRL" }, new string[] { "enter_vehicle", "F, E" }, new string[] { "interact", "none" },
			new string[] { "weapon_wheel", "TAB" }, new string[] { "cover", "Q" }, new string[] { "look_behind", "C" },
			new string[] { "focus", "CAPSLOCK" }, new string[] { "confirm", "ENTER" }, new string[] { "cancel", "BACKSPACE" },
			new string[] { "view", "V, M" }, new string[] { "menu", "ESC" }, new string[] { "pause", "P" }, new string[] { "map", "none" },
			new string[] { "dpad_up", "UP, T" }, new string[] { "dpad_down", "DOWN" }, new string[] { "dpad_left", "LEFT" },
			new string[] { "dpad_right", "RIGHT" }, new string[] { "aim_key", "Z" }, new string[] { "shoot_key", "X" },
			new string[] { "handbrake", "SPACE" }, new string[] { "right_stick_mouse", "ALT" }, new string[] { "horn", "G" },
			new string[] { "radio_wheel", "Q" }, new string[] { "headlights", "H" }, new string[] { "left_stick_drag", "MOUSE4" },
			new string[] { "right_stick_drag", "MOUSE5" }, new string[] { "flight_throttle_up", "NUMADD" },
			new string[] { "flight_throttle_down", "NUMSUBTRACT" }, new string[] { "flight_yaw_left", "Q, NUM7" },
			new string[] { "flight_yaw_right", "E, NUM9" }, new string[] { "flight_pitch_down", "W, NUM8" },
			new string[] { "flight_pitch_up", "S, NUM5" }, new string[] { "flight_roll_left", "A, NUM4" },
			new string[] { "flight_roll_right", "D, NUM6" }, new string[] { "flight_fire", "SPACE, NUM0" }, new string[] { "flight_gear", "G" }
		};

		// Keys a Classic file written before these were added still lacks (LARP's PRESET_ADDITIONS).
		private static readonly string[] ClassicAdditions = new string[]
		{
			"left_stick_drag", "right_stick_drag", "flight_throttle_up", "flight_throttle_down", "flight_yaw_left", "flight_yaw_right",
			"flight_pitch_down", "flight_pitch_up", "flight_roll_left", "flight_roll_right", "flight_fire", "flight_gear"
		};

		// The options of the file (not bindings), as the page shows them, with their defaults.
		private static readonly string[][] Options = new string[][]
		{
			new string[] { "enabled", "1" }, new string[] { "sensitivity", "1" }, new string[] { "ads_sensitivity", "1" },
			new string[] { "invert_y", "0" }, new string[] { "wheel_invert", "0" }, new string[] { "lmb_melee", "0" },
			new string[] { "keyboard_driving", "0" }, new string[] { "vehicle_auto_center", "1" }
		};

		// The menu's own file's input rows (menu_style.ini).
		private static readonly string[][] MenuRows = new string[][]
		{
			new string[] { "controls", "auto", "auto", "mnk", "pad" },
			new string[] { "prompts", "auto", "auto", "xbox", "playstation", "keys" },
			new string[] { "ds_triggers", "auto", "auto", "1", "0" }
		};

		private static string PresetValue(string key)
		{
			foreach (string[] p in Classic)
			{
				if (p[0] == key) return p[1];
			}
			return null;
		}

		private static List<string> BindingKeys()
		{
			List<string> names = new List<string>();
			foreach (Control c in Controls)
			{
				names.Add(c.Key);
				names.AddRange(c.Aliases);
			}
			names.AddRange(new string[] { "melee", "confirm", "cancel", "pause", "map" });
			return names;
		}

		private static string Profile(Dictionary<string, string> e)
		{
			string p;
			if (e.TryGetValue("profile", out p))
			{
				p = p.Trim().ToLowerInvariant();
				if (p == "modern" || p == "classic" || p == "custom") return p;
			}
			// No profile line: Modern while no binding is in the file, else Custom (LARP compares the bindings).
			foreach (string k in BindingKeys())
			{
				if (e.ContainsKey(k)) return "custom";
			}
			return "modern";
		}

		// A binding as LARP reads it: its key names joined by ", ", "" unbound.
		private static string Binding(Dictionary<string, string> e, string profile, Control c)
		{
			string raw = null;
			if (!e.TryGetValue(c.Key, out raw))
			{
				foreach (string a in c.Aliases)
				{
					if (e.TryGetValue(a, out raw)) break;
				}
			}
			if (raw == null && profile == "classic" && Array.IndexOf(ClassicAdditions, c.Key) >= 0) raw = PresetValue(c.Key);
			if (raw == null) raw = c.Default;
			string t = raw.Trim();
			if (t.Length == 0 || t.Equals("none", StringComparison.OrdinalIgnoreCase) || t.Equals("unbound", StringComparison.OrdinalIgnoreCase)) return "";
			List<string> names = new List<string>();
			foreach (string part in t.Split(','))
			{
				int vk = ParseVk(part.Trim());
				if (vk >= 0) names.Add(VkName(vk));
			}
			if (names.Count == 0) return c.Default == "none" ? "" : c.Default;
			return string.Join(", ", names.ToArray());
		}

		public static object State(string here)
		{
			Dictionary<string, string> e = Larp.Entries(Larp.Read(Larp.ControlsFile(here)));
			string profile = Profile(e);
			Dictionary<string, string> options = new Dictionary<string, string>();
			foreach (string[] o in Options)
			{
				string v;
				if (!e.TryGetValue(o[0], out v) && o[0] == "sensitivity") e.TryGetValue("mouse_sensitivity", out v);
				options[o[0]] = Normal(o[0], v ?? o[1], o[1]);
			}
			SortedDictionary<string, string> menuFile = Larp.MenuValues(Larp.MenuFile(here));
			Dictionary<string, object> menu = new Dictionary<string, object>();
			foreach (string[] m in MenuRows)
			{
				string v;
				if (!menuFile.TryGetValue(m[0], out v) || Array.IndexOf(m, v, 2) < 0) v = m[1];
				string[] values = new string[m.Length - 2];
				Array.Copy(m, 2, values, 0, values.Length);
				menu[m[0]] = new { current = v, values = values };
			}
			List<object> binds = new List<object>();
			foreach (Control c in Controls)
			{
				binds.Add(new { key = c.Key, group = c.Group, keys = Binding(e, profile, c), standard = Binding(new Dictionary<string, string>(), "modern", c) });
			}
			return new { profile = profile, options = options, menu = menu, binds = binds, file = Larp.ControlsFile(here) };
		}

		private static bool On(string v)
		{
			v = v.Trim().ToLowerInvariant();
			return v == "1" || v == "true" || v == "on";
		}

		private static string Normal(string key, string v, string otherwise)
		{
			double d;
			switch (key)
			{
			case "sensitivity":
				return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && d >= 0.01 ? Num(Math.Min(10.0, d)) : otherwise;
			case "ads_sensitivity":
				return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? Num(Math.Max(0.1, Math.Min(2.0, d))) : otherwise;
			case "vehicle_auto_center":
				v = v.Trim().ToLowerInvariant();
				if (v == "auto") return "auto";
				if (v == "0" || v == "off" || v == "false") return "0";
				return "1";
			case "enabled":
				return (v.Trim() == "0" || v.Trim().ToLowerInvariant() == "false" || v.Trim().ToLowerInvariant() == "off") ? "0" : "1";
			default:
				return On(v) ? "1" : "0";
			}
		}

		private static string Num(double d)
		{
			return d.ToString("0.00", CultureInfo.InvariantCulture);
		}

		private static Control Find(string key)
		{
			foreach (Control c in Controls)
			{
				if (c.Key == key) return c;
			}
			return null;
		}

		// "ctl:larp:<verb>:<argument>:<value>" from the page.
		public static void Handle(string here, string[] parts)
		{
			if (parts.Length < 3) return;
			string path = Larp.ControlsFile(here);
			string text = Larp.Read(path);
			if (text.Trim().Length == 0) text = "# Mouse & Keyboard controls for larp (editable live via F10 -> Controls)\r\n";
			string verb = parts[2];
			string arg = parts.Length > 3 ? parts[3] : "";
			string value = parts.Length > 4 ? parts[4] : "";
			if (verb == "bind")
			{
				Control c = Find(arg);
				int vk;
				if (c == null || !int.TryParse(value, out vk) || vk <= 0 || vk > 0xFE) return;
				text = Larp.Upsert(text, null, c.Key, c.Aliases, VkName(Normalize(vk)));
				text = Larp.Upsert(text, null, "profile", null, "custom");
			}
			else if (verb == "clear")
			{
				Control c = Find(arg);
				if (c == null) return;
				text = Larp.Upsert(text, null, c.Key, c.Aliases, "none");
				text = Larp.Upsert(text, null, "profile", null, "custom");
			}
			else if (verb == "standard")
			{
				// One binding back to its default: its line taken out (Modern), or the preset's (Classic, Custom).
				Control c = Find(arg);
				if (c == null) return;
				text = Larp.Upsert(text, null, c.Key, c.Aliases, null);
				text = Larp.Upsert(text, null, "profile", null, "custom");
			}
			else if (verb == "profile")
			{
				if (arg != "modern" && arg != "classic" && arg != "custom") return;
				if (arg != "custom")
				{
					foreach (string k in BindingKeys()) text = Larp.Upsert(text, null, k, null, null);
					if (arg == "classic")
					{
						foreach (string[] p in Classic) text = Larp.Upsert(text, null, p[0], null, p[1]);
					}
				}
				text = Larp.Upsert(text, null, "profile", null, arg);
			}
			else if (verb == "set")
			{
				string otherwise = null;
				foreach (string[] o in Options)
				{
					if (o[0] == arg) otherwise = o[1];
				}
				if (otherwise == null) return;
				string[] aliases = arg == "sensitivity" ? new string[] { "mouse_sensitivity" } : null;
				text = Larp.Upsert(text, null, arg, aliases, Normal(arg, value, otherwise));
			}
			else if (verb == "menu")
			{
				foreach (string[] m in MenuRows)
				{
					if (m[0] == arg && Array.IndexOf(m, value, 2) >= 0)
					{
						Larp.SetMenu(Larp.MenuFile(here), arg, value);
					}
				}
				return;
			}
			else if (verb == "reset")
			{
				foreach (string k in BindingKeys()) text = Larp.Upsert(text, null, k, null, null);
				foreach (string[] o in Options) text = Larp.Upsert(text, null, o[0], o[0] == "sensitivity" ? new string[] { "mouse_sensitivity" } : null, null);
				text = Larp.Upsert(text, null, "profile", null, "modern");
				foreach (string[] m in MenuRows) Larp.SetMenu(Larp.MenuFile(here), m[0], null);
			}
			else
			{
				return;
			}
			Larp.Write(path, text);
		}

		// LShift / RShift as Shift and so on, as F10 binds them.
		private static int Normalize(int vk)
		{
			switch (vk)
			{
			case 0xA0: case 0xA1: return 0x10;
			case 0xA2: case 0xA3: return 0x11;
			case 0xA4: case 0xA5: return 0x12;
			default: return vk;
			}
		}

		// LARP's parse_vk: a key name (any case) as its virtual key, -1 unknown.
		public static int ParseVk(string name)
		{
			string s = name.Trim().ToUpperInvariant();
			if (s.Length == 0) return -1;
			if (s.Length == 1 && ((s[0] >= 'A' && s[0] <= 'Z') || (s[0] >= '0' && s[0] <= '9'))) return s[0];
			if (s.StartsWith("0X"))
			{
				int hex;
				if (int.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out hex) && hex >= 0 && hex <= 0xFF) return hex;
			}
			if (s.Length >= 2 && s[0] == 'F')
			{
				int f;
				if (int.TryParse(s.Substring(1), out f) && f >= 1 && f <= 12) return 0x6F + f;
			}
			if (s.StartsWith("NUMPAD") || s.StartsWith("NUM"))
			{
				string rest = s.StartsWith("NUMPAD") ? s.Substring(6) : s.Substring(3);
				if (rest.Length == 1 && rest[0] >= '0' && rest[0] <= '9') return 0x60 + (rest[0] - '0');
			}
			switch (s)
			{
			case "MOUSE1": case "LMB": case "LEFTMOUSE": return 0x01;
			case "MOUSE2": case "RMB": case "RIGHTMOUSE": return 0x02;
			case "MOUSE3": case "MMB": return 0x04;
			case "MOUSE4": case "XBUTTON1": return 0x05;
			case "MOUSE5": case "XBUTTON2": return 0x06;
			case "SPACE": case "SPACEBAR": return 0x20;
			case "SHIFT": return 0x10;
			case "LSHIFT": case "LEFT_SHIFT": case "LEFTSHIFT": return 0xA0;
			case "RSHIFT": case "RIGHT_SHIFT": case "RIGHTSHIFT": return 0xA1;
			case "CTRL": case "CONTROL": return 0x11;
			case "LCTRL": case "LCONTROL": case "LEFT_CTRL": case "LEFTCTRL": return 0xA2;
			case "RCTRL": case "RCONTROL": case "RIGHT_CTRL": case "RIGHTCTRL": return 0xA3;
			case "ALT": case "MENU": return 0x12;
			case "LALT": case "LMENU": case "LEFT_ALT": case "LEFTALT": return 0xA4;
			case "RALT": case "RMENU": case "RIGHT_ALT": case "RIGHTALT": return 0xA5;
			case "TAB": return 0x09;
			case "ENTER": case "RETURN": return 0x0D;
			case "ESC": case "ESCAPE": return 0x1B;
			case "BACKSPACE": case "BACK": return 0x08;
			case "UP": case "ARROW_UP": return 0x26;
			case "DOWN": case "ARROW_DOWN": return 0x28;
			case "LEFT": case "ARROW_LEFT": return 0x25;
			case "RIGHT": case "ARROW_RIGHT": return 0x27;
			case "CAPSLOCK": case "CAPS": return 0x14;
			case "INSERT": case "INS": return 0x2D;
			case "DELETE": case "DEL": return 0x2E;
			case "HOME": return 0x24;
			case "END": return 0x23;
			case "PAGEUP": case "PGUP": return 0x21;
			case "PAGEDOWN": case "PGDN": return 0x22;
			case "NUMMULTIPLY": case "NUMPADMULTIPLY": case "NUM*": return 0x6A;
			case "NUMADD": case "NUMPADADD": case "NUMPLUS": case "NUM+": return 0x6B;
			case "NUMSUBTRACT": case "NUMPADSUBTRACT": case "NUMMINUS": case "NUM-": return 0x6D;
			case "NUMDECIMAL": case "NUMPADDECIMAL": case "NUM.": return 0x6E;
			case "NUMDIVIDE": case "NUMPADDIVIDE": case "NUM/": return 0x6F;
			case "MINUS": case "-": return 0xBD;
			case "EQUALS": case "PLUS": case "=": return 0xBB;
			case "COMMA": case ",": return 0xBC;
			case "PERIOD": case "DOT": case ".": return 0xBE;
			case "SLASH": case "/": return 0xBF;
			case "SEMICOLON": case ";": return 0xBA;
			case "LBRACKET": case "[": return 0xDB;
			case "RBRACKET": case "]": return 0xDD;
			case "BACKSLASH": case "\\": return 0xDC;
			case "GRAVE": case "TILDE": case "`": return 0xC0;
			case "QUOTE": case "'": return 0xDE;
			}
			return -1;
		}

		// LARP's vk_name.
		public static string VkName(int vk)
		{
			if ((vk >= 'A' && vk <= 'Z') || (vk >= '0' && vk <= '9')) return ((char)vk).ToString();
			if (vk >= 0x70 && vk <= 0x7B) return "F" + (vk - 0x6F);
			if (vk >= 0x60 && vk <= 0x69) return "Num" + (vk - 0x60);
			switch (vk)
			{
			case 0x01: return "Mouse1";
			case 0x02: return "Mouse2";
			case 0x04: return "Mouse3";
			case 0x05: return "Mouse4";
			case 0x06: return "Mouse5";
			case 0x20: return "Space";
			case 0x10: return "Shift";
			case 0xA0: return "LShift";
			case 0xA1: return "RShift";
			case 0x11: return "Ctrl";
			case 0xA2: return "LCtrl";
			case 0xA3: return "RCtrl";
			case 0x12: return "Alt";
			case 0xA4: return "LAlt";
			case 0xA5: return "RAlt";
			case 0x09: return "Tab";
			case 0x0D: return "Enter";
			case 0x1B: return "Esc";
			case 0x08: return "Backspace";
			case 0x26: return "Up";
			case 0x28: return "Down";
			case 0x25: return "Left";
			case 0x27: return "Right";
			case 0x14: return "CapsLock";
			case 0x2D: return "Insert";
			case 0x2E: return "Delete";
			case 0x24: return "Home";
			case 0x23: return "End";
			case 0x21: return "PageUp";
			case 0x22: return "PageDown";
			case 0x6A: return "NumMultiply";
			case 0x6B: return "NumAdd";
			case 0x6D: return "NumSubtract";
			case 0x6E: return "NumDecimal";
			case 0x6F: return "NumDivide";
			case 0xBD: return "Minus";
			case 0xBB: return "Equals";
			case 0xBC: return "Comma";
			case 0xBE: return "Period";
			case 0xBF: return "Slash";
			case 0xBA: return "Semicolon";
			case 0xDB: return "LBracket";
			case 0xDD: return "RBracket";
			case 0xDC: return "Backslash";
			case 0xC0: return "Grave";
			case 0xDE: return "Quote";
			}
			return "0x" + vk.ToString("X2", CultureInfo.InvariantCulture);
		}
	}
}
