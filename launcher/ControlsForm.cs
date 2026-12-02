using System;
using System.Drawing;
using System.Windows.Forms;

namespace Foxhound
{
	internal class ControlsForm : ScaledForm
	{
		private readonly ControlSet set = ControlSet.Load();

		private readonly Button[] cells = new Button[48];

		private readonly Label hint;

		private readonly CheckBox mouse;

		private readonly CheckBox invert;

		private readonly NumericUpDown sensitivity;

		private Button listening;

		private bool justBound;

		private bool filling;

		public ControlsForm(bool overGame)
		{
			Text = "Foxhound controls";
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			ShowInTaskbar = false;
			TopMost = overGame;
			KeyPreview = true;
			StartPosition = FormStartPosition.CenterParent;
			BackColor = Theme.Back;
			ForeColor = Theme.Text;
			Font = Theme.Body;
			AutoScaleMode = AutoScaleMode.None;
			Label label = Theme.Label("Controls: keyboard and mouse", Theme.Head, Theme.Text);
			label.Location = new Point(24, 16);
			hint = Theme.Label("Click a key, then press a key or a mouse button for it. Delete clears it. A gamepad works beside these.", Theme.Small, Theme.Dim);
			hint.Location = new Point(26, 54);
			Controls.AddRange(new Control[2] { label, hint });
			for (int i = 0; i < 24; i++)
			{
				int num = i / 12;
				int num2 = i % 12;
				int num3 = 24 + num * 440;
				int num4 = 84 + num2 * 32;
				Label label2 = Theme.Label(ControlSet.Labels[i], Theme.Body, Theme.Text);
				label2.Location = new Point(num3, num4 + 6);
				Controls.Add(label2);
				for (int j = 0; j < 2; j++)
				{
					Button button = Theme.Button("", false);
					button.Height = 28;
					button.Width = 118;
					button.Location = new Point(num3 + 170 + j * 126, num4);
					button.Tag = 2 * i + j;
					button.Click += (object sender, EventArgs e) =>
					{
						Clicked((Button)sender);
					};
					button.MouseDown += (object sender, MouseEventArgs e) =>
					{
						Pressed((Button)sender, e);
					};
					cells[2 * i + j] = button;
					Controls.Add(button);
				}
			}
			int num5 = 482;
			mouse = new CheckBox();
			mouse.Text = "The mouse turns the camera (the cursor is hidden over the game)";
			mouse.AutoSize = true;
			mouse.ForeColor = Theme.Text;
			mouse.Location = new Point(26, num5);
			mouse.CheckedChanged += (object param0, EventArgs param1) =>
			{
				if (!filling)
				{
					set.Mouse = mouse.Checked;
					set.Save();
				}
			};
			Label label3 = Theme.Label("Sensitivity", Theme.Body, Theme.Text);
			label3.Location = new Point(26, num5 + 34);
			sensitivity = new NumericUpDown();
			sensitivity.DecimalPlaces = 1;
			sensitivity.Increment = 0.1m;
			sensitivity.Minimum = 0.1m;
			sensitivity.Maximum = 5m;
			sensitivity.Width = 70;
			sensitivity.Location = new Point(110, num5 + 31);
			sensitivity.ValueChanged += (object param0, EventArgs param1) =>
			{
				if (!filling)
				{
					set.Sensitivity = (double)sensitivity.Value;
					set.Save();
				}
			};
			invert = new CheckBox();
			invert.Text = "Invert vertical";
			invert.AutoSize = true;
			invert.ForeColor = Theme.Text;
			invert.Location = new Point(210, num5 + 33);
			invert.CheckedChanged += (object param0, EventArgs param1) =>
			{
				if (!filling)
				{
					set.InvertY = invert.Checked;
					set.Save();
				}
			};
			Button button2 = Theme.Button("Defaults", false);
			button2.Width = 120;
			button2.Location = new Point(650, num5 + 26);
			button2.Click += (object param0, EventArgs param1) =>
			{
				set.Reset();
				set.Save();
				Fill();
			};
			Button button3 = Theme.Button("Done", true);
			button3.Width = 120;
			button3.Location = new Point(784, num5 + 26);
			button3.Click += (object param0, EventArgs param1) =>
			{
				Close();
			};
			Controls.AddRange(new Control[6] { mouse, label3, sensitivity, invert, button2, button3 });
			ClientSize = new Size(928, num5 + 26 + 34 + 20);
			Fill();
		}

		private void Fill()
		{
			filling = true;
			for (int i = 0; i < 48; i++)
			{
				cells[i].Text = ControlSet.KeyName(set.Keys[i]);
			}
			mouse.Checked = set.Mouse;
			sensitivity.Value = Math.Max(sensitivity.Minimum, Math.Min(sensitivity.Maximum, (decimal)set.Sensitivity));
			invert.Checked = set.InvertY;
			filling = false;
		}

		private void Clicked(Button b)
		{
			if (justBound)
			{
				justBound = false;
				return;
			}
			if (listening != null)
			{
				listening.Text = ControlSet.KeyName(set.Keys[(int)listening.Tag]);
			}
			listening = b;
			b.Text = "press a key...";
		}

		private void Pressed(Button b, MouseEventArgs e)
		{
			if (listening != null)
			{
				int num = ((e.Button == MouseButtons.Left) ? 1 : ((e.Button == MouseButtons.Right) ? 2 : ((e.Button == MouseButtons.Middle) ? 4 : ((e.Button == MouseButtons.XButton1) ? 5 : ((e.Button == MouseButtons.XButton2) ? 6 : 0)))));
				if (num != 0)
				{
					justBound = e.Button == MouseButtons.Left;
					Bind(num);
				}
			}
		}

		private void Bind(int vk)
		{
			int num = (int)listening.Tag;
			set.Keys[num] = vk;
			set.Save();
			listening.Text = ControlSet.KeyName(vk);
			listening = null;
			string text = "";
			for (int i = 0; i < 48; i++)
			{
				if (vk != 0 && i != num && set.Keys[i] == vk)
				{
					text = text + ((text.Length > 0) ? ", " : "") + ControlSet.Labels[i / 2];
				}
			}
			hint.Text = ((text.Length > 0) ? (ControlSet.KeyName(vk) + " is also: " + text + ".") : "Saved.");
		}

		protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
		{
			if (listening != null)
			{
				Keys keys = keyData & Keys.KeyCode;
				if (keys == Keys.F1 || keys == Keys.F2)
				{
					hint.Text = "F1 and F2 belong to the launcher (settings, frame capture).";
					return true;
				}
				Bind((int)((keys != Keys.Delete) ? (keys & (Keys.F16 | Keys.F17)) : Keys.None));
				return true;
			}
			return base.ProcessCmdKey(ref msg, keyData);
		}
	}
}
