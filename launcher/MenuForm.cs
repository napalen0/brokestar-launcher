using System;
using System.Drawing;
using System.Windows.Forms;

namespace Foxhound
{
	internal class MenuForm : ScaledForm
	{
		private readonly OptionsPanel panel;

		private readonly Label waiting;

		public event Action Back;

		public event Action Restart;

		public event Action Quit;

		public event Action<Opt> Changed;

		public MenuForm(Store store, Card card)
		{
			Text = "Foxhound settings";
			FormBorderStyle = FormBorderStyle.None;
			ShowInTaskbar = false;
			TopMost = true;
			KeyPreview = true;
			StartPosition = FormStartPosition.Manual;
			BackColor = Theme.Back;
			AutoScaleMode = AutoScaleMode.None;
			ClientSize = new Size(680, 520);
			Padding = new Padding(1);
			Label label = Theme.Label("Settings", Theme.Head, Theme.Text);
			label.Location = new Point(28, 20);
			Label label2 = Theme.Label("F1 or Esc: back to the game. The game keeps running behind this menu.", Theme.Small, Theme.Dim);
			label2.Location = new Point(30, 58);
			panel = new OptionsPanel(store, card, true, 624);
			panel.Location = new Point(28, 88);
			OptionsPanel optionsPanel = panel;
			Action<Opt> value = (Opt o) =>
			{
				Count();
				if (Changed != null)
				{
					Changed(o);
				}
			};
			optionsPanel.Changed += value;
			waiting = Theme.Label("", Theme.Small, Theme.Accent);
			waiting.Location = new Point(30, 88 + panel.Height + 2);
			Label label3 = Theme.Label("Game folder, Streamline folder and further switches: in the launcher window, after quitting.", Theme.Small, Theme.Dim);
			label3.Location = new Point(30, 88 + panel.Height + 22);
			int num = 88 + panel.Height + 52;
			Button button = Theme.Button("Back to the game", true);
			button.Location = new Point(28, num);
			button.Width = 160;
			Button button2 = Theme.Button("Controls", false);
			button2.Location = new Point(198, num);
			button2.Width = 130;
			button2.Click += (object param0, EventArgs param1) =>
			{
				using (ControlsForm controlsForm = new ControlsForm(true))
				{
					controlsForm.ShowDialog(this);
				}
			};
			button.Click += (object param0, EventArgs param1) =>
			{
				if (Back != null)
				{
					Back();
				}
			};
			Button button3 = Theme.Button("Restart the game", false);
			button3.Location = new Point(338, num);
			button3.Width = 150;
			button3.Click += (object param0, EventArgs param1) =>
			{
				if (Ask("Restart the game now?\n\nSettings marked \"after restart\" take effect. Progress since the title's last save is lost.") && Restart != null)
				{
					Restart();
				}
			};
			Button button4 = Theme.Button("Quit the game", false);
			button4.Location = new Point(498, num);
			button4.Width = 154;
			button4.Click += (object param0, EventArgs param1) =>
			{
				if (Ask("Quit the game?\n\nProgress since the title's last save is lost.") && Quit != null)
				{
					Quit();
				}
			};
			Controls.AddRange(new Control[9] { label, label2, panel, waiting, label3, button, button2, button3, button4 });
			ClientSize = new Size(680, num + 34 + 26);
			KeyDown += (object sender, KeyEventArgs e) =>
			{
				if ((e.KeyCode == Keys.Escape || e.KeyCode == Keys.F1) && Back != null)
				{
					Back();
				}
			};
			Paint += (object sender, PaintEventArgs e) =>
			{
				using (Pen pen = new Pen(Theme.Accent))
				{
					e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
				}
			};
			Count();
		}

		private bool Ask(string text)
		{
			return MessageBox.Show(this, text, "Foxhound", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
		}

		private void Count()
		{
			int num = panel.WaitingForRestart();
			Label label = waiting;
			string text;
			switch (num)
			{
			default:
				text = num + " changed settings take effect after a restart of the game.";
				break;
			case 1:
				text = "1 changed setting takes effect after a restart of the game.";
				break;
			case 0:
				text = "";
				break;
			}
			label.Text = text;
		}

		public void Refill()
		{
			panel.Fill();
			Count();
		}
	}
}
