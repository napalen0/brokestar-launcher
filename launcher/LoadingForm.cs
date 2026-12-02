using System;
using System.Drawing;
using System.Windows.Forms;

namespace Foxhound
{
	internal class LoadingForm : ScaledForm
	{
		private readonly Label stage;

		private readonly Label detail;

		private readonly ProgressBar bar;

		private readonly Button skip;

		public event Action Cancelled;

		public event Action Skipped;

		public LoadingForm()
		{
			Text = "Foxhound";
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			ControlBox = false;
			StartPosition = FormStartPosition.CenterScreen;
			BackColor = Theme.Back;
			AutoScaleMode = AutoScaleMode.None;
			ClientSize = new Size(560, 236);
			Label label = Theme.Label("Getting ready", Theme.Head, Theme.Text);
			label.Location = new Point(24, 18);
			stage = Theme.Label("", Theme.Body, Theme.Text);
			stage.Location = new Point(26, 66);
			bar = new ProgressBar();
			bar.Location = new Point(26, 94);
			bar.Size = new Size(508, 14);
			bar.Style = ProgressBarStyle.Marquee;
			bar.MarqueeAnimationSpeed = 25;
			detail = new Label();
			detail.Font = Theme.Small;
			detail.ForeColor = Theme.Dim;
			detail.Location = new Point(26, 114);
			detail.Size = new Size(508, 66);
			Button button = Theme.Button("Cancel", false);
			button.Location = new Point(444, 186);
			button.Width = 90;
			EventHandler value = (object param0, EventArgs param1) =>
			{
				if (Cancelled != null)
				{
					Cancelled();
				}
			};
			button.Click += value;
			skip = Theme.Button("Skip: compile while playing", false);
			skip.Location = new Point(236, 186);
			skip.Width = 198;
			skip.Visible = false;
			skip.Click += (object param0, EventArgs param1) =>
			{
				skip.Enabled = false;
				if (Skipped != null)
				{
					Skipped();
				}
			};
			Controls.AddRange(new Control[6] { label, stage, bar, detail, skip, button });
		}

		public void CanSkip(bool can)
		{
			skip.Visible = can;
			skip.Enabled = can;
		}

		public void Show_(string stageText, string detailText, int done, int total)
		{
			stage.Text = stageText;
			detail.Text = detailText;
			if (total > 0 && done >= 0)
			{
				bar.Style = ProgressBarStyle.Continuous;
				bar.Maximum = total;
				bar.Value = Math.Min(done, total);
			}
			else
			{
				bar.Style = ProgressBarStyle.Marquee;
			}
		}
	}
}
