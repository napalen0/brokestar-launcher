using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace Foxhound
{
	internal static class Harness
	{
		[STAThread]
		private static void Main(string[] argv)
		{
			Console.OutputEncoding = Encoding.UTF8;
			// Never the player's launcher.ini: every mode works on copies in memory.
			Store.Frozen = true;
			if (argv.Length == 1 && argv[0] == "vodka")
			{
				VodkaChecks.Run();
				return;
			}
			if (argv.Length == 1 && argv[0] == "updater")
			{
				UpdaterChecks.Run();
				return;
			}
			if (argv.Length == 1 && argv[0] == "server-directory")
			{
				ServerDirectoryChecks.Run();
				return;
			}
			if (argv.Length == 1 && argv[0] == "account-origin")
			{
				AccountOriginChecks.Run();
				return;
			}
			Card card = Card.Detect();
			if (argv.Length > 0 && argv[0] == "check")
			{
				Check.Run(card);
				return;
			}
			if (argv.Length > 2 && argv[0] == "update")
			{
				// The launcher's own update against a feed (a JSON like GitHub's), installed into a test folder.
				Store u = Store.Load();
				u.Set("update_feed", argv[1]);
				Console.WriteLine("current " + Updater.CurrentText);
				Updater.Release r = Updater.Check(u);
				if (r == null)
				{
					Console.WriteLine("no newer release");
					return;
				}
				Console.WriteLine("release " + r.Tag + " version " + r.Version + " zip " + r.Url + " sha " + r.Sha256 + " page " + r.Page + " installable " + Updater.Installable(r, argv[2]));
				try
				{
					int last = -1;
					string zip = Updater.Download(r, delegate(int p) { if (p / 25 != last / 25) { last = p; Console.WriteLine("  " + p + "%"); } });
					Updater.Install(zip, argv[2]);
					Console.WriteLine("installed; old files listed: " + File.Exists(Path.Combine(argv[2], ".update-old.txt")));
					Updater.CleanUp(argv[2]);
					Console.WriteLine("cleaned: " + !File.Exists(Path.Combine(argv[2], ".update-old.txt")));
				}
				catch (Exception ex)
				{
					Console.WriteLine("failed: " + ex.Message);
				}
				return;
			}
			if (argv.Length > 0 && argv[0] == "paths")
			{
				// Where each engine keeps its files (DataLayout.cs), and that each has its own settings.
				Store p = Store.Load();
				p.Set("engine", "leonida");
				p.Set("lx_fps", "40");
				Dictionary<string, string> le;
				Leonida.Command(p, card, p.Get("game_exe", ""), "C:\fx", out le);
				Console.WriteLine("leonida cache=" + le["LEONIDA_CACHE_DIR"] + " saves=" + le["LEONIDA_DATA_DIR"]);
				p.Set("engine", "sandbar");
				p.Set("lx_fps", "60");
				Console.WriteLine("sandbar home=" + SandBar.Home(p) + " cache=" + SandBar.CacheDir(p) + " lx_fps=" + p.Get("lx_fps", ""));
				p.Set("engine", "leonida");
				Console.WriteLine("leonida lx_fps=" + p.Get("lx_fps", ""));
				return;
			}
			if (argv.Length > 0 && argv[0] == "fgmatrix")
			{
				string[] array = new string[2] { "leonida", "sandbar" };
				foreach (string text in array)
				{
					string[] array2 = new string[2] { "series-s", "series-x" };
					foreach (string text2 in array2)
					{
						string[] array3 = new string[3] { "dlss", "fsr", "native" };
						foreach (string text3 in array3)
						{
							Store store = Store.Load();
							store.Set("engine", text);
							store.Set("lx_console", text2);
							store.Set("lx_upscaler", text3);
							store.Set("lx_rt", "off");
							List<string> list = Leonida.Unavailable(store, card, "lx_fg");
							string text4 = Leonida.Effective(store, card, "lx_upscaler");
							Leonida.Pick(store, card, "lx_fg", "dlss3");
							Console.WriteLine(text + " " + text2 + " " + text3 + " (as " + text4 + "): fg greyed " + ((list.Count == 7) ? "ALL" : ((list.Count == 0) ? "none" : string.Join(",", list.ToArray()))) + " | pick DLSS 3x -> fg " + Leonida.Effective(store, card, "lx_fg") + ", upscaler " + Leonida.Effective(store, card, "lx_upscaler"));
						}
					}
				}
				return;
			}
			if (argv.Length > 0 && argv[0] == "about")
			{
				string[] array = new string[3] { "leonida", "sandbar", "foxhound" };
				foreach (string text in array)
				{
					Store store2 = Store.Load();
					store2.Set("engine", text);
					string key;
					object obj = MainForm.AboutFor(store2, "C:\r\nope\victory.exe", null, out key);
					Console.WriteLine(text + " -> " + new JavaScriptSerializer().Serialize(obj));
				}
				return;
			}
			if (argv.Length > 0 && argv[0] == "darner")
			{
				// Darner (darner\darner.exe beside this exe): what the launcher would start, nothing written.
				Store sd = Store.Load();
				Console.WriteLine("beside=" + Darner.Beside() + " chosen=" + Darner.Chosen(sd) + " leonida=" + Leonida.Chosen(sd) + " sandbar=" + SandBar.Chosen(sd) + " rules=" + Rules.EngineOf(sd) + " exe=" + Darner.Exe(sd) + " mfg=" + Darner.MfgThere(sd));
				Dictionary<string, string> envd;
				Console.WriteLine(Darner.Arguments(sd, card, sd.Get("game_exe", ""), Path.Combine("C:", "none"), out envd));
				foreach (KeyValuePair<string, string> item in envd)
				{
					Console.WriteLine("  env " + item.Key + "=" + item.Value);
				}
				string kd;
				Console.WriteLine("about " + new JavaScriptSerializer().Serialize(MainForm.AboutFor(sd, "", null, out kd)));
				foreach (string key in new string[] { "lx_upscaler", "lx_quality", "lx_fg", "lx_model" })
				{
					Console.WriteLine("  " + key + " = " + Leonida.Effective(sd, card, key) + " greyed: " + string.Join(",", Leonida.Unavailable(sd, card, key).ToArray()));
				}
				return;
			}
			if (argv.Length > 0 && argv[0] == "sb")
			{
				Store store3 = Store.Load();
				store3.Set("engine", "sandbar");
				Console.WriteLine("chosen=" + SandBar.Chosen(store3) + " exe=" + SandBar.Exe(store3) + " mfg=" + SandBar.MfgThere(store3));
				Dictionary<string, string> env;
				Console.WriteLine(SandBar.Arguments(store3, card, store3.Get("game_exe", ""), Path.Combine("C:", "none"), out env));
				foreach (KeyValuePair<string, string> item in env)
				{
					Console.WriteLine("  env " + item.Key + "=" + item.Value);
				}
				string[] array = new string[3] { "lx_upscaler", "lx_quality", "lx_fg" };
				foreach (string key in array)
				{
					Console.WriteLine("  " + key + " = " + Leonida.Effective(store3, card, key) + " greyed: " + string.Join(",", Leonida.Unavailable(store3, card, key).ToArray()));
				}
				return;
			}
			if (argv.Length > 0)
			{
				Store store4 = Store.Load();
				store4.Set("launcher_language", argv[0]);
				if (argv.Length > 1)
				{
					store4.Set("lx_rt", "on");
					store4.Set("lx_fg", "off");
				}
				File.WriteAllText(Path.Combine("D:\\Claude", "tmp-codex", "options-" + argv[0]) + ".json", JsonDump.Options(store4, card));
				return;
			}
			Console.WriteLine("card=" + card.Name + " nvidia=" + card.Nvidia + " fgNative=" + card.FgNative + " rtx50=" + card.Rtx50 + " unlocker=" + Settings.MfgUnlockerThere() + " fsrFiles=" + Settings.FsrThere());
			string[][] array4 = new string[8][]
			{
				new string[6] { "series-s", "dlss", "quality", "dlss2", "30", "off" },
				new string[6] { "series-s", "dlss", "ultra", "dlss3", "60", "off" },
				new string[6] { "series-s", "dlss", "dlaa", "off", "40", "off" },
				new string[6] { "series-s", "fsr", "ultra", "dlss2", "30", "off" },
				new string[6] { "series-s", "native", "performance", "fsr2", "30", "off" },
				new string[6] { "series-x", "dlss", "balanced", "dlss2", "30", "on" },
				new string[6] { "series-x", "fsr", "quality", "off", "30", "off" },
				new string[6] { "series-x", "native", "dlaa", "off", "30", "off" }
			};
			string[][] array5 = array4;
			foreach (string[] array6 in array5)
			{
				Store store5 = Store.Load();
				store5.Set("lx_console", array6[0]);
				store5.Set("lx_upscaler", array6[1]);
				store5.Set("lx_quality", array6[2]);
				store5.Set("lx_fg", array6[3]);
				store5.Set("lx_fps", array6[4]);
				store5.Set("lx_rt", array6[5]);
				Dictionary<string, string> env2;
				string text5 = Leonida.Command(store5, card, store5.Get("game_exe", ""), "C:\\fx", out env2);
				int num = text5.IndexOf("-Exe");
				text5 = text5.Substring(text5.IndexOf(' ', text5.IndexOf("game_scarlett")) + 1);
				Console.WriteLine("== " + string.Join(" ", array6) + "  mfg=" + Leonida.MfgMultiplier(store5, card) + "  render=" + Leonida.RenderSize(store5, card, Leonida.Effective(store5, card, "lx_quality")));
				Console.WriteLine("   " + text5.Replace("LEONIDA_", ""));
				Console.WriteLine("   fg greyed: " + string.Join(",", Leonida.Unavailable(store5, card, "lx_fg").ToArray()) + " | up greyed: " + string.Join(",", Leonida.Unavailable(store5, card, "lx_upscaler").ToArray()));
			}
		}
	}
}
