using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Foxhound
{
	internal static class Leonida
	{
		private const string Mark = "LEONIDA_BROKESTAR=";


		public static readonly string RelaunchFlag = Path.Combine(Store.Dir, "leonida-relaunch.flag");

		public static readonly string[] Keys = new string[20]
		{
			"lx_console", "engine", "lx_upscaler", "lx_quality", "lx_model", "lx_fg", "lx_rt", "ambient", "textures", "lx_vignette",
			"lx_blur", "lx_fps", "lx_screen", "lx_smooth", "lx_fpsline", "lx_stats", "lx_wait", "lx_warm", "priority", "log"
		};

		private static readonly Dictionary<string, string[]> ValuesOf = new Dictionary<string, string[]>
		{
			{
				"lx_console",
				new string[2] { "series-s", "series-x" }
			},
			{
				"lx_upscaler",
				new string[3] { "dlss", "fsr", "native" }
			},
			{
				"lx_quality",
				new string[5] { "dlaa", "quality", "balanced", "performance", "ultra" }
			},
			{
				"lx_model",
				new string[7] { "auto", "F", "E", "K", "L", "M", "J" }
			},
			{
				"lx_fg",
				new string[7] { "off", "fsr2", "dlss2", "dlss3", "dlss4", "dlss5", "dlss6" }
			},
			{
				"lx_fps",
				new string[3] { "30", "40", "60" }
			},
			{
				"lx_screen",
				new string[2] { "fullscreen", "windowed" }
			},
			{
				"lx_rt",
				new string[2] { "off", "on" }
			},
			{
				"lx_vignette",
				new string[2] { "game", "off" }
			},
			{
				"lx_blur",
				new string[2] { "off", "on" }
			},
			{
				"lx_smooth",
				new string[2] { "off", "on" }
			},
			{
				"lx_fpsline",
				new string[2] { "on", "off" }
			},
			{
				"lx_stats",
				new string[2] { "off", "on" }
			},
			{
				"lx_wait",
				new string[4] { "100", "0", "1000", "10000" }
			},
			{
				"lx_warm",
				new string[2] { "used", "all" }
			}
		};

		private static readonly Dictionary<string, string> Scale = new Dictionary<string, string>
		{
			{ "dlaa", "1" },
			{ "quality", "0.6667" },
			{ "balanced", "0.6" },
			{ "performance", "0.5" },
			{ "ultra", "0.3333" }
		};

		private static readonly Dictionary<string, double> ScaleOf = new Dictionary<string, double>
		{
			{ "dlaa", 1.0 },
			{
				"quality",
				2.0 / 3.0
			},
			{ "balanced", 0.6 },
			{ "performance", 0.5 },
			{
				"ultra",
				1.0 / 3.0
			}
		};

		private static readonly string[] Governed = new string[27]
		{
			"LEONIDA_UI_CONSOLE", "LEONIDA_UI_UPSCALER", "LEONIDA_UI_QUALITY", "LEONIDA_UI_FG", "LEONIDA_UI_FPS", "LEONIDA_UI_ADVANCED", "LEONIDA_DLSS_PRESET", "LEONIDA_BVH_BUILDER", "LEONIDA_FULLSCREEN", "LEONIDA_PANEL",
			"LEONIDA_FPS_LINE", "LEONIDA_VIPATCH_NO_VIGNETTE", "LEONIDA_MENU_SMOOTH_MOTION", "LEONIDA_PIPELINE_WAIT_MS", "LEONIDA_UPSCALE", "LEONIDA_RENDER_SCALE", "LEONIDA_RENDER_SCALE_MIN", "LEONIDA_FRAME_GEN", "LEONIDA_FSR_FRAMEGEN", "LEONIDA_MENU_CONSOLE",
			"LEONIDA_OWN_UPSCALER", "LEONIDA_FSR_UPSCALER", "LEONIDA_FPS_CAP", "LEONIDA_DLSS_SHARPNESS", "LEONIDA_OUTPUT", "LEONIDA_TITLE_30", "LEONIDA_MFG_UNLOCKER"
		};

		public static string Dir(Store s)
		{
			string[] array = new string[3]
			{
				s.Get("leonida_dir", ""),
				Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "leonida", "d3d12"),
				"D:\\mandy-src\\d3d12"
			};
			foreach (string text in array)
			{
				if (text.Length > 0 && File.Exists(Path.Combine(text, "scripts", "play-nvidia.ps1")))
				{
					return text;
				}
			}
			return "";
		}

		public static bool There(Store s)
		{
			return Dir(s).Length > 0;
		}

		public static bool Chosen(Store s)
		{
			return There(s) && s.Get("engine", "leonida") != "sandbar";
		}

		public static string CacheDir(Store s)
		{
			// The launcher's setting, else its own folder in Brokestar's tree (DataLayout.cs).
			string text = s.Get("leonida_cache", "");
			return (text.Length > 0) ? text : DataLayout.Cache(s, "leonida");
		}

		public static void MakeDefaultOnce(Store s)
		{
			if (!(s.Get("engine_default", "") == "leonida"))
			{
				if (There(s))
				{
					s.Set("engine", "leonida");
				}
				s.Set("engine_default", "leonida");
				s.Save();
			}
		}

		public static string ExeDir(Store s)
		{
			return Path.Combine(Dir(s), "target", "diag");
		}

		public static string MenuFile(Store s)
		{
			return Path.Combine(Dir(s), "leonida-settings.txt");
		}

		public static string Control(string key)
		{
			if (key == "lx_console" || key == "lx_upscaler")
			{
				return "cards";
			}
			switch (key)
			{
			default:
				if (!(key == "lx_wait"))
				{
					return (ToggleOn(key) != null) ? "toggle" : "list";
				}
				goto case "lx_quality";
			case "lx_quality":
			case "ambient":
			case "lx_fps":
				return "slider";
			}
		}

		public static string ToggleOn(string key)
		{
			switch (key)
			{
			case "lx_rt":
			case "lx_fpsline":
			case "lx_stats":
			case "lx_blur":
			case "lx_smooth":
				return "on";
			case "lx_vignette":
				return "game";
			case "lx_screen":
				return "fullscreen";
			default:
				return null;
			}
		}

		public static string[] Order(string key, string[] values)
		{
			if (key == "lx_quality")
			{
				return new string[5] { "ultra", "performance", "balanced", "quality", "dlaa" };
			}
			if (key == "lx_wait")
			{
				return new string[4] { "0", "100", "1000", "10000" };
			}
			return values;
		}

		public static string[] Values(string key)
		{
			string[] value;
			return ValuesOf.TryGetValue(key, out value) ? value : null;
		}

		public static string Get(Store s, string key)
		{
			string text = s.Get(key, "");
			string[] array = Values(key);
			if (array != null && Array.IndexOf(array, text) >= 0)
			{
				return text;
			}
			switch (key)
			{
			case "lx_console":
				return (s.Get("resolution", "1080") == "1080") ? "series-s" : "series-x";
			case "lx_upscaler":
				return (s.Get("dlss", "quality") == "off") ? "native" : "dlss";
			case "lx_quality":
				switch (s.Get("dlss", "quality"))
				{
				case "dlaa":
					return "dlaa";
				case "balanced":
					return "balanced";
				case "performance":
					return "performance";
				case "ultraperformance":
					return "ultra";
				default:
					return "quality";
				}
			case "lx_model":
			{
				string text3 = s.Get("dlss_preset", "default").ToUpperInvariant();
				return (Array.IndexOf(Values("lx_model"), text3) >= 0) ? text3 : "auto";
			}
			case "lx_fg":
			{
				string text2 = s.Get("framegen", "0");
				if (text2 == "fsr")
				{
					return "fsr2";
				}
				if (text2 == "1")
				{
					return "dlss2";
				}
				if (text2.StartsWith("mfg", StringComparison.Ordinal) && text2.Length == 4)
				{
					return "dlss" + text2[3];
				}
				if (text2.Length == 1 && text2[0] >= '3' && text2[0] <= '6')
				{
					return "dlss" + text2;
				}
				return "off";
			}
			case "lx_fps":
			{
				string text2 = s.Get("fps", "title");
				return (text2 == "title") ? "30" : text2;
			}
			case "lx_screen":
				return (s.Get("display", "fullscreen") == "windowed") ? "windowed" : "fullscreen";
			case "lx_rt":
				return (s.Get("raytracing", "off") == "bvh") ? "on" : "off";
			case "lx_warm":
				return (s.Get("leonida_precompile_all", "0") == "1") ? "all" : "used";
			default:
				return (array != null) ? array[0] : text;
			}
		}

		public static List<string> Unavailable(Store s, Card card, string key, bool strict = false)
		{
			if (SandBar.Chosen(s))
			{
				return UnavailableSandBar(s, card, key, strict);
			}
			List<string> list = new List<string>();
			string text = Get(s, "lx_console");
			string text2 = Effective(s, card, "lx_upscaler");
			bool flag = Settings.DlssUsable(s, card);
			bool flag2 = Settings.MfgUnlockerThere();
			switch (key)
			{
			case "lx_upscaler":
				if (!flag)
				{
					list.Add("dlss");
				}
				if (text == "series-x")
				{
					list.Add("fsr");
				}
				break;
			case "lx_quality":
			{
				if (!(text2 == "fsr"))
				{
					break;
				}
				string[] array = Values(key);
				foreach (string text3 in array)
				{
					if (text3 != "quality")
					{
						list.Add(text3);
					}
				}
				break;
			}
			case "lx_model":
			{
				if (!(text2 != "dlss"))
				{
					break;
				}
				string[] array = Values(key);
				foreach (string text4 in array)
				{
					if (text4 != "auto")
					{
						list.Add(text4);
					}
				}
				break;
			}
			case "lx_fg":
			{
				bool flag3 = Get(s, "lx_rt") == "on";
				bool flag4 = strict && text2 == "fsr";
				if (flag3 || flag4 || !Settings.FsrThere())
				{
					list.Add("fsr2");
				}
				for (int i = 2; i <= 6; i++)
				{
					bool flag5 = card.FgNative && (i == 2 || card.Rtx50);
					if (flag3 || flag4 || !card.Nvidia || !flag || (!flag5 && !flag2))
					{
						list.Add("dlss" + i);
					}
				}
				break;
			}
			}
			return list;
		}

		private static List<string> UnavailableSandBar(Store s, Card card, string key, bool strict)
		{
			List<string> list = new List<string>();
			string text = Get(s, "lx_console");
			string text2 = Effective(s, card, "lx_upscaler");
			bool flag = Settings.DlssUsable(s, card);
			switch (key)
			{
			case "lx_upscaler":
				if (!flag)
				{
					list.Add("dlss");
				}
				list.Add((text == "series-s") ? "native" : "fsr");
				break;
			case "lx_quality":
				if (text2 != "dlss")
				{
					string[] array = Values(key);
					foreach (string text3 in array)
					{
						if (text3 != "quality")
						{
							list.Add(text3);
						}
					}
				}
				else if (text == "series-s")
				{
					list.Add("dlaa");
				}
				break;
			case "lx_model":
			{
				if (!(text2 != "dlss"))
				{
					break;
				}
				string[] array = Values(key);
				foreach (string text4 in array)
				{
					if (text4 != "auto")
					{
						list.Add(text4);
					}
				}
				break;
			}
			case "lx_fg":
			{
				bool flag2 = Get(s, "lx_rt") == "on";
				bool flag3 = (strict ? (text2 != "dlss") : (!flag));
				if (flag2 || flag3 || !Settings.FsrThere())
				{
					list.Add("fsr2");
				}
				for (int i = 2; i <= 6; i++)
				{
					bool flag4 = card.FgNative && (i == 2 || card.Rtx50);
					if (flag2 || flag3 || !card.Nvidia || (!flag4 && !SandBar.MfgThere(s)))
					{
						list.Add("dlss" + i);
					}
				}
				break;
			}
			}
			return list;
		}

		public static string Effective(Store s, Card card, string key)
		{
			string text = Get(s, key);
			switch (key)
			{
			case "lx_upscaler":
			{
				bool flag = Get(s, "lx_console") == "series-x";
				if (text == "dlss" && !Settings.DlssUsable(s, card))
				{
					if (flag)
					{
						text = "native";
					}
					else
					{
						text = (SandBar.Chosen(s) ? "fsr" : "native");
					}
				}
				if (text == "fsr" && flag)
				{
					return "native";
				}
				if (text == "native" && !flag && SandBar.Chosen(s))
				{
					return "fsr";
				}
				return text;
			}
			case "lx_quality":
			{
				string text2 = Effective(s, card, "lx_upscaler");
				if (text2 == "fsr" || (SandBar.Chosen(s) && text2 != "dlss"))
				{
					return "quality";
				}
				if (SandBar.Chosen(s) && text == "dlaa" && Get(s, "lx_console") == "series-s")
				{
					return "quality";
				}
				return text;
			}
			case "lx_fg":
			case "lx_model":
				return Unavailable(s, card, key, true).Contains(text) ? Values(key)[0] : text;
			default:
				return text;
			}
		}

		private static int[] Output(string console, string up)
		{
			if (console == "series-s")
			{
				return new int[2] { 1920, 1080 };
			}
			return (up == "native") ? new int[2] { 2560, 1440 } : new int[2] { 3840, 2160 };
		}

		public static string RenderSize(Store s, Card card, string quality)
		{
			string console = Get(s, "lx_console");
			string up = Effective(s, card, "lx_upscaler");
			int[] array = Output(console, up);
			double num = ScaleOf[quality];
			return string.Format("{0}×{1}", (int)Math.Round((double)array[0] * num / 2.0) * 2, (int)Math.Round((double)array[1] * num / 2.0) * 2);
		}

		private static bool Ru(Store s)
		{
			string text = s.Get("launcher_language", "");
			return text == "ru-RU" || text == "uk-UA";
		}

		public static string Group(string key)
		{
			switch (key)
			{
			case "lx_console":
			case "engine":
				return "console";
			case "lx_upscaler":
			case "lx_quality":
			case "lx_model":
			case "lx_fg":
				return "upscaler";
			case "lx_rt":
			case "ambient":
			case "textures":
			case "lx_vignette":
			case "lx_blur":
				return "graphics";
			case "lx_fps":
			case "lx_screen":
			case "lx_smooth":
				return "display";
			case "lx_fpsline":
			case "lx_stats":
				return "overlay";
			default:
				return "system";
			}
		}

		public static string Title(Store s, string key)
		{
			bool flag = Ru(s);
			switch (key)
			{
			case "lx_console":
				return flag ? "Эмуляция" : "Emulation";
			case "lx_upscaler":
				return flag ? "Апскейлер" : "Upscaler";
			case "lx_quality":
				return flag ? "Разрешение рендера" : "Render resolution";
			case "lx_model":
				return flag ? "Модель DLSS" : "DLSS model";
			case "lx_fg":
				return flag ? "Генерация кадров" : "Frame generation";
			case "lx_fps":
				return flag ? "Частота кадров" : "Frame rate";
			case "lx_screen":
				return flag ? "Полный экран" : "Fullscreen";
			case "lx_rt":
				return flag ? "Трассировка лучей" : "Ray tracing";
			case "lx_vignette":
				return flag ? "Затемнение углов" : "Vignette";
			case "lx_blur":
				return flag ? "Размытие в движении" : "Motion blur";
			case "lx_smooth":
				return "NVIDIA Smooth Motion";
			case "lx_fpsline":
				return flag ? "Счётчик FPS" : "FPS counter";
			case "lx_stats":
				return flag ? "Панель статистики (F3)" : "Stats panel (F3)";
			case "lx_wait":
				return flag ? "Ожидание новых шейдеров" : "Wait for new shaders";
			case "lx_warm":
				return flag ? "Подготовка пайплайнов" : "Pipeline preparation";
			default:
				return null;
			}
		}

		public static string[] Names(Store s, Card card, string key)
		{
			bool flag = Ru(s);
			string[] array = Values(key);
			string[] array2 = new string[array.Length];
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i];
				string text2 = text;
				switch (key)
				{
				case "lx_console":
					text2 = ((text == "series-s") ? "Series S" : "Series X");
					break;
				case "lx_upscaler":
					if (text == "dlss")
					{
						text2 = "NVIDIA DLSS";
					}
					else if (text == "fsr")
					{
						text2 = (flag ? "AMD FSR (игры, медленно)" : "AMD FSR (the game's, slow)");
					}
					else
					{
						text2 = (flag ? "Отключен" : "Off");
					}
					break;
				case "lx_quality":
				{
					string text3;
					switch (text)
					{
					default:
						text3 = "Ultra Performance · 33%";
						break;
					case "performance":
						text3 = "Performance · 50%";
						break;
					case "balanced":
						text3 = "Balanced · 60%";
						break;
					case "quality":
						text3 = "Quality · 67%";
						break;
					case "dlaa":
						text3 = (flag ? "100% · DLAA" : "100% · DLAA");
						break;
					}
					string text4 = text3;
					text2 = text4 + " · " + RenderSize(s, card, text);
					break;
				}
				case "lx_model":
				{
					string text6;
					switch (text)
					{
					default:
						text6 = text + " · Transformer 2";
						break;
					case "J":
						text6 = "J · Transformer";
						break;
					case "K":
						text6 = "K · Transformer";
						break;
					case "E":
						text6 = "E · CNN";
						break;
					case "F":
						text6 = "F · CNN (Ultra Performance)";
						break;
					case "auto":
						text6 = (flag ? "Авто" : "Auto");
						break;
					}
					text2 = text6;
					break;
				}
				case "lx_fg":
				{
					if (text == "off")
					{
						text2 = (flag ? "Выкл." : "Off");
						break;
					}
					if (text == "fsr2")
					{
						text2 = "AMD FSR · 2×";
						break;
					}
					int num = text[4] - 48;
					bool flag2 = card.FgNative && (num == 2 || card.Rtx50);
					text2 = "NVIDIA DLSS · " + num + "×" + (flag2 ? "" : " · MFG Unlocker") + ((num < 4 || card.Rtx50) ? "" : (flag ? " · эксперим." : " · experimental"));
					break;
				}
				case "lx_fps":
					if (text == "30")
					{
						text2 = (flag ? "30 FPS · ровно, как в игре" : "30 FPS · steady, the game's own");
					}
					else
					{
						text2 = text + " FPS";
					}
					break;
				case "lx_screen":
					if (text == "fullscreen")
					{
						text2 = (flag ? "Полный экран (без рамки)" : "Fullscreen (borderless)");
					}
					else
					{
						text2 = (flag ? "В окне" : "Windowed");
					}
					break;
				case "lx_rt":
					if (text == "on")
					{
						text2 = (flag ? "Вкл. · эксперим., без генерации кадров" : "On · experimental, no frame generation");
					}
					else
					{
						text2 = (flag ? "Выкл." : "Off");
					}
					break;
				case "lx_vignette":
					if (text == "game")
					{
						text2 = (flag ? "Как в игре" : "As in the game");
					}
					else
					{
						text2 = (flag ? "Убрать" : "Off");
					}
					break;
				case "lx_blur":
				case "lx_smooth":
				case "lx_stats":
					if (text == "on")
					{
						text2 = (flag ? "Вкл." : "On");
					}
					else
					{
						text2 = (flag ? "Выкл." : "Off");
					}
					break;
				case "lx_fpsline":
					if (text == "on")
					{
						text2 = (flag ? "Вкл." : "On");
					}
					else
					{
						text2 = (flag ? "Выкл." : "Off");
					}
					break;
				case "lx_wait":
				{
					string text5;
					switch (text)
					{
					default:
						text5 = (flag ? "10 с · без пропусков, с фризами" : "10 s · nothing missing, freezes");
						break;
					case "1000":
						text5 = (flag ? "1 с" : "1 s");
						break;
					case "0":
						text5 = (flag ? "Не ждать" : "Never");
						break;
					case "100":
						text5 = (flag ? "100 мс · плавно" : "100 ms · smooth");
						break;
					}
					text2 = text5;
					break;
				}
				case "lx_warm":
					if (text == "used")
					{
						text2 = (flag ? "Использованные (быстро)" : "Used ones (quick)");
					}
					else
					{
						text2 = (flag ? "Все известные (час и больше)" : "All known (an hour or more)");
					}
					break;
				}
				array2[i] = text2;
			}
			return array2;
		}

		public static Dictionary<string, string> Info(Store s, Card card, string key)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			if (key == "lx_quality")
			{
				string[] array = Values(key);
				foreach (string text in array)
				{
					dictionary[text] = RenderSize(s, card, text);
				}
			}
			if (key == "lx_fg")
			{
				for (int j = 2; j <= 6; j++)
				{
					bool flag = card.FgNative && (j == 2 || card.Rtx50);
					dictionary["dlss" + j] = (flag ? "" : "u") + ((j >= 4 && !card.Rtx50) ? "e" : "");
				}
			}
			return dictionary;
		}

		public static bool Normalize(Store s, Card card)
		{
			bool result = false;
			for (int i = 0; i < 3; i++)
			{
				string[] keys = Keys;
				foreach (string text in keys)
				{
					if (text.StartsWith("lx_", StringComparison.Ordinal))
					{
						string text2 = Effective(s, card, text);
						if (s.Get(text, "") != text2)
						{
							s.Set(text, text2);
							result = true;
						}
					}
				}
			}
			return result;
		}

		public static void Pick(Store s, Card card, string key, string value)
		{
			string[] array = Values(key);
			if (array == null || Array.IndexOf(array, value) < 0 || Unavailable(s, card, key).Contains(value))
			{
				return;
			}
			s.Set(key, value);
			if (key == "lx_rt" && value == "on")
			{
				s.Set("lx_fg", "off");
			}
			if (key == "lx_fg" && value != "off")
			{
				string text = Effective(s, card, "lx_upscaler");
				bool flag = Settings.DlssUsable(s, card);
				if (SandBar.Chosen(s) && text != "dlss" && flag)
				{
					s.Set("lx_upscaler", "dlss");
				}
				else if (!SandBar.Chosen(s) && text == "fsr")
				{
					s.Set("lx_upscaler", flag ? "dlss" : "native");
				}
			}
			Normalize(s, card);
			if (key == "lx_upscaler" && value == "fsr")
			{
				s.Set("lx_quality", "quality");
			}
			if (key == "lx_upscaler" && (value == "fsr" || (SandBar.Chosen(s) && value != "dlss")) && Get(s, "lx_fg") != "off")
			{
				s.Set("lx_fg", "off");
			}
			if (key == "lx_console" && value == "series-x" && Get(s, "lx_upscaler") == "fsr")
			{
				s.Set("lx_upscaler", "native");
			}
			s.Save();
		}

		public static string Recommend(Store s, Card card)
		{
			bool flag = Ru(s);
			bool flag2 = Settings.DlssUsable(s, card);
			bool flag3 = Settings.MfgUnlockerThere();
			List<string> list = new List<string>();
			if (There(s))
			{
				s.Set("engine", "leonida");
			}
			s.Set("lx_console", "series-s");
			list.Add(flag ? "Series S: самый лёгкий профиль, Series X пока экспериментальный." : "Series S: the lightest profile; Series X is experimental here.");
			if (flag2)
			{
				s.Set("lx_upscaler", "dlss");
				s.Set("lx_quality", "quality");
				s.Set("lx_model", "auto");
				list.Add(flag ? "DLSS Quality: 1280×720, родной размер Series S, самая чёткая картинка без лишней нагрузки (упор в процессор)." : "DLSS Quality: 1280x720, Series S' own size, the sharpest picture for little cost (the processor is the limit).");
			}
			else
			{
				s.Set("lx_upscaler", "native");
				s.Set("lx_quality", "dlaa");
				List<string> list2 = list;
				string item;
				if (card.Nvidia)
				{
					item = (flag ? "DLSS не настроен (папка Streamline): апскейлер отключен." : "DLSS is not set up (Streamline folder): upscaler off.");
				}
				else
				{
					item = (flag ? "Не NVIDIA: апскейлер отключен (FSR игры очень медленный)." : "Not NVIDIA: upscaler off (the game's FSR is very slow here).");
				}
				list2.Add(item);
			}
			string text = "off";
			if (flag2 && card.FgNative)
			{
				text = (card.Rtx50 ? "dlss3" : "dlss2");
			}
			else if (flag2 && card.Nvidia && flag3)
			{
				text = "dlss2";
			}
			else if (Settings.FsrThere())
			{
				text = "fsr2";
			}
			s.Set("lx_fg", text);
			if (text != "off")
			{
				list.Add(flag ? ("Генерация кадров: " + ((text == "fsr2") ? "FSR 2×." : ("DLSS " + text[4] + "×" + (card.FgNative ? "." : " через MFG Unlocker.")))) : ("Frame generation: " + ((text == "fsr2") ? "FSR 2x." : ("DLSS " + text[4] + "x" + (card.FgNative ? "." : " through the MFG Unlocker.")))));
			}
			s.Set("lx_fps", "30");
			s.Set("lx_screen", "fullscreen");
			s.Set("lx_rt", "off");
			s.Set("lx_vignette", "game");
			s.Set("lx_blur", "off");
			s.Set("lx_smooth", "off");
			s.Set("lx_fpsline", "on");
			s.Set("lx_stats", "off");
			s.Set("lx_wait", "100");
			s.Set("lx_warm", "used");
			s.Set("textures", "auto");
			s.Set("ambient", "0.8");
			list.Add(flag ? "30 FPS (ровно), полный экран, без лучей." : "30 FPS (steady), fullscreen, no ray tracing.");
			s.Save();
			return string.Join(" ", list.ToArray());
		}

		public static void MarkMenu(Store s)
		{
			string path = MenuFile(s);
			List<string> list2;
			if (!File.Exists(path))
			{
				List<string> list = new List<string>();
				list.Add("# Saved by the F1 menu; play.ps1 applies these after its own settings (an empty value: unset).");
				list2 = list;
			}
			else
			{
				list2 = new List<string>(File.ReadAllLines(path));
			}
			List<string> list3 = list2;
			if (!list3.Exists((string l) => l.StartsWith("LEONIDA_BROKESTAR=", StringComparison.Ordinal)))
			{
				list3.Add("LEONIDA_BROKESTAR=1");
				File.WriteAllText(path, string.Join("\r\n", list3.ToArray()) + "\r\n", new UTF8Encoding(false));
			}
		}

		public static void ImportMenu(Store s)
		{
			string path = MenuFile(s);
			if (!File.Exists(path))
			{
				return;
			}
			List<string> list = new List<string>();
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			string[] array = File.ReadAllLines(path);
			foreach (string text in array)
			{
				int num = text.IndexOf('=');
				string text2 = ((num > 0) ? text.Substring(0, num).Trim() : "");
				if (text2.Length > 0 && Array.IndexOf(Governed, text2) >= 0)
				{
					dictionary[text2] = text.Substring(num + 1).Trim();
				}
				else if (text.Trim().Length > 0)
				{
					list.Add(text);
				}
			}
			if (dictionary.Count == 0)
			{
				return;
			}
			bool flag = list.Exists((string l) => l.StartsWith("LEONIDA_BROKESTAR=", StringComparison.Ordinal));
			foreach (string key in dictionary.Keys)
			{
				if (key.StartsWith("LEONIDA_UI_", StringComparison.Ordinal))
				{
					flag = true;
				}
			}
			if (!flag)
			{
				dictionary.Clear();
			}
			Action<string, string> action = (string key, string value2) =>
			{
				if (Array.IndexOf(Values(key), value2) >= 0)
				{
					s.Set(key, value2);
				}
			};
			string value;
			if (dictionary.TryGetValue("LEONIDA_UI_CONSOLE", out value))
			{
				action("lx_console", value);
			}
			if (dictionary.TryGetValue("LEONIDA_UI_UPSCALER", out value))
			{
				action("lx_upscaler", value);
			}
			if (dictionary.TryGetValue("LEONIDA_UI_QUALITY", out value))
			{
				action("lx_quality", value);
			}
			if (dictionary.TryGetValue("LEONIDA_UI_FG", out value))
			{
				action("lx_fg", value);
			}
			if (dictionary.TryGetValue("LEONIDA_UI_FPS", out value))
			{
				action("lx_fps", value);
			}
			if (dictionary.TryGetValue("LEONIDA_DLSS_PRESET", out value))
			{
				action("lx_model", (value.Length == 0) ? "auto" : value.ToUpperInvariant());
			}
			if (dictionary.TryGetValue("LEONIDA_BVH_BUILDER", out value))
			{
				action("lx_rt", (value == "1") ? "on" : "off");
			}
			if (dictionary.TryGetValue("LEONIDA_FULLSCREEN", out value))
			{
				action("lx_screen", (value == "1") ? "fullscreen" : "windowed");
			}
			if (dictionary.TryGetValue("LEONIDA_PANEL", out value))
			{
				action("lx_stats", (value == "1") ? "on" : "off");
			}
			if (dictionary.TryGetValue("LEONIDA_FPS_LINE", out value))
			{
				action("lx_fpsline", (value == "0") ? "off" : "on");
			}
			if (dictionary.TryGetValue("LEONIDA_VIPATCH_NO_VIGNETTE", out value))
			{
				action("lx_vignette", (value == "1") ? "off" : "game");
			}
			if (dictionary.TryGetValue("LEONIDA_MENU_SMOOTH_MOTION", out value))
			{
				action("lx_smooth", (value == "1") ? "on" : "off");
			}
			if (dictionary.TryGetValue("LEONIDA_PIPELINE_WAIT_MS", out value))
			{
				action("lx_wait", value);
			}
			if (Get(s, "lx_rt") == "on")
			{
				s.Set("lx_fg", "off");
			}
			s.Save();
			try
			{
				File.WriteAllText(path, string.Join("\r\n", list.ToArray()) + "\r\n", new UTF8Encoding(false));
			}
			catch (Exception)
			{
			}
		}

		public static int MfgMultiplier(Store s, Card card)
		{
			string text = Effective(s, card, "lx_fg");
			if (!text.StartsWith("dlss", StringComparison.Ordinal) || !Settings.MfgUnlockerThere())
			{
				return 0;
			}
			int num = text[4] - 48;
			return (!card.FgNative || (num != 2 && !card.Rtx50)) ? num : 0;
		}

		public static string PlaceMfgUnlocker(Store s)
		{
			string text = ExeDir(s);
			string path = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "mfg-unlocker");
			string text2 = Path.Combine(text, "mfg-unlocker");
			Directory.CreateDirectory(text2);
			string[] files = Directory.GetFiles(path);
			foreach (string text3 in files)
			{
				string text4 = Path.Combine(text2, Path.GetFileName(text3));
				if (!File.Exists(text4) || File.GetLastWriteTimeUtc(text4) < File.GetLastWriteTimeUtc(text3))
				{
					File.Copy(text3, text4, true);
				}
			}
			return text;
		}

		private static string Q(string v)
		{
			return "'" + (v ?? "").Replace("'", "''") + "'";
		}

		public static string Command(Store s, Card card, string exe, string fidelityDir, out Dictionary<string, string> env)
		{
			env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			List<string> list = new List<string>();
			list.Add("-Exe " + Q(exe));
			List<string> list2 = list;
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			string text = Get(s, "lx_console");
			string text2 = Effective(s, card, "lx_upscaler");
			string text3 = Effective(s, card, "lx_quality");
			string text4 = Effective(s, card, "lx_fg");
			string text5 = Effective(s, card, "lx_model");
			bool flag = text == "series-x";
			if (flag)
			{
				list2.Add("-SeriesX");
			}
			if (text2 == "dlss")
			{
				list2.Add("-Dlss " + ((text3 == "dlaa") ? "quality" : text3));
				if (text3 == "dlaa")
				{
					dictionary["LEONIDA_RENDER_SCALE"] = "1";
				}
				dictionary["LEONIDA_DLSS_PRESET"] = ((text5 == "auto") ? "" : text5);
			}
			else
			{
				list2.Add("-NoDlss");
				dictionary["LEONIDA_DLSS_PRESET"] = "";
				if (text2 == "fsr")
				{
					dictionary["LEONIDA_UPSCALE"] = "";
				}
				else if (flag)
				{
					dictionary["LEONIDA_OWN_UPSCALER"] = "1";
					dictionary["LEONIDA_OUTPUT"] = "2560x1440";
					dictionary["LEONIDA_RENDER_SCALE"] = Scale[text3];
				}
				else
				{
					dictionary["LEONIDA_UPSCALE"] = "stretch";
					dictionary["LEONIDA_RENDER_SCALE"] = Scale[text3];
				}
			}
			if (Get(s, "lx_rt") == "on")
			{
				list2.Add("-RayTracing");
			}
			if (text4 == "fsr2")
			{
				list2.Add("-NoFrameGen");
				list2.Add("-FsrFrameGen");
				if (File.Exists(Path.Combine(fidelityDir, "amd_fidelityfx_framegeneration_dx12.dll")))
				{
					list2.Add("-FidelityFxDir " + Q(fidelityDir));
				}
				dictionary["LEONIDA_MFG_UNLOCKER"] = "0";
			}
			else if (text4.StartsWith("dlss", StringComparison.Ordinal))
			{
				list2.Add("-FrameGen " + text4[4]);
				dictionary["LEONIDA_FSR_FRAMEGEN"] = "0";
				dictionary["LEONIDA_MFG_UNLOCKER"] = ((MfgMultiplier(s, card) > 0) ? "1" : "0");
			}
			else
			{
				list2.Add("-NoFrameGen");
				dictionary["LEONIDA_FSR_FRAMEGEN"] = "0";
				dictionary["LEONIDA_MFG_UNLOCKER"] = "0";
			}
			string text6 = Get(s, "lx_fps");
			dictionary["LEONIDA_TITLE_30"] = ((text6 == "30") ? "1" : "");
			dictionary["LEONIDA_FPS_CAP"] = ((text6 == "40") ? "40" : "");
			if (Get(s, "lx_screen") == "fullscreen")
			{
				list2.Add("-Fullscreen");
			}
			else
			{
				dictionary["LEONIDA_FULLSCREEN"] = "";
			}
			dictionary["LEONIDA_VIPATCH_NO_VIGNETTE"] = ((Get(s, "lx_vignette") == "off") ? "1" : "");
			if (Get(s, "lx_blur") == "on")
			{
				list2.Add("-MotionBlur");
			}
			if (Get(s, "lx_smooth") == "off")
			{
				list2.Add("-NoSmoothMotion");
			}
			dictionary["LEONIDA_FPS_LINE"] = ((Get(s, "lx_fpsline") == "on") ? "1" : "0");
			dictionary["LEONIDA_PANEL"] = ((Get(s, "lx_stats") == "on") ? "1" : "");
			dictionary["LEONIDA_PIPELINE_WAIT_MS"] = Get(s, "lx_wait");
			if (Get(s, "lx_warm") == "all")
			{
				list2.Add("-PrecompileAll");
			}
			if (card.Name.Length > 0)
			{
				list2.Add("-Adapter " + Q(card.Name));
			}
			string text7 = Settings.StreamlineDir(s);
			if (text7.Length > 0 && File.Exists(Path.Combine(text7, "sl.interposer.dll")))
			{
				list2.Add("-StreamlineDir " + Q(text7));
			}
			if (text7.Length > 0 && File.Exists(Path.Combine(text7, "nvngx_dlss.dll")))
			{
				list2.Add("-DlssDir " + Q(text7));
			}
			if (s.Get("log", "full") == "full")
			{
				list2.Add("-Log");
			}
			dictionary["LEONIDA_AMBIENT"] = s.Get("ambient", "0.8");
			if (s.Get("textures", "auto") == "ondemand")
			{
				dictionary["LEONIDA_LEVELS_ON_DEMAND"] = "1";
			}
			ControlSet controlSet = ControlSet.Load();
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			if (!controlSet.Mouse)
			{
				dictionary["LEONIDA_MOUSE_LOOK"] = "0";
			}
			dictionary["LEONIDA_MOUSE_SENSITIVITY"] = controlSet.Sensitivity.ToString("0.###", invariantCulture);
			dictionary["LEONIDA_MOUSE_DEADZONE"] = controlSet.Deadzone.ToString("0.###", invariantCulture);
			if (controlSet.InvertY)
			{
				dictionary["LEONIDA_MOUSE_INVERT_Y"] = "1";
			}
			dictionary["LEONIDA_UI_CONSOLE"] = text;
			dictionary["LEONIDA_UI_UPSCALER"] = text2;
			dictionary["LEONIDA_UI_QUALITY"] = text3;
			dictionary["LEONIDA_UI_FG"] = text4;
			dictionary["LEONIDA_UI_FPS"] = text6;
			dictionary["LEONIDA_RELAUNCH_FLAG"] = RelaunchFlag;
			string[] array = s.Get("extra", "").Split('\n');
			foreach (string text8 in array)
			{
				string text9 = text8.Trim();
				int num = text9.IndexOf('=');
				if (num <= 0 || text9.StartsWith("#"))
				{
					continue;
				}
				string text10 = text9.Substring(0, num).Trim().ToUpperInvariant();
				string value = text9.Substring(num + 1).Trim();
				if (text10.StartsWith("VICTORY_"))
				{
					text10 = text10.Substring(8);
				}
				if (text10.StartsWith("LEONIDA_"))
				{
					text10 = text10.Substring(8);
				}
				if (!text10.StartsWith("CARD_METER") && !(text10 == "AB"))
				{
					text10 = "LEONIDA_" + text10;
					if (text10 == "LEONIDA_DATA_DIR" || text10 == "LEONIDA_CACHE_DIR")
					{
						env[text10] = value;
					}
					else if (!dictionary.ContainsKey(text10))
					{
						dictionary[text10] = value;
					}
				}
			}
			if (!env.ContainsKey("LEONIDA_CACHE_DIR"))
			{
				env["LEONIDA_CACHE_DIR"] = CacheDir(s);
				Directory.CreateDirectory(env["LEONIDA_CACHE_DIR"]);
			}
			// The saves every engine shares (DataLayout.cs), unless the launcher has a folder of its own set. Over a
			// DATA_DIR line of the extra settings too, as the launcher's own data folder always was.
			string data = s.Get("leonida_data", "");
			env["LEONIDA_DATA_DIR"] = (data.Length > 0) ? data : DataLayout.Saves(s);
			if (env["LEONIDA_CACHE_DIR"].Length == 0)
			{
				env.Remove("LEONIDA_CACHE_DIR");
			}
			List<string> list3 = new List<string>();
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				list3.Add(item.Key + "=" + Q(item.Value));
			}
			if (list3.Count > 0)
			{
				list2.Add("-More @{" + string.Join("; ", list3) + "}");
			}
			string v = Path.Combine(Dir(s), "scripts", "play-nvidia.ps1");
			return "-NoProfile -ExecutionPolicy Bypass -Command \"& " + Q(v).Replace("\"", "\\\"") + " " + string.Join(" ", list2).Replace("\"", "\\\"") + "\"";
		}
	}
}
