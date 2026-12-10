// Brokestar Launcher's installer (2026-12-10): one exe with the release zip inside (resource "payload.zip", the same
// zip the launcher updates itself from, Updater.cs). It unpacks it into a folder of the player's choice, by default
// %LOCALAPPDATA%\Programs\Brokestar Launcher: a folder of the player's own, so the launcher's updates from GitHub
// can replace its files without administrator rights. Shortcuts on the desktop and in the Start menu, an entry in
// Windows' installed apps (this user's), and an uninstaller beside the launcher.
//   "Brokestar-Launcher-1.4-Setup.exe"            the window
//   "...-Setup.exe" /S [/D=<folder>]              silent
// Built by build-setup.ps1 (the .NET Framework's csc, C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Brokestar Launcher Setup")]
[assembly: AssemblyProduct("Brokestar Launcher")]

namespace BrokestarSetup
{
    internal static class Setup
    {
        const string Exe = "Brokestar Launcher.exe";
        const string Name = "Brokestar Launcher";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BrokestarLauncher";

        static string Version
        {
            get
            {
                var a = (AssemblyInformationalVersionAttribute[])Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                return a.Length > 0 ? a[0].InformationalVersion : "";
            }
        }

        static string DefaultFolder
        {
            get
            {
                // An earlier install's folder (its uninstall entry), else the per-user programs folder.
                using (var k = Registry.CurrentUser.OpenSubKey(UninstallKey))
                {
                    string had = k != null ? k.GetValue("InstallLocation") as string : null;
                    if (!string.IsNullOrEmpty(had)) return had;
                }
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Name);
            }
        }

        [STAThread]
        static int Main(string[] args)
        {
            bool silent = false;
            string folder = null;
            foreach (string a in args)
            {
                if (a.Equals("/S", StringComparison.OrdinalIgnoreCase)) silent = true;
                else if (a.StartsWith("/D=", StringComparison.OrdinalIgnoreCase)) folder = a.Substring(3).Trim('"');
            }
            if (silent)
            {
                try { Install(folder ?? DefaultFolder, null); return 0; }
                catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
            }
            Application.EnableVisualStyles();
            Application.Run(new Window(folder ?? DefaultFolder));
            return 0;
        }

        // The launcher may be running (an update over an install): it is asked to close first.
        static void CloseLauncher(string folder)
        {
            string exe = Path.GetFullPath(Path.Combine(folder, Exe));
            foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe)))
            {
                try
                {
                    if (!string.Equals(p.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase)) continue;
                    p.CloseMainWindow();
                    if (!p.WaitForExit(8000)) { p.Kill(); p.WaitForExit(5000); }
                }
                catch (Exception) { }
            }
        }

        public static void Install(string folder, Action<int, string> progress)
        {
            folder = Path.GetFullPath(folder);
            Directory.CreateDirectory(folder);
            CloseLauncher(folder);
            var files = new List<string>();
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
            {
                if (s == null) throw new InvalidDataException("This installer carries no launcher.");
                using (var zip = new ZipArchive(s, ZipArchiveMode.Read))
                {
                    int n = 0, all = zip.Entries.Count;
                    foreach (ZipArchiveEntry e in zip.Entries)
                    {
                        n++;
                        string rel = e.FullName.Replace('/', '\\');
                        if (rel.Length == 0 || rel.EndsWith("\\")) continue;
                        string to = Path.GetFullPath(Path.Combine(folder, rel));
                        if (!to.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase)) continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(to));
                        // A file in use (a running game's DLL) is moved aside, as the launcher's updater does.
                        if (File.Exists(to))
                        {
                            try { File.Delete(to); }
                            catch (Exception)
                            {
                                string old = to + ".old";
                                if (File.Exists(old)) File.Delete(old);
                                File.Move(to, old);
                            }
                        }
                        e.ExtractToFile(to, true);
                        files.Add(rel);
                        if (progress != null) progress(n * 100 / Math.Max(all, 1), rel);
                    }
                }
            }
            string exe = Path.Combine(folder, Exe);
            if (!File.Exists(exe)) throw new InvalidDataException("The launcher was not unpacked.");
            File.WriteAllLines(Path.Combine(folder, "installed-files.txt"), files.ToArray(), new UTF8Encoding(false));
            WriteUninstaller(folder);
            Shortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk"), exe, folder);
            string menu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name);
            Directory.CreateDirectory(menu);
            Shortcut(Path.Combine(menu, Name + ".lnk"), exe, folder);
            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", Name);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", "Brokestar");
                k.SetValue("DisplayIcon", exe);
                k.SetValue("InstallLocation", folder);
                k.SetValue("URLInfoAbout", "https://github.com/napalen0/brokestar-launcher");
                k.SetValue("UninstallString", "\"" + Path.Combine(folder, "uninstall.cmd") + "\"");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        // uninstall.cmd: the installed files (installed-files.txt) and the shortcuts and the entry go; what the
        // launcher and the game made since (saves, caches, settings) stays in the folder.
        static void WriteUninstaller(string folder)
        {
            string text = "@echo off\r\n"
                + "setlocal\r\n"
                + "cd /d \"%~dp0\"\r\n"
                + "echo Brokestar Launcher will be removed. Saves, caches and settings in this folder are kept.\r\n"
                + "choice /M \"Remove it\"\r\n"
                + "if errorlevel 2 exit /b 1\r\n"
                + "taskkill /IM \"" + Exe + "\" /F >nul 2>&1\r\n"
                + "for /f \"usebackq delims=\" %%f in (\"installed-files.txt\") do del /f /q \"%%f\" >nul 2>&1\r\n"
                + "del /f /q \"installed-files.txt\" >nul 2>&1\r\n"
                + "del /f /q \"%USERPROFILE%\\Desktop\\" + Name + ".lnk\" >nul 2>&1\r\n"
                + "rmdir /s /q \"%APPDATA%\\Microsoft\\Windows\\Start Menu\\Programs\\" + Name + "\" >nul 2>&1\r\n"
                + "reg delete \"HKCU\\" + UninstallKey + "\" /f >nul 2>&1\r\n"
                + "echo Done.\r\n"
                + "(goto) 2>nul & del /f /q \"%~f0\"\r\n";
            File.WriteAllText(Path.Combine(folder, "uninstall.cmd"), text, Encoding.ASCII);
        }

        static void Shortcut(string lnk, string target, string dir)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(t);
                object link = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                Type lt = link.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { target });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { dir });
                lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { target + ",0" });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            catch (Exception) { }
        }

        sealed class Window : Form
        {
            readonly TextBox where = new TextBox();
            readonly Button browse = new Button(), go = new Button();
            readonly ProgressBar bar = new ProgressBar();
            readonly Label status = new Label();
            readonly CheckBox start = new CheckBox();

            public Window(string folder)
            {
                Text = Name + " " + Version + " Setup";
                try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                StartPosition = FormStartPosition.CenterScreen;
                ClientSize = new Size(520, 190);
                Font = new Font("Segoe UI", 9f);
                var title = new Label { Text = "Install " + Name + " " + Version, Font = new Font("Segoe UI", 13f, FontStyle.Bold), Location = new Point(16, 12), AutoSize = true };
                var hint = new Label { Text = "Folder (your own, so the launcher can update itself from GitHub):", Location = new Point(16, 48), AutoSize = true };
                where.Text = folder;
                where.SetBounds(16, 70, 400, 24);
                browse.Text = "Browse…";
                browse.SetBounds(424, 69, 80, 26);
                browse.Click += delegate
                {
                    using (var d = new FolderBrowserDialog { SelectedPath = where.Text, ShowNewFolderButton = true })
                    {
                        if (d.ShowDialog(this) == DialogResult.OK) where.Text = Path.Combine(d.SelectedPath, d.SelectedPath.EndsWith(Name) ? "" : Name);
                    }
                };
                bar.SetBounds(16, 108, 488, 16);
                status.SetBounds(16, 128, 488, 18);
                status.AutoEllipsis = true;
                start.Text = "Start the launcher";
                start.Checked = true;
                start.SetBounds(16, 154, 200, 24);
                go.Text = "Install";
                go.SetBounds(404, 150, 100, 30);
                go.Click += delegate { Run(); };
                AcceptButton = go;
                Controls.AddRange(new Control[] { title, hint, where, browse, bar, status, start, go });
            }

            void Run()
            {
                string folder = where.Text.Trim();
                if (folder.Length == 0) return;
                go.Enabled = browse.Enabled = where.Enabled = false;
                var worker = new Thread(() =>
                {
                    try
                    {
                        Install(folder, (p, f) => BeginInvoke((Action)(() => { bar.Value = Math.Min(p, 100); status.Text = f; })));
                        BeginInvoke((Action)(() =>
                        {
                            status.Text = "Installed in " + folder;
                            if (start.Checked)
                            {
                                try { Process.Start(new ProcessStartInfo(Path.Combine(folder, Exe)) { WorkingDirectory = folder }); } catch (Exception) { }
                            }
                            Close();
                        }));
                    }
                    catch (Exception e)
                    {
                        BeginInvoke((Action)(() =>
                        {
                            MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            go.Enabled = browse.Enabled = where.Enabled = true;
                        }));
                    }
                });
                worker.IsBackground = true;
                worker.Start();
            }
        }
    }
}
