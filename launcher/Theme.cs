using System.Drawing;
using System.Windows.Forms;

namespace Foxhound
{
	internal static class Theme
	{
		public static readonly Color Back = Color.FromArgb(24, 26, 31);

		public static readonly Color Panel = Color.FromArgb(34, 37, 44);

		public static readonly Color Text = Color.FromArgb(232, 234, 238);

		public static readonly Color Dim = Color.FromArgb(160, 166, 178);

		public static readonly Color Accent = Color.FromArgb(232, 142, 48);

		public static readonly Color Good = Color.FromArgb(120, 200, 130);

		public static readonly Font Body = Scaling.Font("Segoe UI", 9.5f);

		public static readonly Font Small = Scaling.Font("Segoe UI", 8.5f);

		public static readonly Font Head = Scaling.Font("Segoe UI Semibold", 17f);

		public static Button Button(string text, bool accent)
		{
			Button button = new Button();
			button.Text = text;
			button.FlatStyle = FlatStyle.Flat;
			button.FlatAppearance.BorderColor = (accent ? Accent : Color.FromArgb(70, 75, 88));
			button.BackColor = (accent ? Accent : Panel);
			button.ForeColor = (accent ? Color.Black : Text);
			button.Font = (accent ? Scaling.Font("Segoe UI Semibold", 10.5f) : Body);
			button.Height = 34;
			return button;
		}

		public static Label Label(string text, Font font, Color color)
		{
			Label label = new Label();
			label.Text = text;
			label.Font = font;
			label.ForeColor = color;
			label.BackColor = Color.Transparent;
			label.AutoSize = true;
			return label;
		}
	}
}
