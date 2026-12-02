using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Foxhound
{
	internal static class Program
	{
		[STAThread]
		private static void Main(string[] args)
		{
			Native.SetProcessDPIAware();
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			bool updated = Array.IndexOf(args, "--updated") >= 0;
			bool createdNew;
			using (Mutex mutex = new Mutex(true, "FoxhoundLauncher-7c1e", out createdNew))
			{
				// Started by the launcher it updates (Updater.cs): that one is closing, wait for it.
				if (!createdNew && updated)
				{
					try
					{
						createdNew = mutex.WaitOne(15000);
					}
					catch (AbandonedMutexException)
					{
						createdNew = true;
					}
				}
				if (!createdNew)
				{
					MessageBox.Show("Brokestar Launcher is running already (press F1 in the game for its settings).", "Brokestar Launcher", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
					return;
				}
				Updater.CleanUp(Path.GetDirectoryName(Application.ExecutablePath));
				Application.Run(new MainForm(Array.FindAll(args, (string a) => a != "--updated")));
			}
		}
	}
}
