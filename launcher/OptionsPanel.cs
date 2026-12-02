using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Foxhound
{
	internal class OptionsPanel : Panel
	{
		private readonly Store store;

		private readonly Card card;

		private readonly Opt[] options;

		private readonly Dictionary<string, ComboBox> boxes = new Dictionary<string, ComboBox>();

		private readonly Dictionary<string, string> atStart = new Dictionary<string, string>();

		private bool filling;

		public Label Hint;

		public event Action<Opt> Changed;

		public OptionsPanel(Store store, Card card, bool menu, int width)
		{
			this.store = store;
			this.card = card;
			options = Settings.Options(card);
			BackColor = Theme.Back;
			Width = width;
			int num = 0;
			int num2 = 130;
			int num3 = (menu ? 96 : 0);
			Opt[] array = options;
			foreach (Opt opt in array)
			{
				Label label = Theme.Label(opt.Label, Theme.Body, Theme.Text);
				label.Location = new Point(0, num + 5);
				Controls.Add(label);
				ComboBox comboBox = new ComboBox();
				comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
				comboBox.FlatStyle = FlatStyle.Flat;
				comboBox.BackColor = Theme.Panel;
				comboBox.ForeColor = Theme.Text;
				comboBox.Font = Theme.Body;
				comboBox.Location = new Point(num2, num);
				comboBox.Width = width - num2 - num3 - (menu ? 10 : 0);
				comboBox.Items.AddRange(opt.Names);
				comboBox.Tag = opt;
				comboBox.SelectedIndexChanged += OnPick;
				comboBox.Enter += (object sender, EventArgs e) =>
				{
					ShowHint((Opt)((ComboBox)sender).Tag);
				};
				Controls.Add(comboBox);
				boxes[opt.Key] = comboBox;
				if (menu)
				{
					Label label2 = Theme.Label(opt.Live ? "at once" : "after restart", Theme.Small, opt.Live ? Theme.Good : Theme.Accent);
					label2.Location = new Point(width - num3, num + 6);
					Controls.Add(label2);
				}
				num += 32;
			}
			Hint = new Label();
			Hint.Font = Theme.Small;
			Hint.ForeColor = Theme.Dim;
			Hint.BackColor = Theme.Back;
			Hint.Location = new Point(0, num + 4);
			Hint.Size = new Size(width, 64);
			Controls.Add(Hint);
			Height = num + 72;
			Fill();
			array = options;
			foreach (Opt opt in array)
			{
				atStart[opt.Key] = store.Get(opt.Key, opt.Otherwise);
			}
		}

		public void PickValue(string key, string value)
		{
			ComboBox value2;
			if (boxes.TryGetValue(key, out value2) && value2.Enabled)
			{
				int num = Array.IndexOf(((Opt)value2.Tag).Values, value);
				if (num >= 0)
				{
					value2.SelectedIndex = num;
				}
			}
		}

		public void Fill()
		{
			filling = true;
			Opt[] array = options;
			foreach (Opt opt in array)
			{
				ComboBox comboBox = boxes[opt.Key];
				int num = Array.IndexOf(opt.Values, store.Get(opt.Key, opt.Otherwise));
				comboBox.SelectedIndex = ((num < 0) ? Array.IndexOf(opt.Values, opt.Otherwise) : num);
			}
			bool enabled = Settings.DlssUsable(store, card);
			boxes["dlss"].Enabled = enabled;
			boxes["dlss_preset"].Enabled = enabled;
			boxes["framegen"].Enabled = true;
			boxes["build"].Enabled = Settings.DiagThere();
			filling = false;
		}

		public int WaitingForRestart()
		{
			int num = 0;
			Opt[] array = options;
			foreach (Opt opt in array)
			{
				if (!opt.Live && atStart[opt.Key] != store.Get(opt.Key, opt.Otherwise))
				{
					num++;
				}
			}
			return num;
		}

		private void ShowHint(Opt o)
		{
			string text = "";
			if ((o.Key == "dlss" && !Settings.DlssUsable(store, card)) || (o.Key == "framegen" && !Settings.DlssUsable(store, card) && store.Get("framegen", "0") != "lossless"))
			{
				if (Settings.SeriesS(store))
				{
					text = " (Not with the Series S profile.)";
				}
				else
				{
					text = ((!card.Nvidia && card.Gb > 0.0) ? " (No NVIDIA card found.)" : " (Set the Streamline folder in the launcher window first.)");
				}
			}
			Hint.Text = o.Hint + text;
		}

		private void OnPick(object sender, EventArgs e)
		{
			if (filling)
			{
				return;
			}
			ComboBox comboBox = (ComboBox)sender;
			Opt opt = (Opt)comboBox.Tag;
			if (comboBox.SelectedIndex >= 0)
			{
				store.Set(opt.Key, opt.Values[comboBox.SelectedIndex]);
				string text = store.Get("framegen", "0");
				string text2 = store.Get("dlss", "balanced");
				if (opt.Key == "framegen" && text.StartsWith("mfg", StringComparison.Ordinal) && text2 == "off")
				{
					store.Set("dlss", "balanced");
				}
				if (opt.Key == "framegen" && (text == "fsr" || text == "lossless") && (text2 == "quality" || text2 == "dlaa"))
				{
					store.Set("dlss", "balanced");
				}
				store.Save();
				Fill();
				ShowHint(opt);
				if (Changed != null)
				{
					Changed(opt);
				}
			}
		}
	}
}
