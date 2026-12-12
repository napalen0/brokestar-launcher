using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Foxhound
{
	internal partial class MainForm : ScaledForm
	{
		private sealed class WorkerJob : IDisposable
		{
			private struct Limits
			{
				public long ProcessTime;

				public long JobTime;

				public uint Flags;

				public UIntPtr MinSet;

				public UIntPtr MaxSet;

				public uint ActiveProcesses;

				public UIntPtr Affinity;

				public uint Priority;

				public uint Scheduling;
			}

			private struct Extended
			{
				public Limits Basic;

				public ulong Reads;

				public ulong Writes;

				public ulong Other;

				public ulong ReadBytes;

				public ulong WriteBytes;

				public ulong OtherBytes;

				public UIntPtr ProcessMemory;

				public UIntPtr JobMemory;

				public UIntPtr PeakProcessMemory;

				public UIntPtr PeakJobMemory;
			}

			private IntPtr handle;

			[DllImport("kernel32.dll")]
			private static extern IntPtr CreateJobObject(IntPtr attributes, string name);

			[DllImport("kernel32.dll")]
			private static extern bool SetInformationJobObject(IntPtr job, int kind, ref Extended info, int bytes);

			[DllImport("kernel32.dll")]
			private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

			[DllImport("kernel32.dll")]
			private static extern bool CloseHandle(IntPtr handle);

			public WorkerJob(Process p)
			{
				handle = CreateJobObject(IntPtr.Zero, null);
				if (!(handle == IntPtr.Zero))
				{
					Extended info = new Extended
					{
						Basic = 
						{
							Flags = 8192u
						}
					};
					if (!SetInformationJobObject(handle, 9, ref info, Marshal.SizeOf(typeof(Extended))) || !AssignProcessToJobObject(handle, p.Handle))
					{
						Dispose();
					}
				}
			}

			public void Dispose()
			{
				if (handle != IntPtr.Zero)
				{
					CloseHandle(handle);
					handle = IntPtr.Zero;
				}
			}
		}

		private const string LibraryOrigin = "https://library.brokestar.invalid";

		private bool libraryMode = false;

		private readonly Store store = Store.Load();

		private readonly Card card = Card.Detect();

		private readonly string here = Path.GetDirectoryName(Application.ExecutablePath);

		private readonly TextBox gameBox;

		private readonly TextBox streamlineBox;

		private readonly TextBox cacheBox;

		private readonly TextBox extraBox;

		private readonly Label status;

		// The Graphics page's line under its settings: what the latest choice (or the game's F1 menu) moved, and why.
		private string optionNote = "";

		private readonly OptionsPanel panel;

		private readonly System.Windows.Forms.Timer watch = new System.Windows.Forms.Timer();

		private LoadingForm loading;

		// The launcher's own update (Updater.cs): what the page shows of it, null while there is none.
		private Updater.Release updateRelease;

		private Dictionary<string, object> updateInfo;

		private bool updateChecked;

		private MenuForm menu;

		// Multiplayer (Leonida's brokestar-mp): the server the next Play joins, null for single player.
		private string mpServer;

		private string mpName;

		private string mpPassword;

		private Process game;

		private volatile Process tool;

		private volatile bool cancelled;

		private volatile bool skipped;

		private readonly Stopwatch launchTime = new Stopwatch();

		private string preparationSummary = "";

		private bool legacyDiagnostics;

		private StreamWriter log;

		private string logPath = "";

		private IntPtr window = IntPtr.Zero;

		private bool quitting;

		private readonly bool playAtOnce;
		private readonly string connectAtOnce;

		private readonly bool prepareOnly;

		private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 };

		private readonly HashSet<string> languages = new HashSet<string>("en-US ru-RU de-DE fr-FR es-ES es-MX pt-BR pt-PT ja-JP it-IT ko-KR pl-PL zh-CN zh-TW uk-UA tr-TR ar-SA nl-NL hi-IN".Split(' '));

		private static readonly string[] GraphicsKeys = new string[16]
		{
			"engine", "resolution", "dlss", "dlss_preset", "framegen", "raytracing", "display", "fps", "vram", "textures",
			"water", "ambient", "priority", "profile", "log", "build"
		};

		private static readonly Dictionary<string, string> Links = new Dictionary<string, string>
		{
			{ "donationalerts", "https://www.donationalerts.com/r/withoutblunts" },
			{ "telegram", "https://t.me/redsuns_exe" },
			{ "discord", "https://discord.gg/39gawhPvsf" }
		};

		private WebView2 browser;

		private Form advanced;

		private bool libraryReady;

		private bool canSkip;

		private bool cliStarted;

		private string phase = "";

		private string metric = "";

		private int current;

		private int maximum;

		private int[] counters = new int[4];

		private object about;

		private bool leonidaDefaulted;

		// The About page's check for a newer launcher: "", checking, latest, failed (a newer one shows its card).
		private string updateCheckState = "";

		// The engine whose F1 menu was last taken in (Publish).
		private string menuImportedFor;

		private string aboutKey = "";

		private Process leonidaScript;

		private System.Windows.Forms.Timer leonidaWatch;

		private bool leonidaShown;

		private static readonly Regex ShadersLine = new Regex("^\\s*(\\d+) shaders in the cache");

		// Darner's preload: "25000 shaders in the cache, file 812 of 2410 (...)".
		private static readonly Regex ShaderFiles = new Regex("shaders in the cache, file (\\d+) of (\\d+)");

		private static readonly Regex PipelinesOf = new Regex("^\\s*(\\d+) of (\\d+)");

		private static readonly Regex PipelinesKnown = new Regex("^\\s*(\\d+) pipelines known");

		private bool sandbarShown;

		private string Victory
		{
			get
			{
				return Path.Combine(here, Settings.Diag(store) ? "victory-diag.exe" : "victory.exe");
			}
		}

		public MainForm(string[] args)
		{
			for (int i = 0; i < args.Length; i++)
			{
				if (args[i] == "--play")
				{
					playAtOnce = true;
				}
				else if (args[i] == "--connect" && i + 1 < args.Length)
				{
					connectAtOnce = args[++i];
					playAtOnce = true;
				}
				else if (args[i] == "--prepare")
				{
					playAtOnce = true;
					prepareOnly = true;
				}
				else if (args[i] == "--game" && i + 1 < args.Length)
				{
					string text = args[++i];
					string text2 = (File.Exists(text) ? text : (Directory.Exists(text) ? Settings.FindExecutable(text) : null));
					if (text2 != null)
					{
						store.Set("game_exe", Path.GetFullPath(text2));
						store.Save();
					}
				}
			}
			Text = "Foxhound";
			FormBorderStyle = FormBorderStyle.FixedSingle;
			MaximizeBox = false;
			StartPosition = FormStartPosition.CenterScreen;
			BackColor = Theme.Back;
			AutoScaleMode = AutoScaleMode.None;
			Label label = Theme.Label("Foxhound", Theme.Head, Theme.Text);
			label.Location = new Point(28, 18);
			Label label2 = Theme.Label("Runs your own copy of the title. No game files are included.", Theme.Small, Theme.Dim);
			label2.Location = new Point(30, 56);
			int num = 88;
			gameBox = PathRow("Game folder", 28, num, 600, PickGame);
			num += 34;
			streamlineBox = PathRow("Streamline folder", 28, num, 600, PickStreamline);
			num += 34;
			cacheBox = PathRow("Cache folder", 28, num, 600, PickCache);
			num += 42;
			if (!store.Has("resolution") && card.Gb > 0.0 && card.Gb < 11.0)
			{
				store.Set("resolution", "1080");
			}
			if (!store.Has("dlss") && Settings.StreamlineDir(store).Length == 0)
			{
				FindStreamline();
			}
			panel = new OptionsPanel(store, card, false, 600);
			panel.Location = new Point(28, num);
			num += panel.Height + 4;
			Label label3 = Theme.Label("Further switches", Theme.Body, Theme.Text);
			label3.Location = new Point(28, num + 4);
			extraBox = new TextBox();
			extraBox.Multiline = true;
			extraBox.ScrollBars = ScrollBars.Vertical;
			extraBox.BackColor = Theme.Panel;
			extraBox.ForeColor = Theme.Text;
			extraBox.BorderStyle = BorderStyle.FixedSingle;
			extraBox.Font = Scaling.Font("Consolas", 9f);
			extraBox.Location = new Point(158, num);
			extraBox.Size = new Size(470, 50);
			extraBox.Text = store.Get("extra", "").Replace("\n", "\r\n");
			extraBox.Enter += (object param0, EventArgs param1) =>
			{
				panel.Hint.Text = "One NAME=value a line, for example AMBIENT=0.6 (VICTORY_ is put in front). The switches are described in the README and in the code where each is read. They override the lists above.";
			};
			extraBox.Leave += (object param0, EventArgs param1) =>
			{
				store.Set("extra", extraBox.Text.Replace("\r", ""));
				store.Save();
			};
			num += 60;
			status = new Label();
			status.Font = Theme.Small;
			status.ForeColor = Theme.Accent;
			status.Location = new Point(28, num);
			status.Size = new Size(600, 34);
			num += 38;
			Button button = Theme.Button("Play", true);
			button.Location = new Point(28, num);
			button.Size = new Size(200, 40);
			Button button2 = Theme.Button("Controls", false);
			button2.Location = new Point(240, num + 3);
			button2.Width = 104;
			button2.Click += (object param0, EventArgs param1) =>
			{
				using (ControlsForm controlsForm = new ControlsForm(false))
				{
					controlsForm.ShowDialog(this);
				}
			};
			button.Click += (object param0, EventArgs param1) =>
			{
				Play();
			};
			Button button3 = Theme.Button("Desktop shortcut", false);
			button3.Location = new Point(352, num + 3);
			button3.Width = 128;
			button3.Click += (object param0, EventArgs param1) =>
			{
				status.Text = (MakeShortcut() ? "A shortcut to this launcher is on the desktop." : "The shortcut could not be made.");
			};
			Button button4 = Theme.Button("Logs", false);
			button4.Location = new Point(488, num + 3);
			button4.Width = 64;
			button4.Click += (object param0, EventArgs param1) =>
			{
				Directory.CreateDirectory(Store.LogDir);
				Process.Start("explorer.exe", "\"" + Store.LogDir + "\"");
			};
			Button button5 = Theme.Button("Close", false);
			button5.Location = new Point(560, num + 3);
			button5.Width = 68;
			button5.Click += (object param0, EventArgs param1) =>
			{
				Close();
			};
			Button button6 = Theme.Button("Recommended settings", false);
			button6.Location = new Point(452, 22);
			button6.Size = new Size(176, 30);
			button6.Enter += (object param0, EventArgs param1) =>
			{
				panel.Hint.Text = "Checks this PC (graphics card and its memory, monitor resolution and refresh rate, RAM, processor threads, Windows' GPU scheduling) and proposes the settings for the highest frame rate that keeps the picture. Nothing changes before you agree.";
			};
			button6.Click += (object param0, EventArgs param1) =>
			{
				if (Recommended.Ask(this, store, card, false))
				{
					panel.Fill();
					status.Text = "The recommended settings are set.";
				}
			};
			Controls.AddRange(new Control[12]
			{
				label, label2, button6, panel, label3, extraBox, status, button, button2, button3,
				button4, button5
			});
			ClientSize = new Size(656, num + 62);
			AcceptButton = button;
			watch.Interval = 40;
			watch.Tick += (object param0, EventArgs param1) =>
			{
				Watch();
			};
			InitLibrary();
			Shown += (object param0, EventArgs param1) =>
			{
				if (libraryMode)
				{
					LibraryStart();
				}
				else
				{
					FirstStart();
				}
			};
			FormClosing += (object sender, FormClosingEventArgs e) =>
			{
				store.Set("extra", extraBox.Text.Replace("\r", ""));
				store.Save();
				if (game != null && !quitting)
				{
					e.Cancel = true;
					Hide();
				}
			};
			ShowPaths();
			panel.Fill();
		}

		private TextBox PathRow(string label, int x, int y, int w, Action pick)
		{
			Label label2 = Theme.Label(label, Theme.Body, Theme.Text);
			label2.Location = new Point(x, y + 5);
			TextBox textBox = new TextBox();
			textBox.ReadOnly = true;
			textBox.BackColor = Theme.Panel;
			textBox.ForeColor = Theme.Text;
			textBox.BorderStyle = BorderStyle.FixedSingle;
			textBox.Font = Theme.Body;
			textBox.Location = new Point(x + 130, y + 1);
			textBox.Width = w - 130 - 96;
			Button button = Theme.Button("Change...", false);
			button.Location = new Point(x + w - 88, y - 1);
			button.Size = new Size(88, 28);
			button.Click += (object param0, EventArgs param1) =>
			{
				pick();
			};
			Controls.AddRange(new Control[3] { label2, textBox, button });
			return textBox;
		}

		private void ShowPaths()
		{
			string text = store.Get("game_exe", "");
			gameBox.Text = ((text.Length > 0) ? Path.GetDirectoryName(text) : "(not set)");
			string text2 = Settings.StreamlineDir(store);
			streamlineBox.Text = ((text2.Length > 0) ? text2 : "(not set: no DLSS)");
			string text3 = Settings.CacheDir(store);
			cacheBox.Text = ((text3.Length > 0) ? text3 : ("(default: " + Settings.DefaultCacheDir + ")"));
		}

		private void FirstStart()
		{
			if (!File.Exists(Victory))
			{
				status.Text = "victory.exe is not beside this launcher. Keep the files of the release together.";
				return;
			}
			string text = store.Get("game_exe", "");
			if (text.Length == 0 || !File.Exists(text))
			{
				MessageBox.Show(this, "Welcome.\n\nChoose the folder that holds your own copy of the title (the folder with its .exe). It is asked once.", "Brokestar Launcher", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				PickGame();
			}
			if (store.Get("shortcut_made", "0") != "1" && File.Exists(store.Get("game_exe", "")))
			{
				if (MakeShortcut())
				{
					status.Text = "A shortcut to this launcher was put on the desktop.";
				}
				store.Set("shortcut_made", "1");
				store.Save();
			}
			if (!playAtOnce && store.Get("recommended_asked", "0") != "1" && File.Exists(store.Get("game_exe", "")))
			{
				store.Set("recommended_asked", "1");
				store.Save();
				if (Recommended.Ask(this, store, card, true))
				{
					panel.Fill();
					status.Text = "The recommended settings are set.";
				}
			}
			if (playAtOnce && File.Exists(store.Get("game_exe", "")))
			{
				StartRequestedGame();
			}
		}

		private void PickGame()
		{
			while (true)
			{
				bool flag = true;
				using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
				{
					folderBrowserDialog.Description = "The folder that holds your own copy of the title (the folder with its .exe).";
					folderBrowserDialog.ShowNewFolderButton = false;
					string text = store.Get("game_exe", "");
					if (text.Length > 0)
					{
						folderBrowserDialog.SelectedPath = Path.GetDirectoryName(text);
					}
					if (folderBrowserDialog.ShowDialog(this) != DialogResult.OK)
					{
						break;
					}
					string text2 = Settings.FindExecutable(folderBrowserDialog.SelectedPath);
					if (text2 != null)
					{
						store.Set("game_exe", text2);
						store.Save();
						ShowPaths();
						status.Text = "";
						break;
					}
					if (MessageBox.Show(this, "The title's executable was not found in\n" + folderBrowserDialog.SelectedPath + "\n(nor one folder below). Choose another folder?", "Brokestar Launcher", MessageBoxButtons.RetryCancel, MessageBoxIcon.Exclamation) != DialogResult.Retry)
					{
						break;
					}
				}
			}
		}

		private static string InterposerFolder(string folder, int depth)
		{
			try
			{
				if (File.Exists(Path.Combine(folder, "sl.interposer.dll")))
				{
					return folder;
				}
				if (depth == 0)
				{
					return null;
				}
				string[] directories = Directory.GetDirectories(folder);
				foreach (string text in directories)
				{
					string text2 = Path.GetFileName(text).ToLowerInvariant();
					if (!(text2 == "development") && !(text2 == "arm64") && !(text2 == "x86"))
					{
						string text3 = InterposerFolder(text, depth - 1);
						if (text3 != null)
						{
							return text3;
						}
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

		private void FindStreamline()
		{
			string[] array = new string[2]
			{
				Environment.GetEnvironmentVariable("VICTORY_STREAMLINE_DIR"),
				Path.Combine(here, "streamline")
			};
			foreach (string text in array)
			{
				if (!string.IsNullOrEmpty(text) && Directory.Exists(text))
				{
					string text2 = InterposerFolder(text, 3);
					if (text2 != null)
					{
						store.Set("streamline_dir", text2);
						return;
					}
				}
			}
			if (!store.Has("dlss"))
			{
				store.Set("dlss", "off");
			}
		}

		private void PickCache()
		{
			using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
			{
				string key;
				if (LarpInstalled) key = "larp_cache";
				else if (Darner.Chosen(store))
				{
					key = "darner_cache";
				}
				else if (SandBar.Chosen(store))
				{
					key = "sandbar_cache";
				}
				else
				{
					key = (Leonida.Chosen(store) ? "leonida_cache" : "cache_dir");
				}
				string text;
				if (LarpInstalled) text = Path.Combine(here, "larp-cache");
				else if (Darner.Chosen(store))
				{
					text = DataLayout.Cache(store, "darner");
				}
				else if (SandBar.Chosen(store))
				{
					text = DataLayout.Cache(store, "sandbar");
				}
				else
				{
					text = (Leonida.Chosen(store) ? DataLayout.Cache(store, "leonida") : Settings.DefaultCacheDir);
				}
				folderBrowserDialog.Description = "A folder for the engine's caches (translated shaders, pipelines: several GB). They are made again there on the next start (once). The old folder can then be deleted by hand. Choose the default folder (" + text + ") to go back.";
				folderBrowserDialog.ShowNewFolderButton = true;
				if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
				{
					string fullPath = Path.GetFullPath(folderBrowserDialog.SelectedPath);
					bool flag = string.Equals(fullPath.TrimEnd(Path.DirectorySeparatorChar), text.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
					store.Set(key, flag ? "" : fullPath);
					store.Save();
					ShowPaths();
				}
			}
		}

		private void PickStreamline()
		{
			using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
			{
				folderBrowserDialog.Description = "The folder of NVIDIA's Streamline SDK (the one you downloaded from NVIDIA and unpacked; its bin\\x64 holds sl.interposer.dll).";
				folderBrowserDialog.ShowNewFolderButton = false;
				if (folderBrowserDialog.ShowDialog(this) != DialogResult.OK)
				{
					return;
				}
				string text = InterposerFolder(folderBrowserDialog.SelectedPath, 3);
				if (text == null)
				{
					MessageBox.Show(this, "No sl.interposer.dll in that folder or below it.", "Brokestar Launcher", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
					return;
				}
				store.Set("streamline_dir", text);
				if (store.Get("dlss", "off") == "off")
				{
					store.Set("dlss", "balanced");
				}
				store.Save();
				ShowPaths();
				panel.Fill();
			}
		}

		private bool MakeShortcut()
		{
			try
			{
				string pszFileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Brokestar.lnk");
				IShellLinkW shellLinkW = (IShellLinkW)new ShellLinkObject();
				shellLinkW.SetPath(Application.ExecutablePath);
				shellLinkW.SetWorkingDirectory(here);
				shellLinkW.SetDescription("Brokestar Launcher");
				((IPersistFile)shellLinkW).Save(pszFileName, false);
				return true;
			}
			catch (Exception)
			{
				return false;
			}
		}

		private void Play()
		{
			if (game != null || loading != null)
			{
				return;
			}
			store.Set("extra", extraBox.Text.Replace("\r", ""));
			store.Save();
			if (LarpInstalled || Leonida.Chosen(store) || SandBar.Chosen(store) || Darner.Chosen(store))
			{
				string text = store.Get("game_exe", "");
				if (text.Length == 0 || !File.Exists(text))
				{
					PickGame();
					text = store.Get("game_exe", "");
					if (text.Length == 0 || !File.Exists(text))
					{
						return;
					}
				}
				if (LarpInstalled)
				{
					PlayLarp(text);
				}
				else if (Darner.Chosen(store))
				{
					PlaySandBar(text, true);
				}
				else if (SandBar.Chosen(store))
				{
					PlaySandBar(text, false);
				}
				else
				{
					PlayLeonida(text);
				}
				return;
			}
			if (!File.Exists(Victory))
			{
				status.Text = "victory.exe is not beside this launcher.";
				return;
			}
			string exe = store.Get("game_exe", "");
			if (exe.Length == 0 || !File.Exists(exe))
			{
				PickGame();
				exe = store.Get("game_exe", "");
				if (exe.Length == 0 || !File.Exists(exe))
				{
					return;
				}
			}
			string text2 = MemoryCheck.Warning();
			if (text2 != null && MessageBox.Show(this, text2, "Brokestar Launcher", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
			{
				return;
			}
			bool fetchD3d12 = D3d12Check.Missing(here);
			if (fetchD3d12 && MessageBox.Show(this, "This is Windows 10. Its own Direct3D 12 refuses the root signatures the game's translated shaders need, and the game would stop at the start.\n\nMicrosoft's newer runtime (the D3D12 Agility SDK, D3D12Core.dll) takes them. Download it now from nuget.org (about 20 MB, once)?\n\nIt goes into the D3D12 folder beside victory.exe and is kept only when Microsoft signed it. It is Microsoft's, under Microsoft's licence (saved beside it).", "Brokestar Launcher", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
			{
				status.Text = "On Windows 10 the game needs Microsoft's Direct3D 12 runtime beside victory.exe.";
				return;
			}
			Dictionary<string, string> env = Settings.Environment_(store, card);
			env["VICTORY_GAME_DIR"] = Path.GetDirectoryName(exe);
			string value;
			if (env.ContainsKey("VICTORY_MFG_UNLOCKER") && env.TryGetValue("VICTORY_FRAMEGEN_FRAMES", out value))
			{
				try
				{
					Settings.PinMfgUnlocker(Path.GetDirectoryName(Victory), int.Parse(value));
				}
				catch (Exception ex)
				{
					status.Text = "Could not set the MFG Unlocker's multiplier: " + ex.Message;
				}
			}
			string console = (Settings.SeriesS(store) ? "series-s" : "series-x");
			cancelled = false;
			skipped = false;
			launchTime.Restart();
			loading = new LoadingForm();
			loading.Skipped += () =>
			{
				if (tool != null)
				{
					skipped = true;
					KillPreparing(tool);
				}
			};
			loading.Cancelled += () =>
			{
				cancelled = true;
				KillPreparing(tool);
				KillPreparing(game);
			};
			if (libraryMode)
			{
				LibraryStage("Checking shader cache", "", -1, 0);
			}
			else
			{
				loading.Show();
				Hide();
			}
			Thread thread = new Thread(() =>
			{
				Prepare(exe, console, env, fetchD3d12);
			});
			thread.IsBackground = true;
			thread.Start();
		}

		private void Ui(Action a)
		{
			try
			{
				if (IsHandleCreated)
				{
					BeginInvoke(a);
				}
			}
			catch (InvalidOperationException)
			{
			}
		}

		private void Stage(string stage, string detail, int done, int total)
		{
			Ui(() =>
			{
				if (loading != null)
				{
					loading.Show_(stage, detail, done, total);
					LibraryStage(stage, detail, done, total);
				}
			});
		}

		private void Prepare(string exe, string console, Dictionary<string, string> env, bool fetchD3d12)
		{
			try
			{
				Directory.CreateDirectory(Store.LogDir);
				if (fetchD3d12)
				{
					Stage("Fetching Microsoft's Direct3D 12 runtime", "Windows 10 needs it: about 20 MB from nuget.org, once.", -1, 0);
					int num = RunTool("get-d3d12", env, Path.Combine(Store.LogDir, "get-d3d12.log"), (string line) =>
					{
					});
					if (cancelled)
					{
						Ui(() =>
						{
							BackToLauncher("Cancelled.");
						});
						return;
					}
					if (num != 0 || D3d12Check.Missing(here))
					{
						Ui(() =>
						{
							BackToLauncher("Microsoft's Direct3D 12 runtime could not be fetched (see get-d3d12.log under Logs).");
						});
						return;
					}
				}
				Dictionary<string, string> dictionary = new Dictionary<string, string>(env, StringComparer.OrdinalIgnoreCase);
				if (!card.Amd)
				{
					dictionary["VICTORY_HOST_WAVE"] = "32";
				}
				string prepLog = Path.Combine(Store.LogDir, "prepare-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".log");
				string[] files = Directory.GetFiles(Store.LogDir, "prepare-*.log");
				Array.Sort(files, StringComparer.Ordinal);
				for (int num2 = 0; num2 < files.Length - 7; num2++)
				{
					try
					{
						File.Delete(files[num2]);
					}
					catch (IOException)
					{
					}
				}
				int unsupported = 0;
				int refused = 0;
				int crashed = 0;
				int quarantined = 0;
				legacyDiagnostics = false;
				if (Settings.Diag(store))
				{
					bool incremental = false;
					int num3 = RunTool("shaders --help", dictionary, prepLog, (string line) =>
					{
						if (line.Contains("--incremental"))
						{
							incremental = true;
						}
					});
					if (cancelled)
					{
						Ui(() =>
						{
							BackToLauncher("Cancelled.");
						});
						return;
					}
					if (num3 != 0)
					{
						throw new IOException("Could not check the diagnostic build. See " + Path.GetFileName(prepLog));
					}
					legacyDiagnostics = !incremental;
				}
				Stage("Checking shader cache", "Inspecting game files and cached translations.", -1, 0);
				string text = (legacyDiagnostics ? "shaders " : "shaders --incremental ");
				int num4 = RunTool(text + "\"" + Path.GetDirectoryName(exe) + "\"", dictionary, prepLog, (string line) =>
				{
					string[] array = line.Split(' ');
					int result;
					int result2;
					if (array.Length == 3 && array[0] == "ready-files" && int.TryParse(array[1], out result) && int.TryParse(array[2], out result2))
					{
						Stage("Checking game files", string.Format("{0:N0} of {1:N0} files", result, result2), result, result2);
					}
					int result3;
					if (array.Length == 4 && array[0] == "ready-shaders" && int.TryParse(array[1], out result) && int.TryParse(array[2], out result2) && int.TryParse(array[3], out result3))
					{
						unsupported = result3;
						LibraryMetrics("shaders", result, result2, result3, 0);
						Stage("Preparing shaders", string.Format("{0:N0} cached   {1:N0} translated   {2:N0} unsupported", result, result2, result3), -1, 0);
					}
				});
				if (cancelled)
				{
					Ui(() =>
					{
						BackToLauncher("Cancelled.");
					});
					return;
				}
				if (num4 != 0)
				{
					Ui(() =>
					{
						BackToLauncher("Shader preparation failed. See " + Path.GetFileName(prepLog));
					});
					return;
				}
				Stage("Preparing pipelines", "Checking the driver cache.", -1, 0);
				bool first = true;
				int processed = 0;
				int requested = 0;
				int unavailable = 0;
				int carried = 0;
				int prior = 0;
				string arguments = ((prepareOnly || Settings.Diag(store)) ? "warm" : "warm --resume-legacy");
				int num5 = RunTool(arguments, dictionary, prepLog, (string line) =>
				{
					string[] array = line.Split(' ');
					int result;
					int result2;
					if (array.Length == 4 && array[0] == "ready-queue" && int.TryParse(array[1], out result) && int.TryParse(array[2], out carried) && int.TryParse(array[3], out result2))
					{
						prior = result - result2;
					}
					int result3;
					int result4;
					int result5;
					int result6;
					if (array.Length == 5 && array[0] == "ready-pipelines" && int.TryParse(array[1], out result3) && int.TryParse(array[2], out result4) && int.TryParse(array[3], out result5) && int.TryParse(array[4], out result6))
					{
						processed = result3;
						requested = result4;
						string detail;
						if (first)
						{
							first = false;
							quarantined = result6;
							detail = string.Format("{0:N0} previously prepared   {1:N0} to process   {2:N0} quarantined", result5, result4, result6);
						}
						else
						{
							unavailable = result6;
							detail = string.Format("{0:N0} of {1:N0} processed   {2:N0} ready this run   {3:N0} unavailable this run", result3, result4, result5, result6);
						}
						if (carried > 0)
						{
							detail = string.Format("{0:N0} legacy attempts carried over. {1:N0} of {2:N0} remaining processed. {3:N0} unavailable this run.", carried, result3, result4, unavailable);
						}
						LibraryMetrics("pipelines", carried, result3, result4, unavailable);
						int num6 = prior + result4;
						Stage("Preparing pipelines", detail, (num6 == 0) ? 1 : (prior + result3), Math.Max(num6, 1));
					}
					if (array.Length == 4 && array[0] == "ready-pipeline-result")
					{
						int.TryParse(array[2], out refused);
						int.TryParse(array[3], out crashed);
					}
				});
				Ui(() =>
				{
					if (loading != null)
					{
						loading.CanSkip(false);
						LibrarySkip(false);
					}
				});
				if (cancelled)
				{
					Ui(() =>
					{
						BackToLauncher("Cancelled.");
					});
					return;
				}
				if (num5 != 0 && !skipped)
				{
					Ui(() =>
					{
						BackToLauncher("Pipeline preparation failed. See " + Path.GetFileName(prepLog));
					});
					return;
				}
				preparationSummary = string.Format("{0:N0} unsupported shaders; pipelines: {1:N0} refused, {2:N0} interrupted, {3:N0} previously quarantined.", unsupported, refused, crashed, quarantined);
				if (skipped)
				{
					preparationSummary = string.Format("Pipeline preparation skipped. Last progress: {0:N0} of {1:N0} processed, {2:N0} unavailable. {3:N0} unsupported shaders.", processed, requested, unavailable, unsupported);
				}
				if (carried > 0)
				{
					preparationSummary += string.Format(" {0:N0} legacy attempts carried over.", carried);
				}
				if (legacyDiagnostics)
				{
					preparationSummary = (skipped ? "Diagnostic pipeline preparation skipped." : "Diagnostic preparation completed. See the preparation log for details.");
				}
				File.AppendAllText(prepLog, preparationSummary + Environment.NewLine);
				if (prepareOnly)
				{
					Ui(() =>
					{
						if (loading != null)
						{
							loading.Close();
							loading = null;
						}
						Application.Exit();
					});
				}
				else
				{
					Stage("Starting the game", preparationSummary, -1, 0);
					Ui(() =>
					{
						Start(exe, console, env);
					});
				}
			}
			catch (Exception ex2)
			{
				string text2 = ex2.Message;
				Ui(() =>
				{
					BackToLauncher("Could not prepare: " + text2);
				});
			}
		}

		private static ProcessStartInfo Info(string exe, string arguments, string folder, Dictionary<string, string> env)
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(exe, arguments);
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			processStartInfo.RedirectStandardOutput = true;
			processStartInfo.RedirectStandardError = true;
			processStartInfo.StandardOutputEncoding = Encoding.UTF8;
			processStartInfo.StandardErrorEncoding = Encoding.UTF8;
			processStartInfo.WorkingDirectory = folder;
			List<string> list = new List<string>();
			foreach (DictionaryEntry environmentVariable in processStartInfo.EnvironmentVariables)
			{
				if (environmentVariable.Key.ToString().StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase))
				{
					list.Add(environmentVariable.Key.ToString());
				}
			}
			foreach (string item in list)
			{
				processStartInfo.EnvironmentVariables.Remove(item);
			}
			foreach (KeyValuePair<string, string> item2 in env)
			{
				processStartInfo.EnvironmentVariables[item2.Key] = item2.Value;
			}
			return processStartInfo;
		}

		private int RunTool(string arguments, Dictionary<string, string> env, string logFile, Action<string> line)
		{
			object gate = new object();
			StreamWriter w = new StreamWriter(logFile, true, new UTF8Encoding(false));
			try
			{
				Process p = new Process();
				try
				{
					w.AutoFlush = true;
					p.StartInfo = Info(Victory, arguments, here, env);
					DataReceivedEventHandler value = (object sender, DataReceivedEventArgs e) =>
					{
						if (e.Data != null)
						{
							lock (gate)
							{
								w.WriteLine(e.Data);
							}
							line(e.Data);
						}
					};
					p.OutputDataReceived += value;
					p.ErrorDataReceived += value;
					bool lockTaken = false;
					object obj = default(object);
					try
					{
						Monitor.Enter(obj = gate, ref lockTaken);
						w.WriteLine("{0:o} +{1:0.0}s > victory.exe {2}", DateTime.Now, launchTime.Elapsed.TotalSeconds, arguments);
					}
					finally
					{
						if (lockTaken)
						{
							Monitor.Exit(obj);
						}
					}
					p.Start();
					using (WorkerJob workerJob = new WorkerJob(p))
					{
						tool = p;
						try
						{
							if (arguments == "warm" || arguments == "warm --resume-legacy")
							{
								Ui(() =>
								{
									if (loading != null && tool == p)
									{
										loading.CanSkip(true);
										LibrarySkip(true);
									}
								});
							}
							p.BeginOutputReadLine();
							p.BeginErrorReadLine();
							if (cancelled)
							{
								KillPreparing(p);
							}
							while (!p.WaitForExit(60000))
							{
							}
							workerJob.Dispose();
							p.WaitForExit();
							bool lockTaken2 = false;
							try
							{
								Monitor.Enter(obj = gate, ref lockTaken2);
								w.WriteLine("{0:o} +{1:0.0}s exit {2}", DateTime.Now, launchTime.Elapsed.TotalSeconds, p.ExitCode);
							}
							finally
							{
								if (lockTaken2)
								{
									Monitor.Exit(obj);
								}
							}
							return p.ExitCode;
						}
						finally
						{
							tool = null;
						}
					}
				}
				finally
				{
					if (p != null)
					{
						((IDisposable)p).Dispose();
					}
				}
			}
			finally
			{
				if (w != null)
				{
					((IDisposable)w).Dispose();
				}
			}
		}

		private static void KillPreparing(Process p)
		{
			try
			{
				if (p != null && !p.HasExited)
				{
					p.Kill();
				}
			}
			catch (InvalidOperationException)
			{
			}
			catch (Win32Exception)
			{
			}
		}

		private static void EndProcess(Process p)
		{
			if (p == null)
			{
				return;
			}
			try
			{
				if (!p.HasExited)
				{
					p.Kill();
					p.WaitForExit(5000);
				}
			}
			catch (Exception)
			{
			}
		}

		private void Start(string exe, string console, Dictionary<string, string> env)
		{
			if (cancelled)
			{
				BackToLauncher("Cancelled.");
				return;
			}
			try
			{
				string[] files = Directory.GetFiles(Store.LogDir, "foxhound-*.log");
				Array.Sort(files, StringComparer.Ordinal);
				for (int i = 0; i < files.Length - 7; i++)
				{
					try
					{
						File.Delete(files[i]);
					}
					catch (IOException)
					{
					}
				}
				try
				{
					File.Delete(Path.Combine(Settings.CaptureDir, "go"));
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
				logPath = Path.Combine(Store.LogDir, "foxhound-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
				log = new StreamWriter(logPath, false, new UTF8Encoding(false));
				log.AutoFlush = true;
				List<string> list = new List<string>();
				foreach (KeyValuePair<string, string> item in env)
				{
					if (item.Key != "VICTORY_GAME_DIR")
					{
						list.Add(item.Key + "=" + item.Value);
					}
				}
				list.Sort(StringComparer.Ordinal);
				log.WriteLine("# launcher " + Application.ProductVersion + "; card: " + card.Name + string.Format(" {0:0.#} GB", card.Gb) + "; console=" + console + "; display=" + store.Get("display", "fullscreen") + "; switches: " + string.Join(" ", list.ToArray()));
				Process p2 = new Process();
				env["VICTORY_LAUNCHER_READY"] = "1";
				p2.StartInfo = Info(Victory, "run \"" + exe + "\" --console " + console + " --execute", here, env);
				StreamWriter w = log;
				w.WriteLine("# preparation +{0:0.0}s {1}", launchTime.Elapsed.TotalSeconds, preparationSummary);
				DataReceivedEventHandler value = (object sender, DataReceivedEventArgs e) =>
				{
					if (e.Data == null)
					{
						return;
					}
					StreamWriter obj = default(StreamWriter);
					if (e.Data.StartsWith("victory-ready ", StringComparison.Ordinal))
					{
						bool lockTaken = false;
						try
						{
							Monitor.Enter(obj = w, ref lockTaken);
							try
							{
								w.WriteLine("# +{0:0.0}s {1}", launchTime.Elapsed.TotalSeconds, e.Data);
							}
							catch (ObjectDisposedException)
							{
							}
						}
						finally
						{
							if (lockTaken)
							{
								Monitor.Exit(obj);
							}
						}
						if (e.Data.StartsWith("victory-ready present ", StringComparison.Ordinal))
						{
							Ui(() =>
							{
								if (game == p2 && loading != null)
								{
									loading.Close();
									loading = null;
									if (libraryMode)
									{
										Hide();
									}
								}
							});
						}
					}
					if (e.Data.StartsWith("victory-key ", StringComparison.Ordinal))
					{
						string key = e.Data.Substring(12).Trim();
						Ui(() =>
						{
							GameKey(key);
						});
					}
					bool lockTaken2 = false;
					try
					{
						Monitor.Enter(obj = w, ref lockTaken2);
						try
						{
							w.WriteLine(e.Data);
						}
						catch (ObjectDisposedException)
						{
						}
					}
					finally
					{
						if (lockTaken2)
						{
							Monitor.Exit(obj);
						}
					}
				};
				p2.OutputDataReceived += value;
				p2.ErrorDataReceived += value;
				p2.Start();
				p2.BeginOutputReadLine();
				p2.BeginErrorReadLine();
				game = p2;
				SetPriority();
				window = IntPtr.Zero;
				watch.Start();
			}
			catch (Exception ex4)
			{
				BackToLauncher("The title could not be started: " + ex4.Message);
			}
		}

		private void BackToLauncher(string text)
		{
			if (gamePage != null) gamePage.Dispose();
			watch.Stop();
			if (loading != null)
			{
				loading.Close();
				loading = null;
			}
			if (menu != null)
			{
				menu.Close();
				menu = null;
			}
			if (game != null)
			{
				try
				{
					game.Dispose();
				}
				catch (Exception)
				{
				}
				game = null;
			}
			if (log != null)
			{
				lock (log)
				{
					log.Dispose();
				}
				log = null;
			}
			window = IntPtr.Zero;
			status.Text = text;
			LibraryEnded();
			panel.Fill();
			Show();
			Activate();
		}

		private string LastError()
		{
			try
			{
				if (game != null)
				{
					game.WaitForExit();
				}
				string text = "";
				using (FileStream stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
				{
					using (StreamReader streamReader = new StreamReader(stream))
					{
						string text2;
						while ((text2 = streamReader.ReadLine()) != null)
						{
							if (text2.StartsWith("Error: ", StringComparison.Ordinal))
							{
								text = text2.Substring(7);
							}
						}
					}
				}
				return (text.Length > 0) ? ("\n\n" + text + "\n\n") : "";
			}
			catch (Exception)
			{
				return "";
			}
		}

		private void Watch()
		{
			if (game == null)
			{
				return;
			}
			if (game.HasExited)
			{
				int num = 0;
				try
				{
					num = game.ExitCode;
				}
				catch (InvalidOperationException)
				{
				}
				if (quitting)
				{
					Application.Exit();
					return;
				}
				BackToLauncher((window == IntPtr.Zero) ? ("The title ended before its window appeared (code " + num + ")." + LastError() + " The rest is at the end of the newest log (Logs).") : ("The title ended (code " + num + "). Log: " + Path.GetFileName(logPath)));
			}
			else
			{
				if (!(window == IntPtr.Zero))
				{
					return;
				}
				game.Refresh();
				IntPtr mainWindowHandle = game.MainWindowHandle;
				if (mainWindowHandle == IntPtr.Zero)
				{
					return;
				}
				window = mainWindowHandle;
				if (log != null)
				{
					lock (log)
					{
						log.WriteLine("# +{0:0.0}s game window", launchTime.Elapsed.TotalSeconds);
					}
				}
				if (legacyDiagnostics && loading != null)
				{
					loading.Close();
					loading = null;
					if (libraryMode)
					{
						Hide();
					}
				}
				else if (loading != null)
				{
					Stage("Waiting for the first frame", preparationSummary, -1, 0);
				}
			}
		}

		private void GameKey(string key)
		{
			if (game == null)
			{
				return;
			}
			if (key == "F1")
			{
				if (menu != null && menu.Visible)
				{
					CloseMenu();
				}
				else
				{
					OpenMenu();
				}
			}
			else if (key == "F2" && Settings.Diag(store))
			{
				try
				{
					Directory.CreateDirectory(Settings.CaptureDir);
					File.WriteAllText(Path.Combine(Settings.CaptureDir, "go"), "go");
					File.AppendAllText(Path.Combine(Settings.CaptureDir, "notes.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " F2, log " + Path.GetFileName(logPath) + "\r\n");
				}
				catch (IOException)
				{
				}
			}
		}

		private void SetPriority()
		{
			if (game == null)
			{
				return;
			}
			try
			{
				string text = store.Get("priority", "normal");
				Process process = game;
				ProcessPriorityClass priorityClass;
				if (text == "high")
				{
					priorityClass = ProcessPriorityClass.High;
				}
				else
				{
					priorityClass = ((text == "above") ? ProcessPriorityClass.AboveNormal : ProcessPriorityClass.Normal);
				}
				process.PriorityClass = priorityClass;
			}
			catch (Exception)
			{
			}
		}

		private void OpenMenu()
		{
			if (menu == null)
			{
				menu = new MenuForm(store, card);
				menu.Back += CloseMenu;
				menu.Changed += (Opt o) =>
				{
					if (o.Key == "priority")
					{
						SetPriority();
					}
				};
				menu.Restart += () =>
				{
					RestartGame();
				};
				menu.Quit += () =>
				{
					quitting = true;
					EndGame();
				};
			}
			menu.Refill();
			PlaceMenu();
			menu.Show();
			menu.Activate();
		}

		private void PlaceMenu()
		{
			Rectangle rectangle = ((window != IntPtr.Zero) ? Screen.FromHandle(window).Bounds : Screen.PrimaryScreen.Bounds);
			menu.Location = new Point(rectangle.Left + (rectangle.Width - menu.Width) / 2, rectangle.Top + (rectangle.Height - menu.Height) / 2);
		}

		private void CloseMenu()
		{
			if (menu != null)
			{
				menu.Hide();
			}
			if (window != IntPtr.Zero)
			{
				Native.SetForegroundWindow(window);
			}
		}

		private void EndGame()
		{
			if (menu != null)
			{
				menu.Hide();
			}
			Process process = game;
			if (process == null)
			{
				return;
			}
			try
			{
				if (!process.HasExited)
				{
					process.CloseMainWindow();
					if (!process.WaitForExit(2500))
					{
						EndProcess(process);
					}
					process.WaitForExit(5000);
				}
			}
			catch (Exception)
			{
			}
		}

		private void RestartGame()
		{
			EndGame();
			BackToLauncher("");
			Play();
		}

		private void InitLibrary()
		{
			libraryMode = true;
			advanced = new Form
			{
				Text = "Brokestar Launcher | Engine settings",
				BackColor = Theme.Back,
				ClientSize = ClientSize,
				AutoScroll = true,
				StartPosition = FormStartPosition.CenterParent
			};
			Control[] array = new Control[Controls.Count];
			Controls.CopyTo(array, 0);
			advanced.Controls.AddRange(array);
			Control[] array2 = array;
			foreach (Control control in array2)
			{
				if (control.Text == "Foxhound")
				{
					control.Text = "Engine settings";
				}
				if (control.Text == "Play" || control.Text == "Close" || control.Text == "Desktop shortcut")
				{
					control.Visible = false;
				}
			}
			Controls.Clear();
			AcceptButton = null;
			Text = "Brokestar Launcher";
			try
			{
				Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
			}
			catch (Exception)
			{
			}
			FormBorderStyle = FormBorderStyle.None;
			MaximizeBox = true;
			AutoScroll = false;
			Rectangle workingArea = Screen.FromControl(this).WorkingArea;
			MinimumSize = new Size(Math.Min(820, workingArea.Width), Math.Min(480, workingArea.Height));
			ClientSize = new Size(Math.Min(1380, workingArea.Width), Math.Min(790, workingArea.Height));
			browser = new WebView2
			{
				Dock = DockStyle.Fill,
				DefaultBackgroundColor = Color.FromArgb(12, 12, 12)
			};
			Controls.Add(browser);
			status.TextChanged += (object param0, EventArgs param1) =>
			{
				Publish();
			};
			FormClosing += (object sender, FormClosingEventArgs e) =>
			{
				if (loading != null && game == null)
				{
					cancelled = true;
					KillPreparing(tool);
				}
			};
			FormClosed += (object param0, FormClosedEventArgs param1) =>
			{
				advanced.Dispose();
				KillEngineTools();
			};
			KillEngineTools();
		}

		private void LibraryStart()
		{
			OpenLibrary();
		}

		private async void OpenLibrary()
		{
			try
			{
				CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Store.Dir, "library-webview"));
				await browser.EnsureCoreWebView2Async(env);
				CoreWebView2 core = browser.CoreWebView2;
				core.Settings.AreDefaultContextMenusEnabled = false;
				core.Settings.IsZoomControlEnabled = false;
				core.Settings.IsStatusBarEnabled = false;
				core.Settings.IsSwipeNavigationEnabled = false;
				core.Settings.IsNonClientRegionSupportEnabled = true;
				core.SetVirtualHostNameToFolderMapping(new Uri("https://library.brokestar.invalid").Host, Path.Combine(here, "library"), CoreWebView2HostResourceAccessKind.DenyCors);
				core.NavigationStarting += (object s, CoreWebView2NavigationStartingEventArgs e) =>
				{
					// The library, and its account pages (Account.cs).
					if (e.Uri != "https://library.brokestar.invalid/index.html" && !IsAccountPage(e.Uri))
					{
						e.Cancel = true;
					}
				};
				core.NewWindowRequested += (object s, CoreWebView2NewWindowRequestedEventArgs e) =>
				{
					e.Handled = true;
				};
				core.WebMessageReceived += (object s, CoreWebView2WebMessageReceivedEventArgs e) =>
				{
					if (e.Source == "https://library.brokestar.invalid/index.html")
					{
						string message = e.TryGetWebMessageAsString();
						if (message.StartsWith("acct-open:", StringComparison.Ordinal))
						{
							AccountMessage(message);
						}
						else
						{
							Dispatch(message);
						}
					}
					else if (IsAccountPage(e.Source))
					{
						AccountMessage(e.TryGetWebMessageAsString());
					}
				};
				core.Navigate("https://library.brokestar.invalid/index.html");
			}
			catch (Exception ex)
			{
				MessageBox.Show(this, "Could not open the launcher library.\n" + ex.Message, Text);
				Close();
			}
		}

		private void Dispatch(string action)
		{
			if (action.StartsWith("language:"))
			{
				string text = action.Substring(9);
				if (languages.Contains(text))
				{
					store.Set("launcher_language", text);
					store.Save();
					// LARP's menu follows the launcher's language at once (the game's own at its next start).
					if (LarpInstalled && loading == null && game == null)
					{
						try { Larp.Set(store, here, "language", Larp.MenuLanguage(text)); } catch (Exception) { }
					}
				}
			}
			else if (action.StartsWith("option:") && LarpInstalled)
			{
				string[] array = action.Split(new char[] { ':' }, 3);
				if (array.Length == 3 && loading == null && game == null)
				{
					try
					{
						Larp.Set(store, here, array[1], array[2]);
						optionNote = null;
					}
					catch (Exception ex) { status.Text = "LARP settings: " + ex.Message; }
				}
			}
			else if (action.StartsWith("option:") && ((loading == null && game == null) || Darner.Chosen(store)))
			{
				string[] array = action.Split(':');
				if (array.Length == 3 && array[1].StartsWith("lx_", StringComparison.Ordinal))
				{
					// What the choice moved elsewhere, and why (the build's rules), under the settings.
					bool darner = Darner.Chosen(store);
					if (darner) Darner.Import(store);
					List<string> moved = Leonida.Pick(store, card, array[1], array[2]);
					if (darner && Leonida.Get(store, array[1]) == array[2])
					{
						try { Darner.Write(store, card, array[1]); }
						catch (IOException ex) { status.Text = ex.Message; }
					}
					optionNote = string.Join("\n", moved.ToArray());
				}
				else if (array.Length == 3 && (Array.IndexOf(GraphicsKeys, array[1]) >= 0 || Array.IndexOf(Leonida.Keys, array[1]) >= 0))
				{
					panel.PickValue(array[1], array[2]);
				}
			}
			else if (action.StartsWith("mp:"))
			{
				Multiplayer(action);
			}
			else if (action.StartsWith("extra:"))
			{
				string text2 = Uri.UnescapeDataString(action.Substring(6)).Replace("\r", "");
				extraBox.Text = text2.Replace("\n", "\r\n");
				store.Set("extra", text2);
				store.Save();
			}
			else if (action.StartsWith("ctl:larp:"))
			{
				try { LarpControls.Handle(here, action.Split(new char[] { ':' }, 5)); }
				catch (Exception ex) { status.Text = "controls.ini: " + ex.Message; }
			}
			else if (action.StartsWith("ctl:"))
			{
				string[] array2 = action.Split(':');
				ControlSet controlSet = ControlSet.Load();
				CultureInfo invariantCulture = CultureInfo.InvariantCulture;
				NumberStyles style = NumberStyles.Float;
				int result;
				int result2;
				double result3;
				if (array2[1] == "key" && array2.Length == 4 && int.TryParse(array2[2], out result) && int.TryParse(array2[3], out result2) && result >= 0 && result < controlSet.Keys.Length)
				{
					controlSet.Keys[result] = result2 & 0xFF;
				}
				else if (array2[1] == "mouse" && array2.Length == 3)
				{
					controlSet.Mouse = array2[2] == "1";
				}
				else if (array2[1] == "invert" && array2.Length == 3)
				{
					controlSet.InvertY = array2[2] == "1";
				}
				else if (array2[1] == "sens" && array2.Length == 3 && double.TryParse(array2[2], style, invariantCulture, out result3))
				{
					controlSet.Sensitivity = Math.Max(0.1, Math.Min(5.0, result3));
				}
				else if (array2[1] == "dead" && array2.Length == 3 && double.TryParse(array2[2], style, invariantCulture, out result3))
				{
					controlSet.Deadzone = Math.Max(0.0, Math.Min(0.6, result3));
				}
				else if (array2[1] == "reset")
				{
					controlSet.Reset();
				}
				controlSet.Save();
			}
			else
			{
				if (action.StartsWith("link:"))
				{
					string value;
					if (Links.TryGetValue(action.Substring(5), out value))
					{
						ProcessStartInfo processStartInfo = new ProcessStartInfo(value);
						processStartInfo.UseShellExecute = true;
						Process.Start(processStartInfo);
					}
					return;
				}
				switch (action)
				{
				case "ready":
					libraryReady = true;
					if (!updateChecked)
					{
						// At the start, then every 15 minutes while the launcher is open (GitHub allows 60 an hour).
						updateChecked = true;
						CheckUpdate();
						System.Windows.Forms.Timer updateTimer = new System.Windows.Forms.Timer();
						updateTimer.Interval = 900000;
						updateTimer.Tick += delegate
						{
							CheckUpdate();
						};
						updateTimer.Start();
					}
					break;
				case "update:check":
					updateCheckState = "checking";
					CheckUpdate(true);
					break;
				case "update:install":
					InstallUpdate();
					return;
				case "update:later":
					if (updateRelease != null)
					{
						store.Set("update_skipped", updateRelease.Tag);
						store.Save();
					}
					updateInfo = null;
					Publish();
					return;
				case "update:page":
					if (updateRelease != null && updateRelease.Page.Length > 0)
					{
						Process.Start(new ProcessStartInfo(updateRelease.Page) { UseShellExecute = true });
					}
					return;
				case "min":
					WindowState = FormWindowState.Minimized;
					return;
				case "max":
					WindowState = ((WindowState != FormWindowState.Maximized) ? FormWindowState.Maximized : FormWindowState.Normal);
					return;
				case "close":
					Close();
					return;
				case "logs":
					Directory.CreateDirectory(Store.LogDir);
					Process.Start("explorer.exe", "\"" + Store.LogDir + "\"");
					return;
				case "skip":
					if (canSkip && tool != null)
					{
						skipped = true;
						canSkip = false;
						KillPreparing(tool);
					}
					break;
				case "cancel":
					if (loading != null)
					{
						cancelled = true;
						KillPreparing(tool);
						KillPreparing(game);
					}
					break;
				case "play":
					if (loading == null && game == null && File.Exists(store.Get("game_exe", "")))
					{
						status.Text = "";
						mpServer = null;
						mpTicket = null;
						Play();
					}
					break;
				case "path":
					if (loading == null && game == null)
					{
						PickGame();
					}
					break;
				case "cache":
					if (loading == null && game == null)
					{
						PickCache();
					}
					break;
				case "streamline":
					if (loading == null && game == null)
					{
						PickStreamline();
					}
					break;
				case "controls":
				{
					using (ControlsForm controlsForm = new ControlsForm(false))
					{
						controlsForm.ShowDialog(this);
					}
					break;
				}
				case "recommend":
					if (loading == null && game == null && LarpInstalled)
					{
						try { optionNote = Larp.Recommend(store, here, card); }
						catch (Exception ex) { status.Text = "LARP settings: " + ex.Message; }
					}
					else if (loading == null && game == null && (Leonida.Chosen(store) || SandBar.Chosen(store) || Darner.Chosen(store)))
					{
						status.Text = Leonida.Recommend(store, card);
						panel.Fill();
					}
					else if (loading == null && game == null && Recommended.Ask(this, store, card, false))
					{
						panel.Fill();
						store.Save();
					}
					break;
				}
			}
			Publish();
			if (playAtOnce && !cliStarted && languages.Contains(store.Get("launcher_language", "")) && File.Exists(store.Get("game_exe", "")))
			{
				StartRequestedGame();
			}
		}

		private void StartRequestedGame()
		{
			if (cliStarted) return;
			cliStarted = true;
			if (connectAtOnce != null) Multiplayer("mp:connect:" + Uri.EscapeDataString(connectAtOnce));
			else Play();
		}

		private void Publish()
		{
			if (!libraryReady || browser.IsDisposed)
			{
				return;
			}
			if (!leonidaDefaulted)
			{
				leonidaDefaulted = true;
				DataLayout.Migrate(store);
				Leonida.MakeDefaultOnce(store);
				panel.Fill();
			}
			// The game's F1 menu of the engine chosen, into that engine's settings only: the settings are each engine's
			// own (<engine>.lx_*, Store.cs), and the other engine's menu imported now went into the chosen one's (SandBar's
			// menu file overwrote Leonida's Graphics page). The other's waits until it is chosen (its file stays newer).
			string engineNow = Darner.Chosen(store) ? "darner" : (SandBar.Chosen(store) ? "sandbar" : (Leonida.Chosen(store) ? "leonida" : ""));
			if (engineNow != menuImportedFor)
			{
				menuImportedFor = engineNow;
				try
				{
					if (engineNow == "leonida")
					{
						ImportGameMenu();
					}
					else if (engineNow == "sandbar")
					{
						SandBar.Import(store);
					}
					else if (engineNow == "darner")
					{
						Darner.Import(store);
					}
				}
				catch (Exception)
				{
				}
				panel.Fill();
			}
			string text = store.Get("game_exe", "");
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			bool flag = Settings.DlssUsable(store, card);
			Opt[] array = Settings.Options(card);
			bool flag2 = SandBar.Chosen(store) || Darner.Chosen(store);
			bool flag3 = Leonida.Chosen(store) || flag2;
			if (flag3 && Leonida.Normalize(store, card))
			{
				store.Save();
			}
			// The build's description: what it cannot take together (greyed, with why) and what a choice costs.
			Rules rules = Rules.For(store);
			// One batch for the page: the build's description and the PC's facts read once for all its settings.
			Rules.Batch batch = Rules.Batch.Open(store, card);
			try
			{
				if (LarpInstalled) LarpOptions(dictionary);
				string[] array2 = LarpInstalled ? new string[0] : (flag3 ? Leonida.Keys : GraphicsKeys);
				foreach (string key in array2)
				{
					if (flag3 && (rules.Hidden.Contains(key) || (flag2 && Array.IndexOf(SandBar.Hidden, key) >= 0)))
					{
						continue;
					}
					if (key.StartsWith("lx_", StringComparison.Ordinal))
					{
						dictionary[key] = new
						{
							values = Leonida.Values(key),
							names = Leonida.Names(store, card, key),
							missing = new List<string>(),
							disabled = Leonida.Unavailable(store, card, key),
							why = Leonida.Reasons(store, card, key),
							notes = Leonida.NotesFor(store, card, key),
							current = Leonida.Effective(store, card, key),
							enabled = true,
							group = Leonida.Group(key),
							title = Leonida.Title(store, key),
							labels = true,
							control = Leonida.Control(key),
							on = Leonida.ToggleOn(key),
							order = Leonida.Order(key, Leonida.Values(key)),
							info = Leonida.Info(store, card, key)
						};
						continue;
					}
					Opt opt = Array.Find(array, (Opt o) => o.Key == key);
					if (opt != null && (!(opt.Key == "build") || Settings.DiagThere()))
					{
						List<string> list = new List<string>();
						if (key == "framegen" && !Settings.FsrThere())
						{
							list.Add("fsr");
						}
						dictionary[opt.Key] = new
						{
							values = opt.Values,
							names = opt.Names,
							missing = list,
							disabled = (flag3 ? Leonida.Unavailable(store, card, opt.Key) : new List<string>()),
							why = (flag3 ? Leonida.Reasons(store, card, opt.Key) : new Dictionary<string, string>()),
							notes = (flag3 ? Leonida.NotesFor(store, card, opt.Key) : new List<string>()),
							current = store.Get(opt.Key, opt.Otherwise),
							enabled = ((opt.Key != "dlss" && opt.Key != "dlss_preset") || flag) && (!flag3 || Leonida.Unavailable(store, card, opt.Key).Count < opt.Values.Length),
							group = (flag3 ? Leonida.Group(opt.Key) : ""),
							title = (string)null,
							labels = false,
							control = (flag3 ? Leonida.Control(opt.Key) : "list"),
							on = (string)null,
							order = opt.Values,
							info = new Dictionary<string, string>()
						};
					}
				}
			}
			finally
			{
				batch.Dispose();
			}
			CoreWebView2 coreWebView = browser.CoreWebView2;
			JavaScriptSerializer javaScriptSerializer = json;
			string language = store.Get("launcher_language", "");
			string path = text;
			bool installed = File.Exists(text);
			string cache;
			if (LarpInstalled) cache = LarpCache;
			else if (Darner.Chosen(store))
			{
				cache = Darner.CacheDir(store);
			}
			else if (SandBar.Chosen(store))
			{
				cache = SandBar.CacheDir(store);
			}
			else if (Leonida.Chosen(store))
			{
				cache = Leonida.CacheDir(store);
			}
			else
			{
				cache = ((Settings.CacheDir(store).Length > 0) ? Settings.CacheDir(store) : Settings.DefaultCacheDir);
			}
			coreWebView.PostWebMessageAsJson(javaScriptSerializer.Serialize(new
			{
				language = language,
				path = path,
				installed = installed,
				cache = cache,
				streamline = Settings.StreamlineDir(store),
				extra = store.Get("extra", ""),
				controls = Controls_(),
				larpControls = LarpInstalled ? LarpControls.State(here) : null,
				about = About(),
				phase = phase,
				darnerGraphics = Darner.Chosen(store),
				current = current,
				maximum = maximum,
				metric = metric,
				counters = counters,
				canSkip = canSkip,
				options = dictionary,
				// The rows' order: WebView2 hands the page a JSON object with its keys sorted (Chromium's dictionary),
				// which put Dark areas first and the console's cards in the middle.
				optionOrder = new List<string>(dictionary.Keys),
				// Launcher features the chosen build does not read (controls.keys: the key bindings), with why.
				unsupported = Unsupported(rules, language, flag3),
				build = new { name = (flag3 ? rules.Build : ""), file = (flag3 ? rules.File : ""), error = (flag3 ? rules.Error : "") },
				status = status.Text,
				updateCheck = updateCheckState,
				moved = optionNote,
				update = updateInfo,
				mp = new
				{
					server = store.Get("mp_server", ""),
					available = (LarpInstalled || Leonida.Chosen(store) || Darner.Chosen(store)) && File.Exists(MpTool("brokestar-agent.exe")),
					// The list needs only the agent; joining needs LARP (or the Darner engine) too.
					browser = File.Exists(MpTool("brokestar-agent.exe")),
					browsing = mpBrowsing,
					found = mpFound,
					favorites = ServerDirectory.NormalizeList(store.Get("mp_favorites", "")),
					details = mpDetails
				}
			}));
		}

		// LARP's settings as the page's rows (Larp.cs): read from the files the game and F10 use, at every publish.
		private void LarpOptions(Dictionary<string, object> rows)
		{
			Larp.Migrate(store, here);
			Larp.Snapshot snapshot = Larp.Open(here);
			foreach (Larp.Def d in Larp.Defs)
			{
				Dictionary<string, string> why = Larp.Unavailable(here, card, snapshot, store, d);
				rows[d.Key] = new
				{
					values = d.Values,
					names = (string[])null,
					missing = new List<string>(),
					disabled = new List<string>(why.Keys),
					why = why,
					notes = new List<string>(),
					current = Larp.Current(store, snapshot, d),
					enabled = why.Count < d.Values.Length,
					group = d.Group,
					title = (string)null,
					labels = false,
					larp = true,
					control = d.Control,
					on = d.On,
					order = d.Values,
					info = new Dictionary<string, string>()
				};
			}
		}

		private static Dictionary<string, string> Unsupported(Rules rules, string language, bool engine)
		{
			Dictionary<string, string> d = new Dictionary<string, string>();
			if (engine)
			{
				foreach (KeyValuePair<string, Dictionary<string, string>> kv in rules.Unsupported)
				{
					d[kv.Key] = Rules.Text(kv.Value, language);
				}
			}
			return d;
		}

		// The game's F1 menu saved settings: into the launcher's, and the Extra box shown again (Play saves the box
		// over the store first, so it must hold what the menu put there).
		private void ImportGameMenu()
		{
			if (Leonida.ImportMenu(store, card))
			{
				optionNote = "@imported";
				extraBox.Text = store.Get("extra", "").Replace("\n", "\r\n");
			}
		}

		// Leonida's multiplayer programs, beside its leonida.exe.
		private string MpTool(string name)
		{
			// The Darner build ships the multiplayer programs in online\ beside the launcher.
			string online = Path.Combine(here, "online", name);
			if (Darner.Chosen(store) || File.Exists(online))
			{
				return online;
			}
			string dir = Leonida.Dir(store);
			return (dir.Length > 0) ? Path.Combine(dir, "target", "diag", name) : "";
		}

		// "mp:<verb>:<argument>" from the library page. connect: the address and the password, one a line, escaped
		// as a URI component (a name and logging in are the server's scripts' business). refresh: the server browser
		// again. Dedicated servers run on their owners' machines and appear in the public directory.
		private void Multiplayer(string action)
		{
			string[] parts = action.Split(new char[1] { ':' }, 3);
			string verb = (parts.Length > 1) ? parts[1] : "";
			string argument = Uri.UnescapeDataString((parts.Length > 2) ? parts[2] : "");
			if (verb == "refresh")
			{
				Browse();
				return;
			}
			// The server page: what the server tells about itself (agent `details`, protocol 18).
			if (verb == "details")
			{
				Details(argument.Trim());
				return;
			}
			// A server's own link from its page (website, Discord): http(s) only, in the default browser.
			if (verb == "open")
			{
				Uri uri;
				if (Uri.TryCreate(argument.Trim(), UriKind.Absolute, out uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
				{
					try
					{
						Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
					}
					catch (Exception)
					{
					}
				}
				return;
			}
			// A server kept among the favourites, or taken out (the list's star).
			if (verb == "fav")
			{
				List<string> favs = new List<string>(store.Get("mp_favorites", "").Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries));
				string address = argument.Trim();
				if (favs.RemoveAll((string f) => SameServer(f, address)) == 0 && address.Length > 0)
				{
					favs.Add(address);
				}
				store.Set("mp_favorites", string.Join(",", favs.ToArray()));
				store.Save();
				Publish();
				return;
			}
			if (loading != null || game != null)
			{
				return;
			}
			if (!LarpInstalled && !Leonida.Chosen(store) && !Darner.Chosen(store))
			{
				status.Text = "Online needs LARP: the larp folder beside the launcher is missing. Install the launcher again.";
				return;
			}
			if (!File.Exists(MpTool("brokestar-agent.exe")))
			{
				status.Text = "brokestar-agent.exe is not in the online folder beside the launcher: install the launcher again.";
				return;
			}
			string[] fields = argument.Replace("\r", "").Split('\n');
			string server = fields[0].Trim();
			string password = (fields.Length > 1) ? fields[1] : "";
			if (verb != "connect")
			{
				return;
			}
			if (server.Length == 0)
			{
				status.Text = "Enter a server address.";
				return;
			}
			store.Set("mp_server", server);
			Remember(server);
			store.Save();
			mpName = "";
			mpPassword = password;
			status.Text = "";
			// Kept for a restart from the F1 menu; Play from the Story card clears it. The account's ticket first
			// (Account.cs); without a session the game asks for the login over its world.
			AccountJoin(server);
		}

		// The last servers joined, newest first: the browser asks them too.
		private void Remember(string server)
		{
			List<string> recent = new List<string>();
			recent.Add(server);
			foreach (string s in store.Get("mp_recent", "").Split(','))
			{
				if (s.Length > 0 && !recent.Contains(s) && recent.Count < 8)
				{
					recent.Add(s);
				}
			}
			store.Set("mp_recent", string.Join(",", recent.ToArray()));
		}

		// The server page's details: {address, data (the agent's JSON, parsed) or error, loading}.
		private object mpDetails;

		private string mpDetailsFor;

		private void Details(string address)
		{
			string agent = MpTool("brokestar-agent.exe");
			if (address.Length == 0 || !File.Exists(agent))
			{
				return;
			}
			mpDetailsFor = address;
			mpDetails = new { address = address, loading = true };
			Publish();
			ThreadPool.QueueUserWorkItem(delegate
			{
				object data = null;
				string error = null;
				try
				{
					ProcessStartInfo info = new ProcessStartInfo(agent, "details --server " + Quote(address));
					info.UseShellExecute = false;
					info.CreateNoWindow = true;
					info.RedirectStandardOutput = true;
					info.RedirectStandardError = true;
					info.StandardOutputEncoding = Encoding.UTF8;
					using (Process p = Process.Start(info))
					{
						string text = p.StandardOutput.ReadToEnd();
						string why = p.StandardError.ReadToEnd();
						p.WaitForExit(10000);
						if (p.ExitCode == 0)
						{
							data = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 }.DeserializeObject(text);
						}
						else
						{
							error = why.Trim();
						}
					}
				}
				catch (Exception e)
				{
					error = e.Message;
				}
				try
				{
					BeginInvoke((Action)delegate
					{
						if (mpDetailsFor == address)
						{
							mpDetails = new { address = address, loading = false, data = data, error = error };
							Publish();
						}
					});
				}
				catch (Exception)
				{
				}
			});
		}

		// What `brokestar-agent browse` last found (its JSON, parsed), and whether one runs now.
		private object mpFound;

		private DateTime mpListedAt;

		// The joined server's row of the server list as {name, count, max} (the login page's header before the game's
		// own), asking the list again every 15 s while it is wanted; null when the list has no such server.
		internal object ListedHeader()
		{
			if (mpTicketServer == null) return null;
			if (DateTime.UtcNow - mpListedAt > TimeSpan.FromSeconds(15))
			{
				mpListedAt = DateTime.UtcNow;
				Browse();
			}
			Dictionary<string, object> found = mpFound as Dictionary<string, object>;
			object[] servers = (found != null && found.ContainsKey("servers")) ? found["servers"] as object[] : null;
			if (servers == null) return null;
			foreach (object o in servers)
			{
				Dictionary<string, object> s = o as Dictionary<string, object>;
				if (s == null || !s.ContainsKey("address") || !SameServer(s["address"] as string, mpTicketServer)) continue;
				string name = s.ContainsKey("name") ? s["name"] as string : null;
				if (string.IsNullOrEmpty(name)) return null;
				int count = s.ContainsKey("players") ? Convert.ToInt32(s["players"]) : 0;
				int max = s.ContainsKey("max") ? Convert.ToInt32(s["max"]) : 0;
				return new { name = name, count = count, max = max };
			}
			return null;
		}

		// "127.0.0.1:7788" and "localhost:7788" are one server; a missing port is the default 7788.
		private static bool SameServer(string a, string b)
		{
			if (a == null || b == null) return false;
			Func<string, string> norm = (string v) =>
			{
				v = v.Trim().ToLowerInvariant();
				if (v.IndexOf(':') < 0) v += ":7788";
				return v.Replace("localhost:", "127.0.0.1:");
			};
			return norm(a) == norm(b);
		}

		private volatile bool mpBrowsing;

		// The public directory supplies addresses; the agent queries them, favourites, recent servers and the LAN.
		private void Browse()
		{
			string agent = MpTool("brokestar-agent.exe");
			if (mpBrowsing || !File.Exists(agent))
			{
				return;
			}
			mpBrowsing = true;
			Publish();
			HashSet<string> recent = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			HashSet<string> servers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string s in store.Get("mp_recent", "").Split(','))
			{
				string address = ServerDirectory.Address(s);
				if (address.Length > 0)
				{
					recent.Add(address);
					servers.Add(address);
				}
			}
			foreach (string s in store.Get("mp_favorites", "").Split(','))
			{
				string address = ServerDirectory.Address(s);
				if (address.Length > 0) servers.Add(address);
			}
			string args = "browse --wait 1500";
			string exe = store.Get("game_exe", "");
			if (File.Exists(exe))
			{
				args = args + " --game " + Quote(exe);
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				object found = null;
				Dictionary<string, Dictionary<string, object>> directory = null;
				try
				{
					directory = ServerDirectory.Fetch();
					foreach (string address in directory.Keys) servers.Add(address);
				}
				catch (Exception) { }
				try
				{
					string browseArgs = args;
					if (servers.Count > 0) browseArgs += " --servers " + Quote(string.Join(",", new List<string>(servers).ToArray()));
					ProcessStartInfo info = new ProcessStartInfo(agent, browseArgs);
					info.UseShellExecute = false;
					info.CreateNoWindow = true;
					info.RedirectStandardOutput = true;
					info.StandardOutputEncoding = Encoding.UTF8;
					using (Process p = Process.Start(info))
					{
						string text = p.StandardOutput.ReadToEnd();
						p.WaitForExit(10000);
						found = ServerDirectory.Merge(new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 }.DeserializeObject(text), directory, recent);
					}
				}
				catch (Exception)
				{
				}
				try
				{
					BeginInvoke((Action)delegate
					{
						if (found != null)
						{
							mpFound = found;
						}
						mpBrowsing = false;
						Publish();
					});
				}
				catch (Exception)
				{
					mpBrowsing = false;
				}
			});
		}

		private static string Quote(string s)
		{
			return "\"" + s.Replace("\"", "") + "\"";
		}

		// The runtime creates a fresh session profile under the multiplayer data root (no story save in it); the
		// player's settings come into it from the last session, or the first time from the story profile named here.
		private void AddMultiplayer(Dictionary<string, string> env)
		{
			if (mpServer == null)
			{
				return;
			}
			env["BROKESTAR_MP_SERVER"] = mpServer;
			env["BROKESTAR_MP_NAME"] = mpName ?? "";
			env["BROKESTAR_MP_PASSWORD"] = mpPassword ?? "";
			// The accounts service's join ticket for this server (protocol 8; Account.cs); the agent sends it.
			env["BROKESTAR_MP_TICKET"] = mpTicket ?? "";
			// Without one (or one the server refuses) the game asks for the login over its world and gets the ticket in
			// this file (Account.cs IngameTicket).
			env["BROKESTAR_MP_TICKET_FILE"] = NewTicketFile(mpServer);
			string story;
			if (env.TryGetValue("LEONIDA_DATA_DIR", out story) && story.Length > 0)
			{
				env["BROKESTAR_MP_SETTINGS_FROM"] = story;
			}
			env["LEONIDA_DATA_DIR"] = Path.Combine(DataLayout.Root(store), "mp-profiles");
		}

		// Darner's client (darner-brokestar) is Leonida's multiplayer module, which reads its own variables, as in
		// Leonida (none begins with DARNER_, which `darner play` clears): the server, the agent in the online folder
		// beside the launcher, the HUD's language; the agent reads the ticket (BROKESTAR_MP_TICKET). The game plays in
		// a copy of the story profile made for the session under the multiplayer data root, so the story's saves are
		// never written while online; the player's settings are kept there for the next session.
		private void AddDarnerMultiplayer(Dictionary<string, string> env)
		{
			AddEngineMultiplayer(env, "DARNER_DATA_DIR", "darner");
		}

		private void AddEngineMultiplayer(Dictionary<string, string> env, string dataKey, string engine)
		{
			if (mpServer == null)
			{
				return;
			}
			env["BROKESTAR_MP_SERVER"] = mpServer;
			env["BROKESTAR_MP_NAME"] = mpName ?? "";
			env["BROKESTAR_MP_PASSWORD"] = mpPassword ?? "";
			env["BROKESTAR_MP_AGENT"] = MpTool("brokestar-agent.exe");
			env["BROKESTAR_MP_TICKET"] = mpTicket ?? "";
			// Without one (or one the server refuses) the game asks for the login over its world and gets the ticket in
			// this file (Account.cs IngameTicket).
			env["BROKESTAR_MP_TICKET_FILE"] = NewTicketFile(mpServer);
			string language = store.Get("launcher_language", "");
			if (language.Length > 0)
			{
				env["BROKESTAR_MP_LANG"] = language.Split('-')[0].ToLowerInvariant();
			}
			string story;
			if (env.TryGetValue(dataKey, out story) && story.Length > 0)
			{
				env["BROKESTAR_MP_SETTINGS_FROM"] = story;
			}
			env[dataKey] = Path.Combine(Path.Combine(DataLayout.Root(store), "mp-profiles"), engine);
		}

		// A newer release on GitHub, looked for once per start (off the UI thread); one the player put off is not
		// offered again.
		private void CheckUpdate(bool asked = false)
		{
			if (!asked && store.Get("update_check", "on") == "off")
			{
				return;
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				Updater.Release r = null;
				bool failed = false;
				try
				{
					r = Updater.Check(store);
				}
				catch (Exception ex)
				{
					failed = true;
					Updater.Log("check failed: " + ex.Message);
				}
				if (asked && !IsDisposed)
				{
					try
					{
						BeginInvoke((Action)delegate
						{
							updateCheckState = failed ? "failed" : (r == null ? "latest" : "");
							if (r != null) store.Set("update_skipped", "");
							Publish();
						});
					}
					catch (InvalidOperationException)
					{
					}
				}
				if (r == null || IsDisposed)
				{
					return;
				}
				try
				{
					BeginInvoke((Action)delegate
					{
						// One already on the card stays as it is (and one being installed is never swapped).
						if (updateInfo != null && updateRelease != null && (updateRelease.Tag == r.Tag || (string)updateInfo["phase"] == "downloading" || (string)updateInfo["phase"] == "installing"))
						{
							return;
						}
						updateRelease = r;
						if (store.Get("update_skipped", "") == r.Tag)
						{
							return;
						}
						UpdateState(Updater.Installable(r, here) ? "available" : "manual", 0);
					});
				}
				catch (InvalidOperationException)
				{
				}
			});
		}

		private void UpdateState(string phase, int percent)
		{
			updateInfo = new Dictionary<string, object>
			{
				{ "version", updateRelease.Version },
				{ "current", Updater.CurrentText },
				{ "phase", phase },
				{ "percent", percent },
				{ "page", updateRelease.Page.Length > 0 },
				{ "size", updateRelease.Size }
			};
			Publish();
		}

		// Download, check, swap the files, start the new launcher, close this one. Not while a game or its preparation
		// runs: the engines' files are in use then.
		private void InstallUpdate()
		{
			if (updateRelease == null || !Updater.Installable(updateRelease, here) || game != null || loading != null || tool != null)
			{
				return;
			}
			if (updateInfo != null && ((string)updateInfo["phase"] == "downloading" || (string)updateInfo["phase"] == "installing"))
			{
				return;
			}
			Updater.Release r = updateRelease;
			UpdateState("downloading", 0);
			int shown = 0;
			ThreadPool.QueueUserWorkItem(delegate
			{
				string error = null;
				try
				{
					string zip = Updater.Download(r, delegate(int p)
					{
						if (p < shown + 2 || IsDisposed)
						{
							return;
						}
						shown = p;
						BeginInvoke((Action)delegate
						{
							UpdateState("downloading", p);
						});
					});
					BeginInvoke((Action)delegate
					{
						UpdateState("installing", 100);
					});
					Updater.Install(zip, here);
				}
				catch (Exception ex)
				{
					error = ex.Message;
				}
				try
				{
					BeginInvoke((Action)delegate
					{
						if (error != null)
						{
							Updater.Log("update " + r.Tag + " failed: " + error);
							UpdateState("failed", 0);
							return;
						}
						Updater.Log("updated to " + r.Tag);
						Updater.Restart(here);
						Close();
					});
				}
				catch (InvalidOperationException)
				{
				}
			});
		}

		private object About()
		{
			string key;
			object obj = AboutFor(store, Victory, (about != null) ? aboutKey : null, out key);
			if (obj != null)
			{
				about = obj;
				aboutKey = key;
			}
			return about;
		}

		public static object AboutFor(Store store, string victory, string known, out string key)
		{
			bool flag = Leonida.Chosen(store);
			bool flag2 = SandBar.Chosen(store);
			bool darner = Darner.Chosen(store);
			string text;
			string larpExe = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "larp", "larp.exe");
			bool larp = File.Exists(larpExe);
			if (larp) text = larpExe;
			else if (darner)
			{
				text = Darner.Exe(store);
			}
			else if (flag2)
			{
				text = SandBar.Exe(store);
			}
			else
			{
				text = (flag ? Path.Combine(Leonida.Dir(store), "target", "diag", "leonida.exe") : victory);
			}
			key = (darner ? "darner" : store.Get("engine", "leonida")) + "|" + text + "|" + (File.Exists(text) ? File.GetLastWriteTimeUtc(text).Ticks.ToString() : "");
			if (key == known)
			{
				return null;
			}
			string text2 = "";
			try
			{
				FileInfo fileInfo = new FileInfo(text);
				using (SHA256 sHA = SHA256.Create())
				{
					using (FileStream inputStream = fileInfo.OpenRead())
					{
						string text3 = BitConverter.ToString(sHA.ComputeHash(inputStream)).Replace("-", "").Substring(0, 8)
							.ToLowerInvariant();
						text2 = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm") + " · " + text3;
					}
				}
			}
			catch (Exception)
			{
			}
			string productVersion = Application.ProductVersion;
			string text4;
			if (larp) text4 = LarpBuild(text);
			else if (darner)
			{
				text4 = DarnerBuild(text);
			}
			else if (flag2)
			{
				text4 = "VIctory-SandBar" + Commit(Path.Combine(store.Get("sandbar_src", "D:\\sandbar-src"), ".git"));
			}
			else
			{
				text4 = (flag ? ("Leonida Continued" + Commit(Path.Combine(Path.GetDirectoryName(Leonida.Dir(store)), ".git"))) : "Foxhound v0.8.2 (2602512)");
			}
			string launcher = productVersion;
			string base_ = text4;
			string engine = text2;
			string kind;
			if (larp) kind = "larp";
			else if (darner)
			{
				kind = "darner";
			}
			else if (flag2)
			{
				kind = "sandbar";
			}
			else
			{
				kind = (flag ? "leonida" : "foxhound");
			}
			return new { launcher, base_, engine, kind };
		}

		// LARP's release (BUILD-upstream.txt beside larp.exe: "LARP v1.2.3 (...)", from 1.2.4 "LarpCity v1.2.4 - Windows
		// NVIDIA (FULL)") with Brokestar's client in it.
		private static string LarpBuild(string exe)
		{
			string version = "LARP";
			try
			{
				string f = Path.Combine(Path.GetDirectoryName(exe), "BUILD-upstream.txt");
				if (File.Exists(f))
				{
					string first = File.ReadAllLines(f)[0];
					int cut = first.IndexOf(" (");
					int dash = first.IndexOf(" - ");
					if (dash > 0 && (cut < 0 || dash < cut)) cut = dash;
					version = (cut > 0 ? first.Substring(0, cut) : first).Trim();
				}
			}
			catch (Exception)
			{
			}
			// Shown as Brokestar's (2026-12-10, the user): "LarpCity v1.3.1-rc.3" reads "Brokestar v1.3.1-rc.3". LARP's
			// licence and readme stay beside larp.exe (LICENSE, README-larp.txt).
			if (version.StartsWith("LarpCity", StringComparison.OrdinalIgnoreCase)) version = "Brokestar" + version.Substring(8);
			else if (version.StartsWith("LARP", StringComparison.OrdinalIgnoreCase)) version = "Brokestar" + version.Substring(4);
			return version;
		}

		// What darner.exe says it is: darner-build.txt beside it (written by the release script), else the name.
		private static string DarnerBuild(string exe)
		{
			try
			{
				string f = Path.Combine(Path.GetDirectoryName(exe), "darner-build.txt");
				if (File.Exists(f))
				{
					return "Darner " + File.ReadAllText(f).Trim();
				}
			}
			catch (Exception)
			{
			}
			return "Darner";
		}

		private static string Commit(params string[] gits)
		{
			foreach (string text in gits)
			{
				if (Directory.Exists(text))
				{
					return CommitOf(text);
				}
			}
			return "";
		}

		private static string CommitOf(string git)
		{
			try
			{
				string text = File.ReadAllText(Path.Combine(git, "HEAD")).Trim();
				if (text.StartsWith("ref: "))
				{
					string text2 = text.Substring(5);
					string path = Path.Combine(git, text2.Replace('/', Path.DirectorySeparatorChar));
					text = "";
					if (File.Exists(path))
					{
						text = File.ReadAllText(path).Trim();
					}
					else if (File.Exists(Path.Combine(git, "packed-refs")))
					{
						string[] array = File.ReadAllLines(Path.Combine(git, "packed-refs"));
						foreach (string text3 in array)
						{
							if (text3.EndsWith(" " + text2))
							{
								text = text3.Substring(0, text3.IndexOf(' '));
							}
						}
					}
				}
				return (text.Length >= 7) ? (" (" + text.Substring(0, 7) + ")") : "";
			}
			catch (Exception)
			{
				return "";
			}
		}

		private object Controls_()
		{
			ControlSet controlSet = ControlSet.Load();
			return new
			{
				keys = controlSet.Keys,
				names = ControlSet.Names,
				mouse = controlSet.Mouse,
				sensitivity = controlSet.Sensitivity,
				invertY = controlSet.InvertY,
				deadzone = controlSet.Deadzone
			};
		}

		private void LibraryStage(string stage, string detail, int done, int total)
		{
			phase = stage;
			current = done;
			maximum = total;
			Publish();
		}

		private void LibraryMetrics(string kind, int a, int b, int c, int d)
		{
			Ui(() =>
			{
				if (loading != null)
				{
					metric = kind;
					counters = new int[4] { a, b, c, d };
				}
			});
		}

		private void LibrarySkip(bool can)
		{
			canSkip = can;
			Publish();
		}

		private void LibraryEnded()
		{
			phase = (metric = "");
			canSkip = false;
			current = (maximum = 0);
			Publish();
		}

		private void PlayLeonida(string exe)
		{
			try
			{
				if (File.Exists(Leonida.RelaunchFlag))
				{
					File.Delete(Leonida.RelaunchFlag);
				}
			}
			catch (Exception)
			{
			}
			try
			{
				ImportGameMenu();
				Leonida.MarkMenu(store);
			}
			catch (Exception)
			{
			}
			string fidelityDir = Path.Combine(here, "fidelityfx");
			Dictionary<string, string> env;
			string text = Leonida.Command(store, card, exe, fidelityDir, out env);
			AddMultiplayer(env);
			try
			{
				string text2 = Path.Combine(here, "game.ico");
				string text3 = Path.Combine(Leonida.ExeDir(store), "game.ico");
				if (File.Exists(text2) && (!File.Exists(text3) || new FileInfo(text3).Length != new FileInfo(text2).Length))
				{
					File.Copy(text2, text3, true);
				}
			}
			catch (Exception)
			{
			}
			int num = Leonida.MfgMultiplier(store, card);
			if (num > 0)
			{
				try
				{
					Settings.PinMfgUnlocker(Leonida.PlaceMfgUnlocker(store), num);
				}
				catch (Exception ex4)
				{
					status.Text = "Could not set the MFG Unlocker up for Leonida: " + ex4.Message;
				}
			}
			cancelled = false;
			skipped = false;
			leonidaShown = false;
			launchTime.Restart();
			loading = new LoadingForm();
			loading.Skipped += () =>
			{
				skipped = true;
				KillLeonidaTools();
			};
			loading.Cancelled += () =>
			{
				cancelled = true;
				KillLeonida();
			};
			if (libraryMode)
			{
				LibraryStage("Checking shader cache", "", -1, 0);
			}
			else
			{
				loading.Show();
				Hide();
			}
			Directory.CreateDirectory(Store.LogDir);
			string logFile = Path.Combine(Store.LogDir, "leonida-start-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
			StreamWriter w = new StreamWriter(logFile, false, new UTF8Encoding(false))
			{
				AutoFlush = true
			};
			w.WriteLine("# powershell " + text);
			int shaderTotal = 0;
			int.TryParse(store.Get("shader_total", "0"), out shaderTotal);
			Process process = new Process();
			process.StartInfo = Info("powershell.exe", text, Leonida.Dir(store), env);
			process.EnableRaisingEvents = true;
			DataReceivedEventHandler value = (object sender, DataReceivedEventArgs e) =>
			{
				if (e.Data != null)
				{
					lock (w)
					{
						try
						{
							w.WriteLine(e.Data);
						}
						catch (ObjectDisposedException)
						{
						}
					}
					string data = e.Data;
					Match match;
					if (data.Contains("Compiling ") || data.StartsWith("Building", StringComparison.Ordinal))
					{
						Stage("Checking game files", "Building the Leonida engine (minutes, once per update)", -1, 0);
					}
					else if (data.StartsWith("Precompiling shaders", StringComparison.Ordinal))
					{
						Stage("Preparing shaders", "", -1, 0);
					}
					else if ((match = ShadersLine.Match(data)).Success)
					{
						int num2 = int.Parse(match.Groups[1].Value);
						Stage("Preparing shaders", "", num2, Math.Max(num2, shaderTotal));
					}
					else if (data.StartsWith("Precompiling the pipelines", StringComparison.Ordinal) || (match = PipelinesKnown.Match(data)).Success)
					{
						Stage("Preparing pipelines", "", -1, 0);
						Ui(() =>
						{
							if (loading != null)
							{
								loading.CanSkip(true);
								LibrarySkip(true);
							}
						});
					}
					else if ((match = PipelinesOf.Match(data)).Success)
					{
						Stage("Preparing pipelines", "", int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
						Ui(() =>
						{
							if (loading != null)
							{
								loading.CanSkip(true);
								LibrarySkip(true);
							}
						});
					}
				}
			};
			process.OutputDataReceived += value;
			process.ErrorDataReceived += value;
			process.Exited += (object param0, EventArgs param1) =>
			{
				Ui(() =>
				{
					lock (w)
					{
						try
						{
							w.Dispose();
						}
						catch (Exception)
						{
						}
					}
					if (leonidaWatch != null)
					{
						leonidaWatch.Stop();
						leonidaWatch.Dispose();
						leonidaWatch = null;
					}
					leonidaScript = null;
					KillLeonidaTools();
					if (quitting)
					{
						Application.Exit();
					}
					else
					{
						bool flag = !cancelled && File.Exists(Leonida.RelaunchFlag);
						try
						{
							ImportGameMenu();
							Leonida.MarkMenu(store);
							panel.Fill();
						}
						catch (Exception)
						{
						}
						MainForm mainForm = this;
						string text4 = (cancelled ? "Cancelled." : (flag ? "Restarting with the F1 menu's settings..." : (leonidaShown ? "The title ended (code 0)." : ("Leonida stopped before the game started: see " + Path.GetFileName(logFile) + " under Logs."))));
						mainForm.BackToLauncher(text4);
						if (flag)
						{
							BeginInvoke(new Action(Play));
						}
					}
				});
			};
			try
			{
				process.Start();
				process.BeginOutputReadLine();
				process.BeginErrorReadLine();
			}
			catch (Exception ex5)
			{
				BackToLauncher("Leonida could not be started: " + ex5.Message);
				return;
			}
			leonidaScript = process;
			game = process;
			leonidaWatch = new System.Windows.Forms.Timer
			{
				Interval = 500
			};
			leonidaWatch.Tick += (object param0, EventArgs param1) =>
			{
				WatchLeonida();
			};
			leonidaWatch.Start();
		}

		private void WatchLeonida()
		{
			if (leonidaShown)
			{
				return;
			}
			string[] array = new string[2] { "leonida_sm", "leonida" };
			foreach (string processName in array)
			{
				Process[] processesByName = Process.GetProcessesByName(processName);
				foreach (Process process in processesByName)
				{
					try
					{
						if (process.MainWindowHandle == IntPtr.Zero)
						{
							continue;
						}
						leonidaShown = true;
						try
						{
							string text = store.Get("priority", "normal");
							Process process2 = process;
							ProcessPriorityClass priorityClass;
							if (text == "high")
							{
								priorityClass = ProcessPriorityClass.High;
							}
							else
							{
								priorityClass = ((text == "above") ? ProcessPriorityClass.AboveNormal : ProcessPriorityClass.Normal);
							}
							process2.PriorityClass = priorityClass;
						}
						catch (Exception)
						{
						}
						if (loading != null)
						{
							loading.Close();
							loading = null;
						}
						LibraryEnded();
						if (libraryMode)
						{
							Hide();
						}
						return;
					}
					catch (Exception)
					{
					}
				}
			}
		}

		private static void KillEngineTools()
		{
			KillLeonidaTools();
			KillSandBarPreload();
		}

		private static void KillLeonidaTools()
		{
			try
			{
				using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name = 'leonida.exe' OR Name = 'leonida_sm.exe'"))
				{
					foreach (ManagementObject item in managementObjectSearcher.Get())
					{
						string input = (item["CommandLine"] as string) ?? "";
						if (Regex.IsMatch(input, "\\s(warm|shaders)(\\s|$)"))
						{
							try
							{
								Process.GetProcessById(Convert.ToInt32(item["ProcessId"])).Kill();
							}
							catch (Exception)
							{
							}
						}
					}
				}
			}
			catch (Exception)
			{
			}
		}

		private void KillLeonida()
		{
			try
			{
				if (leonidaScript != null && !leonidaScript.HasExited)
				{
					leonidaScript.Kill();
				}
			}
			catch (Exception)
			{
			}
			string[] array = new string[2] { "leonida_sm", "leonida" };
			foreach (string processName in array)
			{
				Process[] processesByName = Process.GetProcessesByName(processName);
				foreach (Process process in processesByName)
				{
					try
					{
						process.Kill();
					}
					catch (Exception)
					{
					}
				}
			}
			try
			{
				if (leonidaScript != null && !leonidaScript.HasExited)
				{
					leonidaScript.Kill();
				}
			}
			catch (Exception)
			{
			}
		}

		private bool restartFromDarnerMenu;

		private void PlaySandBar(string exe, bool darner)
		{
			string engineName = darner ? "Darner" : "SandBar";
			string flag = darner ? Darner.RestartFlag : Path.Combine(Store.Dir, "sandbar-relaunch.flag");
			try
			{
				if (File.Exists(flag))
				{
					File.Delete(flag);
				}
				File.WriteAllText(darner ? Darner.RelaunchScript : SandBar.RelaunchScript, "Set-Content -LiteralPath '" + flag.Replace("'", "''") + "' -Value restart\r\n", new UTF8Encoding(true));
			}
			catch (Exception)
			{
			}
			try
			{
				if (darner) Darner.Import(store); else SandBar.Import(store);
			}
			catch (Exception)
			{
			}
			try
			{
				if (darner)
				{
					bool keepMenu = restartFromDarnerMenu && File.Exists(Darner.MenuFile(store));
					restartFromDarnerMenu = false;
					if (!keepMenu) Darner.Write(store, card);
				}
				else SandBar.Write(store, card);
			}
			catch (Exception ex3)
			{
				status.Text = engineName + "'s settings file was not written: " + ex3.Message;
			}
			try
			{
				if (darner) Darner.PlaceMfg(store, card); else SandBar.PlaceMfg(store, card);
			}
			catch (Exception)
			{
			}
			Dictionary<string, string> env;
			string text = darner ? Darner.Arguments(store, card, exe, Path.Combine(here, "fidelityfx"), out env) : SandBar.Arguments(store, card, exe, Path.Combine(here, "fidelityfx"), out env);
			if (darner)
			{
				AddDarnerMultiplayer(env);
			}
			string text2 = darner ? Darner.Exe(store) : SandBar.Exe(store);
			StartEngine(engineName, text2, text, env, flag, darner);
		}

		private bool LarpInstalled { get { return Directory.Exists(Path.Combine(here, "larp")); } }
		private string LarpCache { get { string path = store.Get("larp_cache", ""); return path.Length > 0 ? path : Path.Combine(here, "larp-cache"); } }

		private void PlayLarp(string exe)
		{
			string bin = Path.Combine(here, "larp");
			string runtime = Path.Combine(bin, "larp.exe");
			if (!File.Exists(runtime)) { BackToLauncher("LARP is missing: " + runtime); return; }
			try
			{
				string profile = Path.Combine(here, "larp-data");
				string cache = LarpCache;
				Directory.CreateDirectory(profile);
				Directory.CreateDirectory(cache);
				var env = new Dictionary<string, string> {
					{ "LARP_DATA_DIR", profile }, { "LARP_CACHE_DIR", cache },
					{ "LARP_DLSS_PATH", Path.Combine(bin, "dlss") }, { "LARP_FSR_PATH", Path.Combine(bin, "fsr") }
				};
				if (Directory.Exists(Path.Combine(bin, "dittosr"))) env["LARP_DITTOSR_PATH"] = Path.Combine(bin, "dittosr");
				// The console, the frame-rate cap and the rest come from LARP's own files (Larp.cs), as F10 left them:
				// nothing here fixes them (a command line's --console or LARP_FRAME_RATE would lock F10's rows).
				Larp.Migrate(store, here);
				Larp.AddEnvironment(store, here, env);
				AddEngineMultiplayer(env, "LARP_DATA_DIR", "larp");
				if (mpServer != null)
				{
					// Online reads and writes the story's own settings file (2026-12-06): one set of settings for both,
					// changed in either (F10). The online profile's own copy was made once and then drifted apart.
					Directory.CreateDirectory(env["LARP_DATA_DIR"]);
					Directory.CreateDirectory(Path.Combine(profile, "7952987A"));
					env["BROKESTAR_LARP_SETTINGS"] = Path.Combine(profile, "7952987A", "settings.ini");
					Larp.MirrorMenu(here, env["LARP_DATA_DIR"]);
				}
				StartEngine("LARP", runtime, Larp.Arguments(store, exe), env, null, false);
			}
			catch (Exception e) { BackToLauncher("LARP: " + e.Message); }
		}

		private void StartEngine(string engineName, string text2, string text, Dictionary<string, string> env, string flag, bool darner)
		{
			bool larp = flag == null;
			cancelled = false;
			skipped = false;
			sandbarShown = false;
			launchTime.Restart();
			loading = new LoadingForm();
			loading.Skipped += () =>
			{
				skipped = true;
				KillSandBarPreload();
			};
			loading.Cancelled += () =>
			{
				cancelled = true;
				if (larp) KillPreparing(game); else KillSandBar();
			};
			if (libraryMode)
			{
				LibraryStage(larp ? "Starting the game" : "Checking shader cache", "", -1, 0);
			}
			else
			{
				loading.Show();
				Hide();
			}
			Directory.CreateDirectory(Store.LogDir);
			string logFile = Path.Combine(Store.LogDir, engineName.ToLowerInvariant() + "-start-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
			StreamWriter w = new StreamWriter(logFile, false, new UTF8Encoding(false))
			{
				AutoFlush = true
			};
			w.WriteLine("# " + text2 + " " + text);
			int shaderTotal = 0;
			int.TryParse(store.Get("shader_total", "0"), out shaderTotal);
			Process p = new Process();
			p.StartInfo = Info(text2, text, Path.GetDirectoryName(text2), env);
			p.StartInfo.RedirectStandardInput = true;
			p.EnableRaisingEvents = true;
			DataReceivedEventHandler value = (object sender, DataReceivedEventArgs e) =>
			{
				if (e.Data != null)
				{
					lock (w)
					{
						try
						{
							w.WriteLine(e.Data);
						}
						catch (ObjectDisposedException)
						{
						}
					}
					if (larp) return;
					string data = e.Data;
					Match match;
					if (data.StartsWith("Preloading shaders", StringComparison.Ordinal))
					{
						Stage("Preparing shaders", "", -1, 0);
					}
					else if ((match = ShaderFiles.Match(data)).Success)
					{
						Stage("Preparing shaders", "", int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
					}
					else if ((match = ShadersLine.Match(data)).Success)
					{
						int num = int.Parse(match.Groups[1].Value);
						Stage("Preparing shaders", "", num, Math.Max(num, shaderTotal));
					}
					else if ((match = PipelinesOf.Match(data)).Success)
					{
						Stage("Preparing pipelines", "", int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
						Ui(() =>
						{
							if (loading != null)
							{
								loading.CanSkip(true);
								LibrarySkip(true);
							}
						});
					}
					else if (data.Contains("pipelines") && !data.StartsWith(" ", StringComparison.Ordinal))
					{
						Ui(() =>
						{
							if (loading != null)
							{
								loading.CanSkip(true);
								LibrarySkip(true);
							}
						});
					}
					else if (data.StartsWith("Shaders preloaded", StringComparison.Ordinal) || data.StartsWith("The preload stopped", StringComparison.Ordinal) || data.StartsWith("The preload did not start", StringComparison.Ordinal))
					{
						Stage("Starting the game", "", -1, 0);
					}
				}
			};
			p.OutputDataReceived += value;
			p.ErrorDataReceived += value;
			p.Exited += (object param0, EventArgs param1) =>
			{
				Ui(() =>
				{
					lock (w)
					{
						try
						{
							w.Dispose();
						}
						catch (Exception)
						{
						}
					}
					if (leonidaWatch != null)
					{
						leonidaWatch.Stop();
						leonidaWatch.Dispose();
						leonidaWatch = null;
					}
					if (quitting)
					{
						Application.Exit();
					}
					else
					{
						bool flag2 = !cancelled && File.Exists(flag);
						if (flag2 && darner)
						{
							restartFromDarnerMenu = true;
							// What Darner's restart asks the next start to do first (play, preload or clear).
							try
							{
								Darner.ClearNext = File.ReadAllText(flag).Contains("clear");
							}
							catch (Exception)
							{
							}
						}
						try
						{
							if (darner) Darner.Import(store); else if (!larp) SandBar.Import(store);
							panel.Fill();
						}
						catch (Exception)
						{
						}
						int num = 0;
						try
						{
							num = p.ExitCode;
						}
						catch (Exception)
						{
						}
						MainForm mainForm = this;
						string text3 = (cancelled ? "Cancelled." : (flag2 ? "Restarting with the F1 menu's settings..." : (sandbarShown ? ("The title ended (code " + num + ").") : (engineName + " stopped before the game started: see " + Path.GetFileName(logFile) + " under Logs."))));
						mainForm.BackToLauncher(text3);
						if (flag2)
						{
							BeginInvoke(new Action(Play));
						}
					}
				});
			};
			try
			{
				p.Start();
				p.StandardInput.Close();
				p.BeginOutputReadLine();
				p.BeginErrorReadLine();
			}
			catch (Exception ex5)
			{
				BackToLauncher(engineName + " could not be started: " + ex5.Message);
				return;
			}
			game = p;
			leonidaWatch = new System.Windows.Forms.Timer
			{
				Interval = 500
			};
			leonidaWatch.Tick += (object param0, EventArgs param1) =>
			{
				if (sandbarShown)
				{
					return;
				}
				try
				{
					p.Refresh();
					if (!p.HasExited && !(p.MainWindowHandle == IntPtr.Zero))
					{
						sandbarShown = true;
						string text3 = store.Get("priority", "normal");
						try
						{
							Process process = p;
							ProcessPriorityClass priorityClass = ((text3 == "high") ? ProcessPriorityClass.High : ((text3 == "above") ? ProcessPriorityClass.AboveNormal : ProcessPriorityClass.Normal));
							process.PriorityClass = priorityClass;
						}
						catch (Exception)
						{
						}
						if (loading != null)
						{
							loading.Close();
							loading = null;
						}
						LibraryEnded();
						if (libraryMode)
						{
							Hide();
						}
					}
				}
				catch (Exception)
				{
				}
			};
			leonidaWatch.Start();
		}

		private static void KillSandBarPreload()
		{
			try
			{
				using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name = 'victory.exe' OR Name = 'darner.exe'"))
				{
					foreach (ManagementObject item in managementObjectSearcher.Get())
					{
						string input = (item["CommandLine"] as string) ?? "";
						if (Regex.IsMatch(input, "\\s(preload|shaders|warm)(\\s|$)"))
						{
							try
							{
								Process.GetProcessById(Convert.ToInt32(item["ProcessId"])).Kill();
							}
							catch (Exception)
							{
							}
						}
					}
				}
			}
			catch (Exception)
			{
			}
		}

		private void KillSandBar()
		{
			KillSandBarPreload();
			try
			{
				if (game != null && !game.HasExited)
				{
					game.Kill();
				}
			}
			catch (Exception)
			{
			}
		}
	}
}
