using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Foxhound
{
	internal static class Darner
	{

		public static readonly string RelaunchScript = Path.Combine(Store.Dir, "darner-relaunch.ps1");

		// The file Darner's F1 menu writes when it restarts the game (DARNER_LAUNCHER_RESTART): "restart" and what
		// the next start does first (play, preload or clear). The launcher starts the game again when it is there.
		public static readonly string RestartFlag = Path.Combine(Store.Dir, "darner-relaunch.flag");

		// The next start clears the shaders made so far first (F1's clear, through the restart file).
		public static bool ClearNext;

		public static readonly string[] Hidden = new string[3] { "lx_vignette", "lx_blur", "lx_smooth" };

		private static readonly Dictionary<string, string> SHeight = new Dictionary<string, string>
		{
			{ "quality", "720" },
			{ "balanced", "626" },
			{ "performance", "540" },
			{ "ultra", "360" }
		};

		private static readonly Dictionary<string, string> DlssMode = new Dictionary<string, string>
		{
			{ "dlaa", "dlaa" },
			{ "quality", "quality" },
			{ "balanced", "balanced" },
			{ "performance", "performance" },
			{ "ultra", "ultraperformance" }
		};

		private static readonly string[] Governed = new string[16]
		{
			"DARNER_MENU_PRESET", "DARNER_MENU_CONSOLE", "DARNER_MENU_S_RES", "DARNER_MENU_RES", "DARNER_MENU_DLSS", "DARNER_MENU_FRAMEGEN", "DARNER_MENU_FG_TYPE", "DARNER_MFG_UNLOCKER", "DARNER_MENU_FPS", "DARNER_MENU_RT",
			"DARNER_DLSS_PRESET", "DARNER_FULLSCREEN", "DARNER_FPS_LINE", "DARNER_PANEL", "DARNER_PIPELINE_WAIT_MS", "DARNER_MENU_ULTRA"
		};

		public static string Exe(Store s)
		{
			string[] array = new string[2]
			{
				s.Get("darner_exe", ""),
				Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "darner", "darner.exe")
			};
			foreach (string text in array)
			{
				if (text.Length > 0 && File.Exists(text))
				{
					return text;
				}
			}
			return "";
		}

		public static bool Beside()
		{
			return File.Exists(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "darner", "darner.exe"));
		}

		public static bool There(Store s)
		{
			return Exe(s).Length > 0;
		}

		public static bool Chosen(Store s)
		{
			return Beside() || (There(s) && s.Get("engine", "leonida") == "darner");
		}

		// Its folders: the launcher's setting, else its own in Brokestar's tree (DataLayout.cs).
		private static string Folder(Store s, string key, string made)
		{
			string text = s.Get(key, "");
			if (text.Length == 0)
			{
				return made;
			}
			Directory.CreateDirectory(text);
			return text;
		}

		public static string Home(Store s)
		{
			return Folder(s, "darner_home", DataLayout.Home(s, "darner"));
		}

		public static string CacheDir(Store s)
		{
			return Folder(s, "darner_cache", DataLayout.Cache(s, "darner"));
		}

		public static string MenuFile(Store s)
		{
			return Path.Combine(Home(s), "darner-settings.txt");
		}

		public static string MfgDir(Store s)
		{
			return Path.Combine(Home(s), "mfg-unlocker");
		}

		public static bool MfgThere(Store s)
		{
			return File.Exists(Path.Combine(MfgDir(s), "MFGUnlocker.dll")) || Settings.MfgUnlockerThere();
		}

		private static Dictionary<string, string> Read(string path, List<string> others)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			if (!File.Exists(path))
			{
				return dictionary;
			}
			string[] array = File.ReadAllLines(path);
			foreach (string text in array)
			{
				int num = text.IndexOf('=');
				string text2 = ((num > 0) ? text.Substring(0, num).Trim() : "");
				if (text2.Length > 0 && Array.IndexOf(Governed, text2) >= 0)
				{
					dictionary[text2] = text.Substring(num + 1).Trim();
				}
				else if (others != null && text.Trim().Length > 0)
				{
					others.Add(text);
				}
			}
			return dictionary;
		}

		public static void Import(Store s)
		{
			string path = MenuFile(s);
			if (!File.Exists(path))
			{
				return;
			}
			long result;
			long.TryParse(s.Get("darner_written", "0"), out result);
			if (File.GetLastWriteTimeUtc(path).Ticks == result && s.Has("darner_menu_choices"))
			{
				return;
			}
			Dictionary<string, string> dictionary = Read(path, null);
			Action<string, string> action = (string key, string value2) =>
			{
				if (Array.IndexOf(Leonida.Values(key), value2) >= 0)
				{
					s.Set(key, value2);
				}
			};
			string value;
			if (dictionary.TryGetValue("DARNER_MENU_CONSOLE", out value))
			{
				action("lx_console", value);
			}
			if (dictionary.TryGetValue("DARNER_MENU_DLSS", out value))
			{
				if (value == "off")
				{
					action("lx_upscaler", (Leonida.Get(s, "lx_console") == "series-x") ? "native" : "fsr");
				}
				else
				{
					action("lx_upscaler", "dlss");
					foreach (KeyValuePair<string, string> item in DlssMode)
					{
						if (item.Value == value)
						{
							action("lx_quality", item.Key);
						}
					}
				}
			}
			if (Leonida.Get(s, "lx_console") == "series-s" && dictionary.TryGetValue("DARNER_MENU_S_RES", out value))
			{
				foreach (KeyValuePair<string, string> item2 in SHeight)
				{
					if (item2.Value == value)
					{
						action("lx_quality", item2.Key);
					}
				}
			}
			string text = (dictionary.TryGetValue("DARNER_MENU_FRAMEGEN", out value) ? value : "0");
			string text2 = (dictionary.TryGetValue("DARNER_MENU_FG_TYPE", out value) ? value : "auto");
			if (text == "0" || text.Length == 0)
			{
				action("lx_fg", "off");
			}
			else if (text2 == "fsr" || text2 == "fsr4")
			{
				action("lx_fg", "fsr2");
			}
			else
			{
				action("lx_fg", "dlss" + text);
			}
			if (dictionary.TryGetValue("DARNER_MENU_FPS", out value))
			{
				action("lx_fps", (value == "1000" || value == "120") ? "60" : value);
			}
			if (dictionary.TryGetValue("DARNER_MENU_RT", out value))
			{
				action("lx_rt", (value == "off" || value.Length == 0) ? "off" : "on");
			}
			if (dictionary.TryGetValue("DARNER_DLSS_PRESET", out value))
			{
				action("lx_model", (value.Length == 0 || value == "auto") ? "auto" : value.ToUpperInvariant());
			}
			if (dictionary.TryGetValue("DARNER_FULLSCREEN", out value))
			{
				action("lx_screen", (value == "1") ? "fullscreen" : "windowed");
			}
			if (dictionary.TryGetValue("DARNER_FPS_LINE", out value))
			{
				action("lx_fpsline", (value == "0") ? "off" : "on");
			}
			if (dictionary.TryGetValue("DARNER_PANEL", out value))
			{
				action("lx_stats", (value == "1") ? "on" : "off");
			}
			s.Set("darner_menu_choices", Choices(s));
			s.Set("darner_written", File.GetLastWriteTimeUtc(path).Ticks.ToString());
			s.Save();
		}

		private static string Choices(Store s)
		{
			return string.Join("|", Array.ConvertAll(Leonida.Keys, k => k.StartsWith("lx_") ? Leonida.Get(s, k) : ""));
		}

		public static void Write(Store s, Card card, string changed = null)
		{
			string path = MenuFile(s);
			if (changed == null && File.Exists(path) && s.Get("darner_menu_choices", "") == Choices(s)) return;
			List<string> list = new List<string>();
			Dictionary<string, string> saved = Read(path, list);
			if (list.Count == 0 || !list[0].StartsWith("#"))
			{
				list.Insert(0, "# Saved by the F1 menu; applied over the play settings at every start (an empty value: unset).");
			}
			string text = Leonida.Get(s, "lx_console");
			string text2 = Leonida.Effective(s, card, "lx_upscaler");
			string text3 = Leonida.Effective(s, card, "lx_quality");
			string text4 = Leonida.Effective(s, card, "lx_fg");
			string text5 = Leonida.Effective(s, card, "lx_model");
			List<KeyValuePair<string, string>> mine = new List<KeyValuePair<string, string>>();
			Action<string, string> action = (string k, string v) =>
			{
				mine.Add(new KeyValuePair<string, string>(k, v));
			};
			action("DARNER_MENU_PRESET", "custom");
			action("DARNER_MENU_CONSOLE", text);
			if (text == "series-s")
			{
				action("DARNER_MENU_S_RES", (text2 == "dlss") ? SHeight[(text3 == "dlaa") ? "quality" : text3] : "720");
			}
			else
			{
				action("DARNER_MENU_RES", "1440");
			}
			action("DARNER_MENU_DLSS", (text2 == "dlss") ? DlssMode[text3] : "off");
			if (text4 == "off")
			{
				action("DARNER_MENU_FRAMEGEN", "0");
				action("DARNER_MENU_FG_TYPE", "auto");
				action("DARNER_MFG_UNLOCKER", "");
			}
			else if (text4 == "fsr2")
			{
				action("DARNER_MENU_FRAMEGEN", "2");
				action("DARNER_MENU_FG_TYPE", "fsr");
				action("DARNER_MFG_UNLOCKER", "");
			}
			else
			{
				int num = text4[4] - 48;
				bool flag = card.FgNative && (num == 2 || card.Rtx50);
				action("DARNER_MENU_FRAMEGEN", num.ToString());
				action("DARNER_MENU_FG_TYPE", "dlss");
				action("DARNER_MFG_UNLOCKER", flag ? "" : "1");
			}
			string arg = Leonida.Get(s, "lx_fps");
			action("DARNER_MENU_FPS", arg);
			action("DARNER_MENU_RT", (Leonida.Get(s, "lx_rt") == "on") ? "hardware" : "off");
			action("DARNER_DLSS_PRESET", (text2 == "dlss" && text5 != "auto") ? text5.ToLowerInvariant() : "");
			action("DARNER_FULLSCREEN", (Leonida.Get(s, "lx_screen") == "fullscreen") ? "1" : "");
			action("DARNER_FPS_LINE", (Leonida.Get(s, "lx_fpsline") == "on") ? "1" : "0");
			action("DARNER_PANEL", (Leonida.Get(s, "lx_stats") == "on") ? "1" : "0");
			action("DARNER_PIPELINE_WAIT_MS", Leonida.Get(s, "lx_wait"));
			if (changed != null && File.Exists(path))
			{
				string[] fields;
				switch (changed)
				{
				case "lx_fg": fields = new[] { "DARNER_MENU_FRAMEGEN", "DARNER_MENU_FG_TYPE", "DARNER_MFG_UNLOCKER" }; break;
				case "lx_rt": fields = new[] { "DARNER_MENU_RT" }; break;
				case "lx_quality": fields = new[] { "DARNER_MENU_DLSS", "DARNER_MENU_S_RES" }; break;
				case "lx_console": case "lx_upscaler":
					fields = new[] { "DARNER_MENU_CONSOLE", "DARNER_MENU_S_RES", "DARNER_MENU_RES", "DARNER_MENU_DLSS", "DARNER_MENU_FRAMEGEN", "DARNER_MENU_FG_TYPE", "DARNER_MFG_UNLOCKER" }; break;
				case "lx_model": fields = new[] { "DARNER_DLSS_PRESET" }; break;
				case "lx_fps": fields = new[] { "DARNER_MENU_FPS" }; break;
				case "lx_screen": fields = new[] { "DARNER_FULLSCREEN" }; break;
				case "lx_fpsline": fields = new[] { "DARNER_FPS_LINE" }; break;
				case "lx_stats": fields = new[] { "DARNER_PANEL" }; break;
				case "lx_wait": fields = new[] { "DARNER_PIPELINE_WAIT_MS" }; break;
				default: fields = new string[0]; break;
				}
				if (fields.Length != 0) saved["DARNER_MENU_PRESET"] = "custom";
				foreach (var setting in mine)
					if (Array.IndexOf(fields, setting.Key) >= 0) saved[setting.Key] = setting.Value;
				mine = new List<KeyValuePair<string, string>>(saved);
			}
			StringBuilder stringBuilder = new StringBuilder();
			foreach (string item in list)
			{
				stringBuilder.Append(item).Append("\r\n");
			}
			foreach (KeyValuePair<string, string> item2 in mine)
			{
				stringBuilder.Append(item2.Key).Append('=').Append(item2.Value)
					.Append("\r\n");
			}
			string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try
			{
				File.WriteAllText(tmp, stringBuilder.ToString(), new UTF8Encoding(false));
				if (File.Exists(path)) File.Replace(tmp, path, null);
				else File.Move(tmp, path);
			}
			finally { if (File.Exists(tmp)) File.Delete(tmp); }
			s.Set("darner_menu_choices", Choices(s));
			s.Set("darner_written", File.GetLastWriteTimeUtc(path).Ticks.ToString());
			s.Save();
		}

		public static void PlaceMfg(Store s, Card card)
		{
			int num = Leonida.MfgMultiplier(s, card);
			if (num == 0)
			{
				return;
			}
			string path = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "mfg-unlocker");
			string text = MfgDir(s);
			if (Directory.Exists(path))
			{
				Directory.CreateDirectory(text);
				string[] files = Directory.GetFiles(path);
				foreach (string text2 in files)
				{
					string text3 = Path.Combine(text, Path.GetFileName(text2));
					if (!File.Exists(text3))
					{
						File.Copy(text2, text3);
					}
				}
			}
			Settings.PinMfgUnlocker(Path.GetDirectoryName(Exe(s)), num);
		}

		private static string Quote(string v)
		{
			return "\"" + v.Replace("\"", "\\\"") + "\"";
		}

		public static string Arguments(Store s, Card card, string exe, string fidelityDir, out Dictionary<string, string> env)
		{
			env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			env["DARNER_HOME"] = Home(s);
			env["DARNER_DATA_DIR"] = (s.Get("darner_data", "").Length > 0) ? Folder(s, "darner_data", null) : DataLayout.Saves(s);
			env["DARNER_CACHE_DIR"] = CacheDir(s);
			if (card.Name.Length > 0)
			{
				env["DARNER_ADAPTER"] = card.Name;
			}
			string text = Settings.StreamlineDir(s);
			if (text.Length > 0)
			{
				env["DARNER_STREAMLINE_DIR"] = text;
			}
			if (File.Exists(Path.Combine(fidelityDir, "amd_fidelityfx_framegeneration_dx12.dll")))
			{
				env["DARNER_FIDELITYFX_DIR"] = fidelityDir;
			}
			// Brokestar shows the whole start: Darner opens no preload window, shows no notices in the picture, checks
			// for no update of its own, names Brokestar in the window title, and its restarts come back here.
			env["DARNER_LAUNCHER"] = "Brokestar";
			env["DARNER_LAUNCHER_RESTART"] = RestartFlag;
			env["DARNER_UPDATE_CHECK"] = "0";
			if (ClearNext)
			{
				ClearNext = false;
				env["DARNER_CLEAR_SHADERS"] = "1";
			}
			List<string> list = new List<string>();
			list.Add("play");
			list.Add(Quote(exe));
			List<string> list2 = list;
			if (Leonida.Get(s, "lx_console") == "series-s")
			{
				list2.Add("--series-s");
			}
			list2.Add("--preload");
			if (Leonida.Get(s, "lx_warm") == "all")
			{
				env["DARNER_PRELOAD_USED_MIN"] = "1000000000";
			}
			string[] array = s.Get("extra", "").Split('\n');
			foreach (string text2 in array)
			{
				string text3 = text2.Trim();
				int num = text3.IndexOf('=');
				if (num <= 0 || text3.StartsWith("#"))
				{
					continue;
				}
				string text4 = text3.Substring(0, num).Trim().ToUpperInvariant();
				string text5 = text3.Substring(num + 1).Trim();
				if (text4.StartsWith("VICTORY_"))
				{
					text4 = text4.Substring(8);
				}
				if (text4.StartsWith("DARNER_"))
				{
					text4 = text4.Substring(7);
				}
				if (text4.StartsWith("LEONIDA_"))
				{
					text4 = text4.Substring(8);
				}
				if (!text4.StartsWith("CARD_METER") && !(text4 == "AB") && !(text4 == "DATA_DIR") && !(text4 == "CACHE_DIR"))
				{
					text4 = "DARNER_" + text4;
					if (Array.IndexOf(Governed, text4) < 0)
					{
						list2.Add("--set " + Quote(text4 + "=" + text5));
					}
				}
			}
			return string.Join(" ", list2);
		}
	}
}
