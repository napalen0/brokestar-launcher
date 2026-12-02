using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Foxhound
{
	internal static class Scaling
	{
		private static readonly float screen = ScreenDpi();

		public static readonly float Dpi = ((TestDpi() > 0f) ? TestDpi() : screen);

		private static float ScreenDpi()
		{
			try
			{
				using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
				{
					return (graphics.DpiX > 0f) ? graphics.DpiX : 96f;
				}
			}
			catch (Exception)
			{
				return 96f;
			}
		}

		private static float TestDpi()
		{
			string environmentVariable = Environment.GetEnvironmentVariable("FOXHOUND_TEST_DPI");
			float result;
			return (environmentVariable != null && float.TryParse(environmentVariable, NumberStyles.Float, CultureInfo.InvariantCulture, out result) && result >= 72f && result <= 480f) ? result : 0f;
		}

		public static Font Font(string name, float points)
		{
			return new Font(name, points * Dpi / screen);
		}

		public static void Fit(Form f)
		{
			float num = Dpi / 96f;
			if (!(Math.Abs(num - 1f) < 0.01f))
			{
				Point location = f.Location;
				Size clientSize = f.ClientSize;
				f.Scale(new SizeF(num, num));
				f.Location = location;
				Size autoScrollMinSize = new Size((int)Math.Round((float)clientSize.Width * num), (int)Math.Round((float)clientSize.Height * num));
				Rectangle workingArea = Screen.FromPoint(location).WorkingArea;
				int num2 = f.Width - f.ClientSize.Width;
				int num3 = f.Height - f.ClientSize.Height;
				if (autoScrollMinSize.Width + num2 > workingArea.Width || autoScrollMinSize.Height + num3 > workingArea.Height)
				{
					f.Size = new Size(Math.Min(autoScrollMinSize.Width + num2, workingArea.Width), Math.Min(autoScrollMinSize.Height + num3, workingArea.Height));
					f.AutoScroll = true;
					f.AutoScrollMinSize = autoScrollMinSize;
				}
			}
		}
	}
}
