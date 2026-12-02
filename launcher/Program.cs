using System;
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
			bool createdNew;
			using (new Mutex(true, "FoxhoundLauncher-7c1e", out createdNew))
			{
				if (!createdNew)
				{
					MessageBox.Show("Brokestar Launcher is running already (press F1 in the game for its settings).", "Brokestar Launcher", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				}
				else
				{
					Application.Run(new MainForm(args));
				}
			}
		}
	}
}
