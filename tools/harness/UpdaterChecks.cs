using System;
using System.IO;
using System.IO.Compression;

namespace Foxhound
{
	internal static class UpdaterChecks
	{
		internal static void Run()
		{
			string here = Path.Combine(Path.GetTempPath(), "Brokestar-update-test-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(here);
			try
			{
				string exe = Path.Combine(here, Updater.Exe);
				string old = exe + ".old";
				string list = Path.Combine(here, ".update-old.txt");
				string zip = Path.Combine(here, "release.zip");
				string added = Path.Combine(here, "added.txt");
				File.WriteAllText(exe, "running");
				Package(zip, "installed");
				Updater.Install(zip, here);
				string pending = File.ReadAllText(list);
				Package(zip, "next", true);

				// The previous launcher is still running from .old. A failure to publish the
				// replacement cleanup list must roll back the entire second install.
				using (File.OpenRead(old))
				{
					using (File.OpenRead(list))
					{
						bool failed = false;
						try { Updater.Install(zip, here); }
						catch (IOException) { failed = true; }
						catch (UnauthorizedAccessException) { failed = true; }
						Check(failed && File.ReadAllText(exe) == "installed" && !File.Exists(added));
						Check(File.ReadAllText(list) == pending && File.ReadAllText(old) == "running");
						Check(Directory.GetFiles(here, "*.old").Length == 1);
					}
					// Retry with only the running file locked. Both backups must be tracked.
					Updater.Install(zip, here);
					Check(File.ReadAllText(exe) == "next" && File.Exists(added));
					Check(Directory.GetFiles(here, "*.old").Length == 2);
					Updater.CleanUp(here);
					Check(File.Exists(list) && File.ReadAllText(old) == "running");
					Check(Directory.GetFiles(here, "*.old").Length == 1);
				}
				Updater.CleanUp(here);
				Check(!File.Exists(list) && Directory.GetFiles(here, "*.old").Length == 0);
				Check(File.ReadAllText(exe) == "next" && !Directory.Exists(Path.Combine(here, ".update")));
				Console.WriteLine("Locked previous launcher, rollback, retry and deferred cleanup checks passed.");
			}
			finally { Directory.Delete(here, true); }
		}

		private static void Package(string zip, string version, bool addFile = false)
		{
			using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
			{
				using (var writer = new StreamWriter(archive.CreateEntry(Updater.Exe).Open()))
					writer.Write(version);
				if (addFile) archive.CreateEntry("added.txt");
			}
		}

		private static void Check(bool success, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
		{
			if (!success) throw new InvalidOperationException("Updater regression at line " + line);
		}
	}
}
