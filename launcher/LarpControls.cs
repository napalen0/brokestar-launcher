using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Foxhound
{
	// VODKA's bindings.ini is a full layout, not a series of overrides:
	// a single assignment can disable every unspecified pad button. Create
	// the complete file once, then edit it in place with F10.
	internal static class LarpControls
	{
		private sealed class Control
		{
			public readonly string Key, Group, Bind, Default, Classic;
			public readonly string[] Aliases;

			public Control(string key, string group, string bind, string standard, string classic, params string[] aliases)
			{
				Key = key;
				Group = group;
				Bind = bind;
				Default = standard;
				Classic = classic ?? standard;
				Aliases = aliases;
			}
		}

		// Page ID, group, VODKA key, Modern, Classic. Keep G free for the
		// online shop: N is the horn, Num2 is gear, M is handled by MP.
		private static readonly Control[] Controls = new Control[]
		{
			new Control("move_up", "foot", "MoveUp", "W", null),
			new Control("move_down", "foot", "MoveDown", "S", null),
			new Control("move_left", "foot", "MoveLeft", "A", null),
			new Control("move_right", "foot", "MoveRight", "D", null),
			new Control("sprint", "foot", "A", "Shift, Enter", "Space, Enter"),
			new Control("jump", "foot", "X", "Space, X", "Mouse3, B"),
			new Control("reload", "foot", "B", "R, Backspace", "Ctrl, Backspace"),
			new Control("enter_vehicle", "foot", "Y", "F", "F, E"),
			new Control("weapon_wheel", "foot", "LB", "Tab", null),
			new Control("cover", "foot", "RB", "Q, Mouse5", "Q"),
			new Control("crouch", "foot", "LS", "Ctrl", "Shift"),
			new Control("look_behind", "foot", "RS", "C, Mouse3", "C"),
			new Control("focus", "foot", "Focus", "CapsLock, Mouse4", "CapsLock"),
			new Control("shoot_key", "foot", "RT", "Mouse1", "Mouse1, X"),
			new Control("aim_key", "foot", "LT", "Mouse2", "Mouse2, Z"),
			new Control("handbrake", "vehicle", "Handbrake", "Space", null),
			new Control("horn", "vehicle", "Horn", "N", null),
			new Control("headlights", "vehicle", "Headlights", "H", null),
			new Control("menu", "menus", "Menu", "Esc", null),
			new Control("view", "menus", "View", "V", "V, M"),
			new Control("dpad_up", "menus", "DpadUp", "Up", "Up, T"),
			new Control("dpad_down", "menus", "DpadDown", "Down", null),
			new Control("dpad_left", "menus", "DpadLeft", "Left", null),
			new Control("dpad_right", "menus", "DpadRight", "E, Right", "Right"),
			new Control("right_stick_mouse", "menus", "RightStickMouse", "Alt", null, "right_stick_mouse"),
			new Control("flight_yaw_left", "flight", "AircraftYawLeft", "Q", null, "aircraft_yaw_left", "YawLeft"),
			new Control("flight_yaw_right", "flight", "AircraftYawRight", "E", null, "aircraft_yaw_right", "YawRight"),
			new Control("flight_pitch_down", "flight", "AircraftPitchForward", "Shift", "Num8"),
			new Control("flight_pitch_up", "flight", "AircraftPitchBack", "Ctrl", "Num5"),
			new Control("flight_gear", "flight", "AircraftGear", "Num2", null, "aircraft_gear", "LandingGear"),
			// Other VODKA defaults still belong to a complete preset.
			new Control(null, null, "Sprint", "none", null),
			new Control(null, null, "QuickThrow", "G", null, "quick_throw"),
			new Control(null, null, "SwitchShoulder", "X", null, "switch_shoulder"),
			new Control(null, null, "Dive", "Ctrl", null),
			new Control(null, null, "VehicleAim", "Mouse2", null, "vehicle_aim"),
			new Control(null, null, "LookUp", "I", null),
			new Control(null, null, "LookDown", "K", null),
			new Control(null, null, "LookLeft", "J", null),
			new Control(null, null, "LookRight", "L", null)
		};

		// The page's sensitivities are multipliers. VODKA uses distinct
		// absolute values for the virtual stick and native mouse look.
		private static readonly string[][] Options = new string[][]
		{
			new string[] { "enabled", "Enabled", "1" },
			new string[] { "sensitivity", "Sensitivity", "1", "0.135" },
			new string[] { "ads_sensitivity", "AimSensitivity", "1", "0.0015" },
			new string[] { "invert_y", "InvertY", "0" },
			new string[] { "keyboard_driving", "KeyboardDriving", "1" },
			new string[] { "vehicle_auto_center", "VehicleAutoCenter", "auto" }
		};
		private static readonly string[][] MenuRows = new string[][]
		{
			new string[] { "controls", "auto", "auto", "mnk", "pad" },
			new string[] { "prompts", "auto", "auto", "xbox", "playstation", "keys" },
			new string[] { "ds_triggers", "auto", "auto", "1", "0" }
		};

		private static string ReadOption(Dictionary<string, string> entries, string[] option, bool legacy)
		{
			string value;
			if (!entries.TryGetValue(legacy ? option[0] : option[1], out value)
				&& !entries.TryGetValue(option[0], out value)
				&& (option[0] != (legacy ? "sensitivity" : "ads_sensitivity")
					|| !entries.TryGetValue(legacy ? "mouse_sensitivity" : "MouseSensitivity", out value))) return option[2];
			return OptionValue(option, value, !legacy, false);
		}

		private static string OptionValue(string[] option, string value, bool fromFile, bool toFile)
		{
			if (option.Length == 4)
			{
				double n;
				double scale = double.Parse(option[3], CultureInfo.InvariantCulture);
				if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out n)
					|| double.IsNaN(n) || double.IsInfinity(n) || n <= 0) n = fromFile ? scale : 1;
				if (fromFile) n /= scale;
				n = Math.Max(0.1, Math.Min(option[0] == "sensitivity" ? 5 : 2, n));
				return (toFile ? n * scale : n).ToString("0.#######", CultureInfo.InvariantCulture);
			}
			value = value.ToLowerInvariant();
			if (option[0] == "vehicle_auto_center" && value == "auto") return value;
			return value == "1" || value == "on" || value == "true" || value == "yes" ? "1" : "0";
		}

		private static string KeyName(int vk)
		{
			// VODKA accepts virtual key codes, but not the old NumAdd etc.
			return vk >= 0x6A && vk <= 0x6F ? "0x" + vk.ToString("X2") : VkName(vk);
		}

		private static string Keys(string raw, string fallback)
		{
			if (string.IsNullOrEmpty(raw)) return fallback;
			raw = raw.Trim().ToLowerInvariant();
			if (raw == "none" || raw == "off" || raw == "unbound") return "none";
			var names = new List<string>();
			foreach (string part in raw.Split(','))
			{
				int vk = ParseVk(part.Trim());
				if (vk > 0 && vk < 255) names.Add(KeyName(vk));
			}
			return names.Count == 0 ? fallback : string.Join(", ", names.ToArray());
		}

		private static string LegacyKeys(Control c, Dictionary<string, string> old, bool classic)
		{
			string keys = classic ? c.Classic : c.Default;
			string raw;
			if (c.Key == null || !old.TryGetValue(c.Key, out raw)) return keys;
			string mapped = Keys(raw, keys);
			// The legacy triggers were extra keys, separate from mouse aim/fire.
			if (c.Bind == "RT" || c.Bind == "LT")
				return mapped == "none" || mapped == c.Default ? c.Default : c.Default + ", " + mapped;
			if (mapped == "none") return mapped;
			if (c.Bind == "A") return mapped + ", Enter";
			if (c.Bind == "B") return mapped + ", Backspace";
			return mapped;
		}

		private static string NewBindings(Dictionary<string, string> old, string prompts)
		{
			string profile;
			bool classic = old.TryGetValue("profile", out profile) && profile == "classic";
			string text = "# Brokestar / VODKA - F10 -> Controls\r\nNativeAim = 1\r\nMenuMouse = 1\r\n" +
				"NativeActions = 1\r\nWheelWeaponSwitch = 1\r\nSprintMode = tap\r\nPrompts = " + prompts + "\r\n";
			foreach (string[] option in Options)
				text += option[1] + " = " + OptionValue(option, ReadOption(old, option, true), false, true) + "\r\n";
			foreach (Control c in Controls) text += c.Bind + " = " + LegacyKeys(c, old, classic) + "\r\n";
			return text;
		}

		public static void EnsureBindings(string here)
		{
			string path = Larp.ControlsFile(here);
			if (File.Exists(path)) return;
			var old = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (string file in new string[] { Path.Combine(Larp.DataDir(here), "controls.ini"),
				Path.Combine(here, "larp", "controls.ini"), Path.Combine(here, "controls.ini") })
			{
				if (!File.Exists(file)) continue;
				old = Larp.Entries(Larp.Read(file));
				break;
			}
			string prompts;
			if (!Larp.MenuValues(Larp.MenuFile(here)).TryGetValue("prompts", out prompts)
				|| Array.IndexOf(MenuRows[1], prompts, 2) < 0) prompts = "auto";
			Larp.Write(path, NewBindings(old, prompts));
		}

		public static object State(string here)
		{
			Dictionary<string, string> e = Larp.Entries(Larp.Read(Larp.ControlsFile(here)));
			var options = new Dictionary<string, string>();
			foreach (string[] o in Options) options[o[0]] = ReadOption(e, o, false);
			SortedDictionary<string, string> menuFile = Larp.MenuValues(Larp.MenuFile(here));
			var menu = new Dictionary<string, object>();
			foreach (string[] m in MenuRows)
			{
				string v;
				if (!(m[0] == "prompts" ? e.TryGetValue("Prompts", out v) : menuFile.TryGetValue(m[0], out v))
					|| Array.IndexOf(m, v, 2) < 0) v = m[1];
				string[] values = new string[m.Length - 2];
				Array.Copy(m, 2, values, 0, values.Length);
				menu[m[0]] = new { current = v, values = values };
			}
			var binds = new List<object>();
			bool modern = true, classic = true;
			foreach (Control c in Controls)
			{
				if (c.Key == null) continue;
				string raw;
				if (!e.TryGetValue(c.Bind, out raw))
					foreach (string alias in c.Aliases) if (e.TryGetValue(alias, out raw)) break;
				string keys = Keys(raw, e.Count == 0 ? c.Default : "none");
				modern &= keys == c.Default;
				classic &= keys == c.Classic;
				binds.Add(new { key = c.Key, group = c.Group, keys = keys == "none" ? "" : keys, standard = c.Default });
			}
			return new { profile = modern ? "modern" : classic ? "classic" : "custom", options = options, menu = menu, binds = binds, file = Larp.ControlsFile(here) };
		}

		// "ctl:larp:<verb>:<argument>:<value>" is the existing WebView bridge.
		public static void Handle(string here, string[] parts)
		{
			if (parts.Length < 3) return;
			EnsureBindings(here);
			string path = Larp.ControlsFile(here);
			string text = Larp.Read(path);
			if (text.Trim().Length == 0) throw new IOException("Cannot read " + path);
			string verb = parts[2];
			string arg = parts.Length > 3 ? parts[3] : "";
			string value = parts.Length > 4 ? parts[4] : "";
			if (verb == "bind" || verb == "clear" || verb == "standard")
			{
				Control c = Array.Find(Controls, row => row.Key == arg);
				if (c == null) return;
				string binding = verb == "clear" ? "none" : c.Default;
				if (verb == "bind")
				{
					int vk;
					if (!int.TryParse(value, out vk) || vk <= 0 || vk > 0xFE) return;
					binding = KeyName(Normalize(vk));
				}
				text = Larp.Upsert(text, null, c.Bind, c.Aliases, binding);
			}
			else if (verb == "profile")
			{
				if (arg != "modern" && arg != "classic") return;
				foreach (Control c in Controls)
					text = Larp.Upsert(text, null, c.Bind, c.Aliases, arg == "modern" ? c.Default : c.Classic);
			}
			else if (verb == "set")
			{
				string[] option = Array.Find(Options, o => o[0] == arg);
				if (option == null) return;
				string[] aliases = new string[] { arg, arg == "ads_sensitivity" ? "MouseSensitivity" : arg };
				text = Larp.Upsert(text, null, option[1], aliases, OptionValue(option, value, false, true));
			}
			else if (verb == "menu")
			{
				string[] row = Array.Find(MenuRows, m => m[0] == arg);
				if (row == null || Array.IndexOf(row, value, 2) < 0) return;
				if (arg == "prompts") text = Larp.Upsert(text, null, "Prompts", null, value);
				else { Larp.SetMenu(Larp.MenuFile(here), arg, value); return; }
			}
			else if (verb == "reset")
			{
				text = NewBindings(new Dictionary<string, string>(), "auto");
				foreach (string[] m in MenuRows) Larp.SetMenu(Larp.MenuFile(here), m[0], null);
			}
			else return;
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
			case "WHEELUP": return 0x0E;
			case "WHEELDOWN": return 0x0F;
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
			case 0x0E: return "WheelUp";
			case 0x0F: return "WheelDown";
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
