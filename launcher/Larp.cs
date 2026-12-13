using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Foxhound
{
	// VODKA 0.7 keeps LARP_* as its public CLI contract. Keep Brokestar's
	// existing data/cache locations and store keys through launcher updates.
	// settings.ini and bindings.ini are shared with F10. menu_style.ini
	// supplies startup options translated to VODKA arguments and variables.
	internal static class Larp
	{
		public const string Title = "7952987A";

		public enum Where { Picture, Menu, Launcher }

		public sealed class Def
		{
			public string Key;
			public Where Where;
			public string Group;
			public string Control;
			public string Default;
			public string On;
			public string[] Values;
		}

		private static Def D(string key, Where where, string group, string control, string otherwise, params string[] values)
		{
			Def d = new Def();
			d.Key = key;
			d.Where = where;
			d.Group = group;
			d.Control = control;
			d.Default = otherwise;
			d.Values = values;
			if (control == "toggle")
			{
				d.On = values[values.Length - 1];
			}
			return d;
		}

		private static string[] Picture(params string[] values)
		{
			string[] all = new string[values.Length + 1];
			all[0] = "default";
			Array.Copy(values, 0, all, 1, values.Length);
			return all;
		}

		private static string[] Range(int from, int to)
		{
			List<string> l = new List<string>();
			for (int i = from; i <= to; i++) l.Add(i.ToString(CultureInfo.InvariantCulture));
			return l.ToArray();
		}

		// In the page's order. Values as VODKA keeps them; "default" leaves the title's own (picture options).
		public static readonly Def[] Defs = new Def[]
		{
			D("console", Where.Menu, "console", "cards", "series-x", "series-s", "series-x"),

			D("resolution", Where.Menu, "display", "list", "default", Picture("3840x2400", "3840x2160", "3440x1440", "2560x1600", "2560x1440", "1920x1200", "1920x1080", "1680x1050", "1664x936", "1280x800", "1280x720")),
			D("display_mode", Where.Picture, "display", "list", "borderless", "windowed", "borderless"),
			D("frame_rate", Where.Picture, "display", "list", "default", Picture("20", "30", "40", "60")),
			D("sync_interval", Where.Picture, "display", "list", "default", Picture("1", "2", "3", "4")),
			D("no_tearing", Where.Launcher, "display", "toggle", "off", "off", "on"),
			D("hdr", Where.Picture, "display", "toggle", "off", "off", "on"),
			D("hdr_paper_white", Where.Launcher, "display", "list", "150", "80", "100", "150", "200", "250", "300", "400", "500"),

			D("upscaler", Where.Picture, "upscaling", "list", "default", Picture("off", "dlss", "fsr", "xess")),
			D("upscaler_mode", Where.Picture, "upscaling", "list", "default", Picture("native", "ultra quality", "quality", "balanced", "performance", "ultra performance")),
			D("upscaler_sharpening", Where.Picture, "upscaling", "slider", "default", Picture("off", "0.1", "0.2", "0.3", "0.4", "0.5", "0.6", "0.7", "0.8", "0.9", "1")),
			D("scaling_mode", Where.Picture, "upscaling", "list", "default", Picture("1/1", "1/2", "2/3", "3/4", "4/5", "5/6", "7/8", "9/10", "11/12", "14/15", "29/30")),
			D("taa", Where.Picture, "upscaling", "list", "default", Picture("0", "1", "2")),

			D("frame_generation", Where.Picture, "framegen", "list", "default", Picture("off", "2x", "3x", "4x")),
			D("frame_generator", Where.Picture, "framegen", "list", "default", Picture("dlss", "fsr", "xess")),
			D("mfg_unlocker", Where.Menu, "framegen", "toggle", "0", "0", "1"),
			D("reflex", Where.Picture, "framegen", "list", "default", Picture("off", "on", "boost")),

			D("ray_reconstruction", Where.Picture, "image", "list", "default", Picture("off", "on")),
			D("reflection_quality", Where.Picture, "image", "list", "default", Picture("low", "medium", "high", "ultra")),
			D("texture_detail", Where.Picture, "image", "list", "default", Picture("full", "1 level down", "2 levels down")),
			D("gamma", Where.Picture, "image", "slider", "default", Picture(Range(0, 30))),
			D("motion_blur", Where.Picture, "image", "list", "default", Picture("off", "on")),
			D("motion_blur_limit", Where.Picture, "image", "list", "default", Picture("4", "8", "12", "16", "24", "32")),
			D("motion_blur_scale", Where.Picture, "image", "list", "default", Picture("0.25", "0.5", "0.75", "1", "1.5", "2")),

			D("first_person", Where.Picture, "game", "list", "default", Picture("off", "on")),
			D("first_person_fov", Where.Picture, "game", "slider", "default", Picture(Range(70, 120))),
			D("panel_scale", Where.Picture, "game", "list", "default", Picture("75%", "100%", "125%", "150%", "200%")),
			D("perf_overlay", Where.Menu, "game", "list", "0", "0", "mini", "1"),
			D("skip_intro", Where.Launcher, "game", "toggle", "on", "off", "on"),

			D("stream_budget", Where.Menu, "memory", "list", "auto", "auto", "2000", "3000", "4000", "5000", "6000"),
			D("card_budget", Where.Menu, "memory", "list", "auto", "auto", "4096", "6144", "8192", "10240", "12288"),
			D("preload_threads", Where.Launcher, "memory", "list", "auto", "auto", "low", "medium", "high", "max"),
			D("keep_pipelines", Where.Launcher, "memory", "toggle", "off", "off", "on")
		};

		public static Def Find(string key)
		{
			foreach (Def d in Defs)
			{
				if (d.Key == key) return d;
			}
			return null;
		}

		public static string Runtime(string here) { return Path.Combine(here, "vodka", "vodka.exe"); }
		public static string DataDir(string here) { return Path.Combine(here, "larp-data"); }
		public static string SettingsFile(string here) { return Path.Combine(DataDir(here), Title, "settings.ini"); }
		public static string MenuFile(string here) { return Path.Combine(DataDir(here), Title, "menu_style.ini"); }
		public static string ControlsFile(string here) { return Path.Combine(DataDir(here), "bindings.ini"); }

		// ---- files -------------------------------------------------------------------------------------------------

		public static string Read(string path)
		{
			try
			{
				if (!File.Exists(path)) return "";
				byte[] b = File.ReadAllBytes(path);
				if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE) return Encoding.Unicode.GetString(b, 2, b.Length - 2);
				if (b.Length >= 2 && b[0] == 0xFE && b[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(b, 2, b.Length - 2);
				string s = new UTF8Encoding(false).GetString(b);
				return s.TrimStart((char)0xFEFF);
			}
			catch (IOException) { return ""; }
			catch (UnauthorizedAccessException) { return ""; }
		}

		// Through a temporary file, so the game (or F10) never reads half of it.
		public static void Write(string path, string text)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			string tmp = path + ".new";
			File.WriteAllText(tmp, text, new UTF8Encoding(false));
			if (File.Exists(path)) File.Replace(tmp, path, null);
			else File.Move(tmp, path);
		}

		private static string Code(string line)
		{
			int cut = line.IndexOfAny(new char[] { ';', '#' });
			return (cut >= 0 ? line.Substring(0, cut) : line).Trim();
		}

		// key = value lines (the last of a key counts), comments and sections left out; keys in lower case.
		public static Dictionary<string, string> Entries(string text)
		{
			Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (string raw in text.Replace("\r", "").Split('\n'))
			{
				string t = Code(raw);
				if (t.Length == 0 || t.StartsWith("[")) continue;
				int eq = t.IndexOf('=');
				if (eq <= 0) continue;
				string k = t.Substring(0, eq).Trim().ToLowerInvariant();
				string v = t.Substring(eq + 1).Trim();
				if (k.Length > 0 && v.Length > 0) d[k] = v;
			}
			return d;
		}

		private static bool IsKeyLine(string raw, string key, string[] aliases)
		{
			string t = Code(raw);
			if (t.Length == 0 || t.StartsWith("[")) return false;
			int eq = t.IndexOf('=');
			if (eq <= 0) return false;
			string k = t.Substring(0, eq).Trim();
			if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase)) return true;
			if (aliases != null)
			{
				foreach (string a in aliases)
				{
					if (string.Equals(k, a, StringComparison.OrdinalIgnoreCase)) return true;
				}
			}
			return false;
		}

		// `key = value` in place of the key's first line (its other lines and its aliases' taken out), comments kept;
		// a key not there goes at the end of `section` (made when missing), or at the end of the text with no section.
		// A null value takes the key out.
		public static string Upsert(string text, string section, string key, string[] aliases, string value)
		{
			string eol = text.Contains("\r\n") ? "\r\n" : "\n";
			List<string> lines = new List<string>(text.Replace("\r", "").Split('\n'));
			if (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
			bool done = false;
			for (int i = 0; i < lines.Count; i++)
			{
				if (!IsKeyLine(lines[i], key, aliases)) continue;
				if (!done && value != null)
				{
					lines[i] = key + " = " + value;
					done = true;
				}
				else
				{
					lines.RemoveAt(i);
					i--;
				}
			}
			if (!done && value != null)
			{
				string line = key + " = " + value;
				if (section == null)
				{
					lines.Add(line);
				}
				else
				{
					int head = lines.FindIndex(l => l.Trim().Equals("[" + section + "]", StringComparison.OrdinalIgnoreCase));
					if (head < 0)
					{
						if (lines.Count > 0 && lines[lines.Count - 1].Trim().Length > 0) lines.Add("");
						lines.Add("[" + section + "]");
						lines.Add(line);
					}
					else
					{
						int end = lines.FindIndex(head + 1, l => l.Trim().StartsWith("["));
						if (end < 0) end = lines.Count;
						int at = end;
						while (at > head + 1 && lines[at - 1].Trim().Length == 0) at--;
						lines.Insert(at, line);
					}
				}
			}
			return string.Join(eol, lines.ToArray()) + eol;
		}

		// The menu's own file as LARP keeps it: `key = value` lines, sorted (a BTreeMap there).
		public static SortedDictionary<string, string> MenuValues(string path)
		{
			SortedDictionary<string, string> d = new SortedDictionary<string, string>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, string> kv in Entries(Read(path))) d[kv.Key] = kv.Value;
			return d;
		}

		public static void SetMenu(string path, string key, string value)
		{
			SortedDictionary<string, string> d = MenuValues(path);
			if (value == null || value.Length == 0) d.Remove(key); else d[key] = value;
			StringBuilder sb = new StringBuilder();
			foreach (KeyValuePair<string, string> kv in d) sb.Append(kv.Key).Append(" = ").Append(kv.Value).Append('\n');
			Write(path, sb.ToString());
		}

		// ---- options -----------------------------------------------------------------------------------------------

		// The files read once for a publish of the page.
		public sealed class Snapshot
		{
			public Dictionary<string, string> Picture;
			public SortedDictionary<string, string> Menu;
		}

		public static Snapshot Open(string here)
		{
			Snapshot s = new Snapshot();
			s.Picture = Entries(Read(SettingsFile(here)));
			s.Menu = MenuValues(MenuFile(here));
			return s;
		}

		public static string Current(Store store, Snapshot s, Def d)
		{
			string v = null;
			switch (d.Where)
			{
			case Where.Picture:
				s.Picture.TryGetValue(d.Key, out v);
				break;
			case Where.Menu:
				s.Menu.TryGetValue(d.Key, out v);
				break;
			default:
				v = store.Get("larp." + d.Key, d.Default);
				break;
			}
			if (v == null) return d.Default;
			foreach (string x in d.Values)
			{
				if (string.Equals(x, v, StringComparison.OrdinalIgnoreCase)) return x;
			}
			// Old spellings LARP still takes, else what the file has is not one LARP reads.
			if (d.Key == "mfg_unlocker") return (v == "on" || v == "true") ? "1" : d.Default;
			return d.Default;
		}

		// What cannot be picked on this PC, with why (as message keys the page words).
		public static Dictionary<string, string> Unavailable(string here, Card card, Snapshot s, Store store, Def d)
		{
			Dictionary<string, string> why = new Dictionary<string, string>();
			bool nvidia = card != null && card.Nvidia;
			string bin = Path.GetDirectoryName(Runtime(here));
			switch (d.Key)
			{
			case "upscaler":
			case "frame_generator":
				bool fg = d.Key == "frame_generator";
				if (card != null && !nvidia && card.Name.Length > 0) why["dlss"] = "w_nvidia";
				else if (!File.Exists(fg ? Path.Combine(bin, "streamline", "sl.dlss_g.dll") : Path.Combine(bin, "dlss", "nvngx_dlss.dll"))) why["dlss"] = "w_files";
				if (!File.Exists(Path.Combine(bin, "fsr", fg ? "amd_fidelityfx_framegeneration_dx12.dll" : "amd_fidelityfx_upscaler_dx12.dll"))) why["fsr"] = "w_files";
				if (!File.Exists(Path.Combine(bin, "xess", fg ? "libxess_fg.dll" : "libxess.dll"))) why["xess"] = "w_files";
				break;
			case "reflex":
				if (card != null && !nvidia && card.Name.Length > 0) { why["on"] = "w_nvidia"; why["boost"] = "w_nvidia"; }
				break;
			case "mfg_unlocker":
				if (card != null && !nvidia && card.Name.Length > 0) why["1"] = "w_nvidia";
				else if (!File.Exists(Path.Combine(bin, "mfg", "MFGUnlocker.dll"))) why["1"] = "w_files";
				break;
			case "ray_reconstruction":
				if (card != null && !nvidia && card.Name.Length > 0) why["on"] = "w_nvidia";
				else if (!File.Exists(Path.Combine(bin, "dlss", "nvngx_dlssd.dll"))) why["on"] = "w_files";
				break;
			case "keep_pipelines":
				if (MemoryCheck.RamGb() < 60) why["on"] = "w_ram64";
				break;
			case "hdr_paper_white":
				if (Current(store, s, Find("hdr")) != "on")
				{
					foreach (string v in d.Values) why[v] = "w_hdr";
				}
				break;
			}
			return why;
		}

		// A change from the page: into the file the game reads it from.
		public static void Set(Store store, string here, string key, string value)
		{
			Def d = Find(key);
			if (d == null || Array.IndexOf(d.Values, value) < 0) return;
			switch (d.Where)
			{
			case Where.Picture:
				{
					string path = SettingsFile(here);
					Write(path, Upsert(EnsureSettings(path), "picture", key, null, value));
					break;
				}
			case Where.Menu:
				SetMenu(MenuFile(here), key, (value == "auto" && (key == "stream_budget" || key == "card_budget")) ? null : value);
				break;
			default:
				store.Set("larp." + key, value);
				store.Save();
				break;
			}
		}

		private static string EnsureSettings(string path)
		{
			string text = Read(path);
			if (text.Trim().Length > 0) return text;
			return "; The compatibility layer's settings for this title (VODKA). The menu over the game (F10) and the Brokestar\r\n"
				+ "; launcher show the same options and write each change here.\r\n\r\n[picture]\r\n";
		}

		// Once: the console the launcher used to fix on the command line (Series S) kept as the menu's choice, and a
		// controls.ini of an older installation imported as bindings.ini.
		public static void Migrate(Store store, string here)
		{
			try
			{
				LarpControls.EnsureBindings(here);
				if (store.Get("larp.migrated", "") != "1")
				{
					string menu = MenuFile(here);
					if (!MenuValues(menu).ContainsKey("console")) SetMenu(menu, "console", "series-s");
					store.Set("larp.migrated", "1");
					store.Save();
				}
				string settings = SettingsFile(here);
				Dictionary<string, string> picture = Entries(Read(settings));
				// VODKA makes its output buffers before applying picture settings.
				// Keep resolution with this installation's other startup options.
				string legacy;
				if (picture.TryGetValue("resolution", out legacy))
				{
					string menu = MenuFile(here);
					string size = Array.Find(Find("resolution").Values,
						v => string.Equals(v, legacy, StringComparison.OrdinalIgnoreCase));
					if (size != null)
					{
						if (!MenuValues(menu).ContainsKey("resolution")) SetMenu(menu, "resolution", size);
						// Only retire the old entry after the launch option has been saved.
						Write(settings, Upsert(Read(settings), "picture", "resolution", null, null));
					}
				}
				string display;
				if (!picture.ContainsKey("display_mode") && MenuValues(MenuFile(here)).TryGetValue("display_mode", out display))
					Set(store, here, "display_mode", display);
				if (!picture.ContainsKey("hdr") && store.Get("larp.hdr", "") == "on") Set(store, here, "hdr", "on");
				if (store.Get("larp.migrated2", "") != "1")
				{
					// Values an older LARP (1.1.x) wrote that 1.2.3 no longer reads and leaves at the title's own: DLSS ray
					// reconstruction's "dlss-rr" (1.2.3 ignored it: no DLSS, so no frame generation either), and MFG
					// Unlocker kept in settings.ini (now the menu's own file).
					string path = SettingsFile(here);
					string text = Read(path);
					Dictionary<string, string> e = Entries(text);
					string v;
					if (e.TryGetValue("upscaler", out v) && v.StartsWith("dlss", StringComparison.OrdinalIgnoreCase) && v != "dlss")
					{
						Write(path, Upsert(text, "picture", "upscaler", null, "dlss"));
					}
					if (e.TryGetValue("mfg_unlocker", out v) && (v == "on" || v == "1") && !MenuValues(MenuFile(here)).ContainsKey("mfg_unlocker"))
					{
						SetMenu(MenuFile(here), "mfg_unlocker", "1");
					}
					store.Set("larp.migrated2", "1");
					store.Save();
				}
			}
			catch (IOException) { }
			catch (UnauthorizedAccessException) { }
		}

		// ---- the start ---------------------------------------------------------------------------------------------

		// The game's own languages (GetUserDefaultLocaleName's answers it has text for; library/builds/leonida.json).
		private static readonly string[] GameLocales = { "en-US", "en-GB", "fr-FR", "fr-CA", "de-DE", "it-IT", "ko-KR", "pl-PL", "pt-PT", "pt-BR", "ru-RU", "es-ES", "es-MX", "zh-TW", "zh-HK", "zh-SG" };

		// The launcher's language as the game's locale: its own when the game has it (zh-CN as zh-SG, the game's
		// simplified Chinese), else English (2026-12-10, the user).
		public static string GameLocale(string launcher)
		{
			if (string.Equals(launcher, "zh-CN", StringComparison.OrdinalIgnoreCase)) return "zh-SG";
			foreach (string l in GameLocales)
			{
				if (string.Equals(l, launcher, StringComparison.OrdinalIgnoreCase)) return l;
			}
			return "en-US";
		}

		// Store paths and cache are deliberately not under vodka/: a runtime
		// update replaces binaries, never the player's files.
		public static Dictionary<string, string> EnvironmentFor(Store store, string here, string exe, string cache)
		{
			string bin = Path.GetDirectoryName(Runtime(here));
			string shaders = Path.Combine(bin, "shader-replace");
			if (!Directory.Exists(shaders) || Directory.GetFiles(shaders, "*.dxil").Length == 0)
				throw new DirectoryNotFoundException("Missing VODKA shaders: " + shaders + ". Reinstall Brokestar Launcher.");
			Directory.CreateDirectory(DataDir(here));
			Directory.CreateDirectory(cache);
			LarpControls.EnsureBindings(here);
			var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
				{ "LARP_DATA_DIR", DataDir(here) }, { "LARP_CACHE_DIR", cache },
				{ "LARP_GAME_DIR", Path.GetDirectoryName(exe) }, { "LARP_SHADER_REPLACE", shaders },
				{ "LARP_DLSS_PATH", Path.Combine(bin, "dlss") }, { "LARP_FSR_PATH", Path.Combine(bin, "fsr") },
				{ "LARP_MNK_BINDINGS", ControlsFile(here) }, { "LARP_RT", "hardware" }, { "NO_COLOR", "1" }
			};
			Snapshot settings = Open(here);
			Func<string, string> current = k => Current(store, settings, Find(k));
			if (File.Exists(Path.Combine(bin, "streamline", "sl.interposer.dll")))
			{
				env["LARP_STREAMLINE_DIR"] = Path.Combine(bin, "streamline");
				string mfg = Path.Combine(bin, "mfg", "MFGUnlocker.dll");
				if (current("mfg_unlocker") == "1" && current("frame_generator") != "xess" && File.Exists(mfg))
					env["LARP_MFG_UNLOCKER"] = mfg;
			}
			if (Directory.Exists(Path.Combine(bin, "xess"))) env["LARP_XESS_PATH"] = Path.Combine(bin, "xess");
			string language = store.Get("launcher_language", "");
			if (language.Length > 0) env["LARP_GAME_LANGUAGE"] = GameLocale(language);
			string value;
			env["LARP_MNK"] = settings.Menu.TryGetValue("controls", out value) && value == "pad" ? "0" : "1";
			if (settings.Menu.TryGetValue("ds_triggers", out value) && (value == "0" || value == "1"))
				env["LARP_DS_TRIGGERS"] = value;
			env["LARP_PERF_OVERLAY"] = current("perf_overlay");
			if (current("hdr") == "on") env["LARP_HDR_PAPER_WHITE"] = current("hdr_paper_white");
			if (current("no_tearing") == "on") env["LARP_NO_TEARING"] = "1";
			if (current("preload_threads") != "auto") env["LARP_PRELOAD_THREADS"] = current("preload_threads");
			if (current("keep_pipelines") == "on" && MemoryCheck.RamGb() >= 60) env["LARP_KEEP_GRAPHICS_PIPELINES"] = "1";
			// The Extra box (Settings, Graphics): NAME=value lines, # comments, for anything VODKA reads that has no row.
			foreach (string raw in store.Get("extra", "").Replace("\r", "").Split('\n'))
			{
				string line = raw.Trim();
				int eq = line.IndexOf('=');
				if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";") || eq <= 0) continue;
				string name = line.Substring(0, eq).Trim();
				if (name.IndexOf(' ') >= 0) continue;
				env[name] = line.Substring(eq + 1).Trim();
			}
			// An explicit selection takes priority over stale Extra entries. On
			// "Game default" users can still supply their own launch override.
			string resolution = current("resolution");
			if (resolution != "default") env["LARP_RESOLUTION"] = resolution;
			return env;
		}

		public static string Arguments(Store store, string here, string exe)
		{
			// Unlike LarpCity, VODKA does not consume menu_style.ini.
			Snapshot settings = Open(here);
			string args = "run \"" + exe + "\" --execute --console " + Current(store, settings, Find("console"));
			foreach (string key in new string[] { "stream_budget", "card_budget" })
			{
				string value = Current(store, settings, Find(key));
				if (value != "auto") args += " --" + key.Replace('_', '-') + " " + value;
			}
			if (Current(store, settings, Find("skip_intro")) == "on") args += " -- -skipToIIS";
			return args;
		}

		// ---- recommended -------------------------------------------------------------------------------------------

		public static string Recommend(Store store, string here, Card card)
		{
			double gb = card != null ? card.Gb : 0;
			bool nvidia = card != null && card.Nvidia;
			bool amd = card != null && card.Amd;
			Set(store, here, "console", "series-s");
			Set(store, here, "resolution", ScreenResolution());
			Set(store, here, "display_mode", "borderless");
			Set(store, here, "frame_rate", "60");
			Set(store, here, "texture_detail", gb > 0 && gb <= 6 ? "2 levels down" : (gb > 0 && gb <= 8 ? "1 level down" : "full"));
			if (nvidia)
			{
				Set(store, here, "upscaler", "dlss");
				Set(store, here, "upscaler_mode", gb <= 8 ? "balanced" : "quality");
				Set(store, here, "upscaler_sharpening", "0.2");
				Set(store, here, "reflex", "on");
				if (card.FgNative && File.Exists(Path.Combine(here, "vodka", "streamline", "sl.dlss_g.dll")))
				{
					Set(store, here, "frame_generator", "dlss");
					Set(store, here, "frame_generation", card.Rtx50 ? "3x" : "2x");
				}
				else
				{
					Set(store, here, "frame_generator", "fsr");
					Set(store, here, "frame_generation", "2x");
				}
			}
			else if (amd)
			{
				Set(store, here, "upscaler", "fsr");
				Set(store, here, "upscaler_mode", gb <= 8 ? "balanced" : "quality");
				Set(store, here, "upscaler_sharpening", "0.3");
				Set(store, here, "frame_generator", "fsr");
				Set(store, here, "frame_generation", "off");
				Set(store, here, "reflex", "off");
				Set(store, here, "ray_reconstruction", "off");
				Set(store, here, "mfg_unlocker", "0");
			}
			else
			{
				Set(store, here, "upscaler", "fsr");
				Set(store, here, "upscaler_mode", "performance");
				Set(store, here, "frame_generation", "off");
			}
			Set(store, here, "taa", "default");
			Set(store, here, "scaling_mode", "default");
			return "@recommended";
		}

		private static string ScreenResolution()
		{
			try
			{
				System.Drawing.Rectangle b = Screen.PrimaryScreen.Bounds;
				string best = "1920x1080";
				long bestArea = 0;
				foreach (string v in Find("resolution").Values)
				{
					if (v == "default") continue;
					string[] p = v.Split('x');
					int w = int.Parse(p[0], CultureInfo.InvariantCulture), h = int.Parse(p[1], CultureInfo.InvariantCulture);
					if (w <= b.Width && h <= b.Height && (long)w * h > bestArea)
					{
						best = v;
						bestArea = (long)w * h;
					}
				}
				return best;
			}
			catch (Exception) { return "1920x1080"; }
		}
	}
}
