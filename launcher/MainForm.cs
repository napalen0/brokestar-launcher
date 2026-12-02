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
	internal class MainForm : ScaledForm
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

		private readonly OptionsPanel panel;

		private readonly System.Windows.Forms.Timer watch = new System.Windows.Forms.Timer();

		private LoadingForm loading;

		// The launcher's own update (Updater.cs): what the page shows of it, null while there is none.
		private Updater.Release updateRelease;

		private Dictionary<string, object> updateInfo;

		private bool updateChecked;

		private MenuForm menu;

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

		private readonly bool prepareOnly;

		private readonly JavaScriptSerializer json = new JavaScriptSerializer();

		private readonly HashSet<string> languages = new HashSet<string>("en-US ru-RU de-DE fr-FR es-ES es-MX pt-BR pt-PT ja-JP it-IT ko-KR pl-PL zh-CN zh-TW uk-UA tr-TR ar-SA nl-NL hi-IN".Split(' '));

		private static readonly string[] GraphicsKeys = new string[16]
		{
			"engine", "resolution", "dlss", "dlss_preset", "framegen", "raytracing", "display", "fps", "vram", "textures",
			"water", "ambient", "priority", "profile", "log", "build"
		};

		private static readonly Dictionary<string, string> Links = new Dictionary<string, string>
		{
			{ "donationalerts", "https://www.donationalerts.com/r/withoutblunts" },
			{ "telegram", "https://t.me/redsuns_exe" }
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

		private string aboutKey = "";

		private Process leonidaScript;

		private System.Windows.Forms.Timer leonidaWatch;

		private bool leonidaShown;

		private static readonly Regex ShadersLine = new Regex("^\\s*(\\d+) shaders in the cache");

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
				MessageBox.Show(this, "Welcome.\n\nChoose the folder that holds your own copy of the title (the folder with its .exe). It is asked once.", "Foxhound", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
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
				Play();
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
					if (MessageBox.Show(this, "The title's executable was not found in\n" + folderBrowserDialog.SelectedPath + "\n(nor one folder below). Choose another folder?", "Foxhound", MessageBoxButtons.RetryCancel, MessageBoxIcon.Exclamation) != DialogResult.Retry)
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
				if (SandBar.Chosen(store))
				{
					key = "sandbar_cache";
				}
				else
				{
					key = (Leonida.Chosen(store) ? "leonida_cache" : "cache_dir");
				}
				string text;
				if (SandBar.Chosen(store))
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
					MessageBox.Show(this, "No sl.interposer.dll in that folder or below it.", "Foxhound", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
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
				string pszFileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Foxhound.lnk");
				IShellLinkW shellLinkW = (IShellLinkW)new ShellLinkObject();
				shellLinkW.SetPath(Application.ExecutablePath);
				shellLinkW.SetWorkingDirectory(here);
				shellLinkW.SetDescription("Foxhound launcher");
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
			if (Leonida.Chosen(store) || SandBar.Chosen(store))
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
				if (SandBar.Chosen(store))
				{
					PlaySandBar(text);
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
			if (text2 != null && MessageBox.Show(this, text2, "Foxhound", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
			{
				return;
			}
			bool fetchD3d12 = D3d12Check.Missing(here);
			if (fetchD3d12 && MessageBox.Show(this, "This is Windows 10. Its own Direct3D 12 refuses the root signatures the game's translated shaders need, and the game would stop at the start.\n\nMicrosoft's newer runtime (the D3D12 Agility SDK, D3D12Core.dll) takes them. Download it now from nuget.org (about 20 MB, once)?\n\nIt goes into the D3D12 folder beside victory.exe and is kept only when Microsoft signed it. It is Microsoft's, under Microsoft's licence (saved beside it).", "Foxhound", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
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
					if (e.Uri != "https://library.brokestar.invalid/index.html")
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
						Dispatch(e.TryGetWebMessageAsString());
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
				}
			}
			else if (action.StartsWith("option:") && loading == null && game == null)
			{
				string[] array = action.Split(':');
				if (array.Length == 3 && array[1].StartsWith("lx_", StringComparison.Ordinal))
				{
					Leonida.Pick(store, card, array[1], array[2]);
				}
				else if (array.Length == 3 && (Array.IndexOf(GraphicsKeys, array[1]) >= 0 || Array.IndexOf(Leonida.Keys, array[1]) >= 0))
				{
					panel.PickValue(array[1], array[2]);
				}
			}
			else if (action.StartsWith("extra:"))
			{
				string text2 = Uri.UnescapeDataString(action.Substring(6)).Replace("\r", "");
				extraBox.Text = text2.Replace("\n", "\r\n");
				store.Set("extra", text2);
				store.Save();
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
					if (loading == null && game == null && (Leonida.Chosen(store) || SandBar.Chosen(store)))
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
				cliStarted = true;
				Play();
			}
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
				try
				{
					if (Leonida.There(store))
					{
						Leonida.ImportMenu(store);
					}
					if (SandBar.There(store))
					{
						SandBar.Import(store);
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
			bool flag2 = SandBar.Chosen(store);
			bool flag3 = Leonida.Chosen(store) || flag2;
			if (flag3 && Leonida.Normalize(store, card))
			{
				store.Save();
			}
			string[] array2 = (flag3 ? Leonida.Keys : GraphicsKeys);
			foreach (string key in array2)
			{
				if (flag2 && Array.IndexOf(SandBar.Hidden, key) >= 0)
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
						current = Leonida.Effective(store, card, key),
						enabled = (!(key == "lx_fg") || !(Leonida.Get(store, "lx_rt") == "on")),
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
						disabled = new List<string>(),
						current = store.Get(opt.Key, opt.Otherwise),
						enabled = ((opt.Key != "dlss" && opt.Key != "dlss_preset") || flag),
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
			CoreWebView2 coreWebView = browser.CoreWebView2;
			JavaScriptSerializer javaScriptSerializer = json;
			string language = store.Get("launcher_language", "");
			string path = text;
			bool installed = File.Exists(text);
			string cache;
			if (SandBar.Chosen(store))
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
				about = About(),
				phase = phase,
				current = current,
				maximum = maximum,
				metric = metric,
				counters = counters,
				canSkip = canSkip,
				options = dictionary,
				status = status.Text,
				update = updateInfo
			}));
		}

		// A newer release on GitHub, looked for once per start (off the UI thread); one the player put off is not
		// offered again.
		private void CheckUpdate()
		{
			if (store.Get("update_check", "on") == "off")
			{
				return;
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				Updater.Release r = null;
				try
				{
					r = Updater.Check(store);
				}
				catch (Exception ex)
				{
					Updater.Log("check failed: " + ex.Message);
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
			if (updateInfo != null && (string)updateInfo["phase"] == "downloading")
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
			string text;
			if (flag2)
			{
				text = SandBar.Exe(store);
			}
			else
			{
				text = (flag ? Path.Combine(Leonida.Dir(store), "target", "diag", "leonida.exe") : victory);
			}
			key = store.Get("engine", "leonida") + "|" + text + "|" + (File.Exists(text) ? File.GetLastWriteTimeUtc(text).Ticks.ToString() : "");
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
			if (flag2)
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
			if (flag2)
			{
				kind = "sandbar";
			}
			else
			{
				kind = (flag ? "leonida" : "foxhound");
			}
			return new { launcher, base_, engine, kind };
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
				Leonida.ImportMenu(store);
				Leonida.MarkMenu(store);
			}
			catch (Exception)
			{
			}
			string fidelityDir = Path.Combine(here, "fidelityfx");
			Dictionary<string, string> env;
			string text = Leonida.Command(store, card, exe, fidelityDir, out env);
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
							Leonida.ImportMenu(store);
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

		private void PlaySandBar(string exe)
		{
			string flag = Path.Combine(Store.Dir, "sandbar-relaunch.flag");
			try
			{
				if (File.Exists(flag))
				{
					File.Delete(flag);
				}
				File.WriteAllText(SandBar.RelaunchScript, "Set-Content -LiteralPath '" + flag.Replace("'", "''") + "' -Value restart\r\n", new UTF8Encoding(true));
			}
			catch (Exception)
			{
			}
			try
			{
				SandBar.Import(store);
			}
			catch (Exception)
			{
			}
			try
			{
				SandBar.Write(store, card);
			}
			catch (Exception ex3)
			{
				status.Text = "SandBar's settings file was not written: " + ex3.Message;
			}
			try
			{
				SandBar.PlaceMfg(store, card);
			}
			catch (Exception)
			{
			}
			Dictionary<string, string> env;
			string text = SandBar.Arguments(store, card, exe, Path.Combine(here, "fidelityfx"), out env);
			string text2 = SandBar.Exe(store);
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
				KillSandBar();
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
			string logFile = Path.Combine(Store.LogDir, "sandbar-start-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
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
					string data = e.Data;
					Match match;
					if (data.StartsWith("Preloading shaders", StringComparison.Ordinal))
					{
						Stage("Preparing shaders", "", -1, 0);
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
					else if (data.StartsWith("Shaders preloaded", StringComparison.Ordinal) || data.StartsWith("The preload stopped", StringComparison.Ordinal))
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
						try
						{
							SandBar.Import(store);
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
						string text3 = (cancelled ? "Cancelled." : (flag2 ? "Restarting with the F1 menu's settings..." : (sandbarShown ? ("The title ended (code " + num + ").") : ("SandBar stopped before the game started: see " + Path.GetFileName(logFile) + " under Logs."))));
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
				BackToLauncher("SandBar could not be started: " + ex5.Message);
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
				using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name = 'victory.exe'"))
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
