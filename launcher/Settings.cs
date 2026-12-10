using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Foxhound
{
	internal static class Settings
	{
		private static readonly string[] Base = new string[52]
		{
			"VICTORY_THIN=1", "VICTORY_JOIN_PARTS=8", "VICTORY_RELAY=2", "VICTORY_RELAY_COPY=1", "VICTORY_WIDE_BACK=1", "VICTORY_CARD_REHASH_RUNS=1", "VICTORY_JOIN_COPIES=1", "VICTORY_CARD_STEPS=2", "VICTORY_CARD_AWAKE=1", "VICTORY_CARD_BUFFERS_MIN_KB=64",
			"VICTORY_INDIRECT_WINDOW=1", "VICTORY_INDIRECT_BATCH=2", "VICTORY_UPLOAD_AHEAD=1", "VICTORY_SHOW_AFTER=1", "VICTORY_MAP_THREADS=1", "VICTORY_WC_NO_BACK=1", "VICTORY_WC_NO_BACK_MIN_KB=1024", "VICTORY_SOFT_VIEWS=copies", "VICTORY_TEXTURE_POOL=1", "VICTORY_RIPE_BLOCKS=0",
			"VICTORY_TEXTURE_NO_WAIT=1", "VICTORY_TEXTURE_CATCHUP=0", "VICTORY_TEXTURE_STAGE_MS=16", "VICTORY_LEVELS_ON_DEMAND=0", "VICTORY_PRELUDE_UPLOADS=1", "VICTORY_SHOW_NEW_LATER=1", "VICTORY_POOL_SMALL=0", "VICTORY_TABLED_REREAD=1", "VICTORY_QUEUE_HOST_TEXTURES=0", "VICTORY_TEXSPK_PASS_MS=8",
			"VICTORY_PASSES_HOT=1", "VICTORY_SUBMIT_SPLIT=1", "VICTORY_ASK_FIRST=1", "VICTORY_OFF_LINE=1", "VICTORY_FAULT_UNLOCKED=1", "VICTORY_STORE_BESIDE=1", "VICTORY_GUARD_HOT=50", "VICTORY_HEAP_SYNC_FIRST=1", "VICTORY_SYNC_IN_PLACE=1", "VICTORY_SPANS_QUICK=1",
			"VICTORY_SYNC_FINE=1", "VICTORY_HEAP_SYNC_AT_SUBMIT=1", "VICTORY_HELPER_PRIORITY=1", "VICTORY_AMBIENT=0.8", "VICTORY_AMBIENT_AIR=1.5", "VICTORY_AMBIENT_SPECULAR=1", "VICTORY_EARLY_DEPTH=1", "VICTORY_LEAVE_OUT=02384a60fda6f2d0,731a39171b568298", "VICTORY_PIPELINE_BOOK=1", "VICTORY_WAIT_RESIDENT=textures",
			"VICTORY_PRE_REFRESH=1", "VICTORY_BVH_MISS=1"
		};

		public static readonly string CaptureDir = Path.Combine(Store.Dir, "captures");

		public static readonly string DefaultCacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "victory", "cache");

		public static Opt[] Options(Card card)
		{
			string text = ((card.Gb > 0.0) ? string.Format("{0}, {1:0.#} GB", card.Name, card.Gb) : "not found");
			bool flag = MfgUnlockerThere();
			List<string> list = new List<string>();
			list.Add("0");
			list.Add("1");
			List<string> list2 = list;
			List<string> list3 = new List<string>();
			list3.Add("Off");
			List<string> list4 = list3;
			string item;
			if (card.FgNative || !card.Nvidia)
			{
				item = "NVIDIA DLSS 2x (native)";
			}
			else
			{
				item = (flag ? "NVIDIA DLSS 2x (through the MFG Unlocker)" : "NVIDIA DLSS 2x (needs RTX 40 or the MFG Unlocker)");
			}
			list4.Add(item);
			List<string> list5 = list3;
			if (card.Rtx50)
			{
				for (int i = 3; i <= 6; i++)
				{
					list2.Add(i.ToString());
					list5.Add("NVIDIA DLSS " + i + "x (native)");
				}
			}
			if (card.Nvidia && flag)
			{
				for (int i = (card.FgNative ? 2 : 3); i <= 6; i++)
				{
					list2.Add("mfg" + i);
					bool flag2 = i >= 4 && Regex.IsMatch(card.Name, "RTX\\s*30\\d\\d", RegexOptions.IgnoreCase);
					list5.Add("Victory MFG " + i + "x" + (flag2 ? " (experimental)" : ""));
				}
			}
			list2.AddRange(new string[2] { "fsr", "lossless" });
			list5.AddRange(new string[2]
			{
				FsrThere() ? "AMD FSR 3, 2x" : "AMD FSR 3, 2x (AMD's files missing beside victory.exe)",
				"Lossless Scaling (start it yourself)"
			});
			Opt opt = new Opt("engine", "Engine", false, "leonida", new string[3] { "leonida", "sandbar", "darner" }, new string[3] { "Leonida Continued", "VIctory-SandBar", "Darner" }, "Leonida Continued (github.com/ProjectLeonida/mandy, GPL-3.0) runs the title's heaviest programs in a paired form and was faster on the same save (2026-12-02: about 20 fps against 14-15). The launcher runs Leonida's own start script with these settings; a new pipeline is waited for at most 100 ms (Leonida's own 10 s froze the game) and every known pipeline is prepared before the start (Skip goes on without them). Foxhound: the layer beside this launcher (victory.exe).");
			return new Opt[16]
			{
				opt,
				new Opt("resolution", "Resolution", false, "1440", new string[3] { "1080", "1440", "4k" }, new string[3] { "1080p class: Series S profile (lightest)", "1440p: Series X profile (tested)", "4K: Series X profile" }, "The console profile the title is told it runs on, and its output size. Series S: the title's own low-resolution scene (1080p output), the lightest on the card's memory; for cards under 12 GB, with DLSS and Frame Generation as on Series X. 1440p on the Series X profile is the tested choice. 4K is the profile's stock output (scene 1440p unless DLSS sets it)."),
				new Opt("dlss", "DLSS", false, "balanced", new string[6] { "off", "dlaa", "quality", "balanced", "performance", "ultraperformance" }, new string[6] { "Off (the title's own upscaling)", "DLAA (scene at full size)", "Quality (scene at 67%)", "Balanced (scene at 58%)", "Performance (scene at 50%)", "Ultra Performance (scene at 33%)" }, "NVIDIA RTX cards, both profiles (on Series S it takes the place of the title's own upscaling to 1080p). Needs the folder of NVIDIA's Streamline SDK (set above; NVIDIA's licence does not let it be shipped here). A smaller scene is less work for the card; where the processor is the limit it changes nothing."),
				new Opt("dlss_preset", "DLSS model", false, "default", new string[7] { "default", "k", "j", "e", "f", "l", "m" }, new string[7] { "Driver's choice", "Preset K (transformer)", "Preset J (transformer)", "Preset E (CNN)", "Preset F (CNN, ultra performance)", "Preset L (transformer 2)", "Preset M (transformer 2)" }, "The network DLSS upscales with (VICTORY_DLSS_PRESET). Transformer presets are sharper and steadier in motion and cost a little more of the card; CNN presets are the older, lighter ones. A preset the installed DLSS does not have falls back to the driver's choice."),
				new Opt("framegen", "Frame Generation", false, "0", list2.ToArray(), list5.ToArray(), "Native DLSS uses the GPU's supported multiplier. Victory MFG uses the optional local MFG Unlocker plugin. Both need the Streamline SDK and hardware-accelerated GPU scheduling. The runtime limits the multiplier to the maximum reported by the provider. AMD FSR 3: frames between the title's made in the game from its depth and motion vectors, with the picture without the interface (any card; on the Series X profile it needs DLSS upscaling, and choosing it sets DLSS to Balanced). Needs AMD's FidelityFX files (amd_fidelityfx_loader_dx12.dll and amd_fidelityfx_framegeneration_dx12.dll from AMD's FidelityFX SDK, MIT licence) in a fidelityfx folder beside victory.exe. On the development PC: about 27 rendered and 54 shown a second, smoother, but with artefacts where frames differ most at this base rate (rain, hard edges such as binocular and letterbox borders, thin details); with DLSS Quality the whole PC froze after a few minutes of busy play, with Balanced not in 14 minutes. Lossless Scaling: the game is set up for the Lossless Scaling app's frame generation, which you start yourself (LSFG, X2 or Adaptive, then Scale and click the game): borderless full screen, DLSS Frame Generation off, frames shown at the next refresh. It sees the finished picture, so the interface and small bright details can smear, and it shares the card with the game: on the development PC busy scenes fell to 15 rendered and 30 shown a second. This choice sets the game up as in the one session that did not freeze there (a window, DLSS Balanced, 2.5 GB of the card left to the app, our helper threads at normal priority); with DLSS Quality and full screen two sessions froze the whole PC. Experimental: reports of the title stopping at its first loading with DLSS on: with the 60 fps frame rate (RTX 4090, RTX 5070 Ti), and with 30 fps on a PC whose memory for programs (RAM and page file) was nearly used up (RTX 5070, issue #9)."),
				new Opt("display", "Display", false, "fullscreen", new string[3] { "fullscreen", "borderless", "windowed" }, new string[3] { "Fullscreen (borderless, fills the monitor)", "Borderless window", "Window with a title bar (shows fps)" }, "How the game's window is shown (the game sets it when it starts). Exclusive fullscreen is not available."),
				new Opt("vram", "VRAM limit", false, "auto", new string[8] { "auto", "6", "8", "10", "12", "16", "20", "24" }, new string[8]
				{
					"Auto (what Windows gives; card: " + text + ")",
					"6 GB",
					"8 GB",
					"10 GB",
					"12 GB",
					"16 GB",
					"20 GB",
					"24 GB"
				}, "The most of the card's memory the layer plans with. Auto: the budget Windows reports. A lower limit leaves memory to other programs and keeps a small card from overflowing into the PC's memory (which is slow). The tested setup uses 11.6 GB at 1440p; under 12 GB choose the Series S profile."),
				new Opt("textures", "Texture loading", false, "auto", new string[3] { "auto", "sharp", "ondemand" }, new string[3] { "Auto (all detail)", "All detail loaded (sharp)", "Detail on demand (less VRAM, blurry or missing textures)" }, "All detail loaded: every texture level is put on the card. On demand: levels are loaded as they are needed; less memory, but on a full card textures stay blurry or missing (Series S test at 6 GB, 2026-11-28). Auto: all detail on every card."),
				new Opt("water", "Water", false, "light", new string[2] { "light", "nopatches" }, new string[2] { "With its light (dark patches can show)", "No dark patches (darker water, faster)" }, "The water's see-through light is made tile by tile by two of the game's programs whose translation for NVIDIA cards leaves some tiles black: dark patches around boats, people and floating objects. Leaving them out removes every patch and about 15 ms of the card's work a frame in water scenes, and the water looks darker and bluer (no teal glow). A real fix of the translation would bring the light back without the patches."),
				new Opt("raytracing", "Ray tracing", false, "off", new string[2] { "off", "bvh" }, new string[2] { "Off (estimated indirect light)", "On, experimental (the title's own ray-traced light)" }, "The title ray traces its indirect light and the shadows of lamps in its own compute programs. On runs the title's structure builder and traces (VICTORY_BVH_BUILDER=1): rooms and shaded sides get their real bounce light, for about 40 ms more of the card's time a frame in an interior (Foxhound notes, 2026-11-25), and about 1,000 more programs to prepare the first time. Off: the estimate below stands in for that light at almost no cost. Experimental: a builder that does not fully translate is switched off for the run."),
				new Opt("ambient", "Dark areas", false, "0.8", new string[5] { "0.6", "0.8", "1.0", "1.3", "1.6" }, new string[5] { "Darker (0.6)", "As tested (0.8)", "Brighter (1.0)", "Bright (1.3)", "Brightest (1.6)" }, "Ray tracing is off: an estimate stands in for the light that reaches rooms and shadows indirectly. This is the share of that estimate that is used; a higher value lifts dark rooms and shadows."),
				new Opt("fps", "Frame rate", false, "title", new string[3] { "title", "40", "60" }, new string[3] { "30 fps (the title's own)", "40 fps (experimental)", "60 fps (up to 60; uneven in busy scenes)" }, "The rate the title is told to run at (its own setting is 30; its frame time, its limiter and its simulation step follow, so the game is not faster, only smoother). The layer needs about 26 ms a frame in gameplay on the tested PC, so 40 is near what it reaches and 60 is not reached yet; frames then come as fast as they are made. Frame Generation doubles what is shown. Experimental: with 60 fps and DLSS two runs stopped where the world first loads (\"Failed to allocate upload buffer\", issue #9); at 30 fps one PC did too, with its memory for programs (RAM and page file) nearly used up."),
				new Opt("profile", "Profile", false, "1", new string[4] { "1", "2", "3", "4" }, new string[4] { "Profile 1 (the saves so far)", "Profile 2", "Profile 3", "Profile 4" }, "Separate players on one PC: each profile has its own saves and game settings (a data folder of its own under %LOCALAPPDATA%\victory), and its own name in the game (Player, Player 2, ...). Profile 1 is the folder every earlier version used."),
				new Opt("priority", "Process priority", true, "normal", new string[3] { "normal", "above", "high" }, new string[3] { "Normal", "Above normal", "High" }, "The priority Windows gives the game's process. Changes at once. Higher can steady frame times when other programs are busy."),
				new Opt("build", "Layer build", false, "release", new string[2] { "release", "diag" }, new string[2] { "Release", "Diagnostics (slower; F2 saves the frame)" }, "Diagnostics: for finding faults. Needs victory-diag.exe beside the launcher (built from the source with the diagnostics feature; not in the release). While playing, F2 saves the frame being drawn, with everything needed to look at it later, under %LOCALAPPDATA%\\foxhound\\captures (several GB each)."),
				new Opt("log", "Log", false, "full", new string[2] { "full", "warn" }, new string[2] { "Full (for bug reports)", "Warnings only" }, "What a run writes to its log file (about 50 MB an hour when full; the last 8 logs are kept).")
			};
		}

		public static bool SeriesS(Store s)
		{
			return s.Get("resolution", "1440") == "1080";
		}

		public static bool DiagThere()
		{
			return File.Exists(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "victory-diag.exe"));
		}

		public static bool Diag(Store s)
		{
			return s.Get("build", "release") == "diag" && DiagThere();
		}

		public static string StreamlineDir(Store s)
		{
			string text = s.Get("streamline_dir", "");
			if (text.Length > 0 && File.Exists(Path.Combine(text, "sl.interposer.dll")))
			{
				return text;
			}
			string text2 = Beside("streamline");
			return File.Exists(Path.Combine(text2, "sl.interposer.dll")) ? text2 : "";
		}

		public static string CacheDir(Store s)
		{
			string text = s.Get("cache_dir", "");
			return (text.Length > 0 && Directory.Exists(text)) ? text : "";
		}

		private static string Beside(params string[] parts)
		{
			string[] array = new string[parts.Length + 1];
			array[0] = Path.GetDirectoryName(Application.ExecutablePath);
			Array.Copy(parts, 0, array, 1, parts.Length);
			return Path.Combine(array);
		}

		public static bool MfgUnlockerThere()
		{
			return File.Exists(Beside("mfg-unlocker", "MFGUnlocker.dll"));
		}

		public static bool FsrThere()
		{
			return File.Exists(Beside("fidelityfx", "amd_fidelityfx_loader_dx12.dll")) && File.Exists(Beside("fidelityfx", "amd_fidelityfx_framegeneration_dx12.dll"));
		}

		public static void PinMfgUnlocker(string exeDir, int multiplier)
		{
			string path = Path.Combine(exeDir, "RTXMFG-Universal.json");
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			Dictionary<string, object> dictionary = null;
			try
			{
				if (File.Exists(path))
				{
					dictionary = javaScriptSerializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(path));
				}
			}
			catch (Exception)
			{
			}
			if (dictionary == null)
			{
				Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
				dictionary2.Add("dynamicTargetFrameRate", 0);
				dictionary2.Add("dlssgPreset", 0);
				dictionary2.Add("dlssgDefaults", 1);
				dictionary2.Add("vsyncMode", 0);
				dictionary2.Add("reflexFrameLimitFps", 0);
				dictionary2.Add("generatedOnlyDebug", false);
				dictionary2.Add("intervalLogging", false);
				dictionary2.Add("version", 13);
				dictionary = dictionary2;
			}
			dictionary["followGame"] = false;
			dictionary["mode"] = "fixed";
			dictionary["multiplier"] = multiplier;
			File.WriteAllText(path, javaScriptSerializer.Serialize(dictionary), new UTF8Encoding(false));
			string path2 = Path.Combine(exeDir, "RTXMFG-UI.ini");
			if (!File.Exists(path2))
			{
				return;
			}
			string[] array = File.ReadAllLines(path2);
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i].StartsWith("FollowGameMode=", StringComparison.OrdinalIgnoreCase))
				{
					array[i] = "FollowGameMode=0";
				}
				else if (array[i].StartsWith("Multiplier=", StringComparison.OrdinalIgnoreCase))
				{
					array[i] = "Multiplier=" + multiplier;
				}
				else if (array[i].StartsWith("DynamicMode=", StringComparison.OrdinalIgnoreCase))
				{
					array[i] = "DynamicMode=0";
				}
			}
			File.WriteAllLines(path2, array, new UTF8Encoding(false));
		}

		public static bool DlssUsable(Store s, Card card)
		{
			return StreamlineDir(s).Length > 0 && (card.Nvidia || card.Gb == 0.0);
		}

		public static Dictionary<string, string> Environment_(Store s, Card card)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			string[] array = Base;
			foreach (string text in array)
			{
				int num = text.IndexOf('=');
				dictionary[text.Substring(0, num)] = text.Substring(num + 1);
			}
			string text2 = s.Get("resolution", "1440");
			if (text2 == "1440")
			{
				dictionary["VICTORY_NATIVE_1440P"] = "1";
			}
			string text3 = s.Get("dlss", "balanced");
			if (text3 != "off" && DlssUsable(s, card))
			{
				dictionary["VICTORY_DLSS"] = "1";
				dictionary["VICTORY_DLSS_MODE"] = text3;
				dictionary["VICTORY_STREAMLINE_DIR"] = StreamlineDir(s);
				string text4 = s.Get("dlss_preset", "default");
				if (text4 != "default")
				{
					dictionary["VICTORY_DLSS_PRESET"] = text4;
				}
				string text5 = s.Get("framegen", "0");
				bool flag = text5.Length == 4 && text5.StartsWith("mfg", StringComparison.Ordinal) && text5[3] >= '2' && text5[3] <= '6';
				bool flag2 = card.Rtx50 && text5.Length == 1 && text5[0] >= '3' && text5[0] <= '6';
				if (text5 == "1" && card.Nvidia && !card.FgNative && MfgUnlockerThere())
				{
					flag = true;
				}
				if (text5 == "1" || flag2 || (flag && card.Nvidia))
				{
					dictionary["VICTORY_FRAMEGEN"] = "1";
					Dictionary<string, string> dictionary2 = dictionary;
					string value;
					if (text5 == "1")
					{
						value = "2";
					}
					else
					{
						value = (flag ? text5.Substring(3) : text5);
					}
					dictionary2["VICTORY_FRAMEGEN_FRAMES"] = value;
					if (flag)
					{
						dictionary["VICTORY_MFG_UNLOCKER"] = "1";
					}
				}
			}
			if (s.Get("raytracing", "off") == "bvh")
			{
				dictionary["VICTORY_BVH_BUILDER"] = "1";
			}
			double result;
			if (double.TryParse(s.Get("vram", "auto"), out result))
			{
				dictionary["VICTORY_VRAM_BUDGET_MB"] = ((int)(result * 1024.0)).ToString();
			}
			string text6 = s.Get("textures", "auto");
			if (text6 == "ondemand")
			{
				dictionary["VICTORY_LEVELS_ON_DEMAND"] = "1";
			}
			dictionary["VICTORY_AMBIENT"] = s.Get("ambient", "0.8");
			dictionary["VICTORY_DISPLAY"] = s.Get("display", "fullscreen");
			if (s.Get("water", "light") == "nopatches")
			{
				dictionary["VICTORY_LEAVE_OUT"] += ",5dc3b25986622949,6f225b641c5b0708";
			}
			if (s.Get("framegen", "0") == "fsr")
			{
				dictionary["VICTORY_FSR_FRAMEGEN"] = "1";
				dictionary["VICTORY_FG_RECT"] = "auto";
				dictionary["VICTORY_FG_BARS_CLEAR"] = "1";
			}
			if (s.Get("framegen", "0") == "lossless")
			{
				dictionary["VICTORY_DISPLAY"] = "windowed";
				dictionary["VICTORY_TEARING"] = "0";
				dictionary["VICTORY_HELPER_PRIORITY"] = "0";
				if (!dictionary.ContainsKey("VICTORY_VRAM_BUDGET_MB") && card.Gb > 4.0)
				{
					dictionary["VICTORY_VRAM_BUDGET_MB"] = ((int)((card.Gb - 2.5) * 1024.0)).ToString();
				}
			}
			dictionary["VICTORY_LAUNCHER_KEYS"] = "1";
			if (!File.Exists(ControlSet.FilePath))
			{
				new ControlSet().Save();
			}
			dictionary["VICTORY_CONTROLS_FILE"] = ControlSet.FilePath;
			if (CacheDir(s).Length > 0)
			{
				dictionary["VICTORY_CACHE_DIR"] = CacheDir(s);
			}
			string text7 = s.Get("fps", "title");
			if (text7 == "40")
			{
				dictionary["VICTORY_FRAME_INTERVAL_MS"] = "25";
			}
			else if (text7 == "60")
			{
				dictionary["VICTORY_FRAME_INTERVAL_MS"] = "16.667";
			}
			string text8 = s.Get("profile", "1");
			if (text8 == "2" || text8 == "3" || text8 == "4")
			{
				dictionary["VICTORY_DATA_DIR"] = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "victory", "data-profile" + text8);
				dictionary["VICTORY_GAMERTAG"] = "Player " + text8;
			}
			if (s.Get("log", "full") == "warn")
			{
				dictionary["VICTORY_LOG"] = "warn";
			}
			if (Diag(s))
			{
				dictionary["VICTORY_RECORD"] = CaptureDir;
			}
			array = s.Get("extra", "").Split('\n');
			foreach (string text9 in array)
			{
				string text10 = text9.Trim();
				int num = text10.IndexOf('=');
				if (num > 0 && !text10.StartsWith("#"))
				{
					string text11 = text10.Substring(0, num).Trim();
					if (!text11.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase))
					{
						text11 = "VICTORY_" + text11;
					}
					dictionary[text11.ToUpperInvariant()] = text10.Substring(num + 1).Trim();
				}
			}
			return dictionary;
		}

		public static string FindExecutable(string folder)
		{
			try
			{
				string text = OneExecutable(folder);
				if (text != null)
				{
					return text;
				}
				string[] directories = Directory.GetDirectories(folder);
				foreach (string folder2 in directories)
				{
					text = OneExecutable(folder2);
					if (text != null)
					{
						return text;
					}
				}
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
			return null;
		}

		private static string OneExecutable(string folder)
		{
			string[] files;
			try
			{
				files = Directory.GetFiles(folder, "*.exe");
			}
			catch (IOException)
			{
				return null;
			}
			catch (UnauthorizedAccessException)
			{
				return null;
			}
			if (files.Length == 1)
			{
				return files[0];
			}
			string text = null;
			int num = 0;
			string[] array = files;
			foreach (string text2 in array)
			{
				if (Path.GetFileName(text2).StartsWith("game", StringComparison.OrdinalIgnoreCase))
				{
					text = text2;
					num++;
				}
			}
			return (num == 1) ? text : null;
		}
	}
}
