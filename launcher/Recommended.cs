using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Foxhound
{
	internal static class Recommended
	{
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct DevMode
		{
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
			public string DeviceName;

			public short SpecVersion;

			public short DriverVersion;

			public short Size;

			public short DriverExtra;

			public int Fields;

			public int PositionX;

			public int PositionY;

			public int DisplayOrientation;

			public int DisplayFixedOutput;

			public short Color;

			public short Duplex;

			public short YResolution;

			public short TTOption;

			public short Collate;

			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
			public string FormName;

			public short LogPixels;

			public int BitsPerPel;

			public int PelsWidth;

			public int PelsHeight;

			public int DisplayFlags;

			public int DisplayFrequency;

			public int ICMMethod;

			public int ICMIntent;

			public int MediaType;

			public int DitherType;

			public int Reserved1;

			public int Reserved2;

			public int PanningWidth;

			public int PanningHeight;
		}

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern bool EnumDisplaySettingsW(string device, int mode, ref DevMode dm);

		public static void Monitor(out int width, out int height, out int hz)
		{
			width = (height = (hz = 0));
			try
			{
				DevMode dm = new DevMode
				{
					Size = (short)Marshal.SizeOf(typeof(DevMode))
				};
				if (EnumDisplaySettingsW(null, -1, ref dm))
				{
					width = dm.PelsWidth;
					height = dm.PelsHeight;
					hz = dm.DisplayFrequency;
				}
			}
			catch (Exception)
			{
			}
		}

		private static int RtxSeries(Card card)
		{
			if (!card.Nvidia)
			{
				return 0;
			}
			Match match = Regex.Match(card.Name, "RTX\\s*(\\d\\d)\\d\\d");
			return match.Success ? int.Parse(match.Groups[1].Value) : 0;
		}

		private static int GpuScheduling()
		{
			try
			{
				using (RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers"))
				{
					object obj = ((registryKey == null) ? null : registryKey.GetValue("HwSchMode"));
					if (obj == null)
					{
						return -1;
					}
					return (Convert.ToInt32(obj) == 2) ? 1 : 0;
				}
			}
			catch (Exception)
			{
				return -1;
			}
		}

		public static List<KeyValuePair<string, string>> For(Store store, Card card, out string found, List<string> notes)
		{
			int width;
			int height;
			int hz;
			Monitor(out width, out height, out hz);
			double num = MemoryCheck.RamGb();
			int processorCount = Environment.ProcessorCount;
			found = string.Format("Graphics card: {0}\nMonitor: {1}\nRAM: {2}\nProcessor: {3} threads", (card.Gb > 0.0) ? string.Format("{0}, {1:0.#} GB", card.Name, card.Gb) : "not found", (width > 0) ? string.Format("{0} x {1}{2}", width, height, (hz > 1) ? (", " + hz + " Hz") : "") : "not found", (num > 0.0) ? string.Format("{0:0} GB", Math.Ceiling(num)) : "not found", processorCount);
			List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
			string text = store.Get("resolution", "1440");
			if (card.Gb <= 0.0)
			{
				notes.Add("No graphics card was found: the resolution is left as it is.");
			}
			else if (card.Gb < 10.0)
			{
				text = "1080";
				notes.Add(string.Format("{0:0} GB of card memory: the Series S profile (1080p inside), the lightest on memory. Close other programs that use the graphics card.", card.Gb));
			}
			else if (card.Gb >= 15.5 && height >= 2160)
			{
				text = "4k";
				notes.Add("4K monitor and 16 GB or more of card memory: 4K output. Not tested on the development PC, which has a 1440p monitor.");
			}
			else
			{
				text = "1440";
				if (height > 0 && height < 1440)
				{
					notes.Add(string.Format("The monitor is {0} x {1}: the 1440p picture is scaled to it.", width, height));
				}
				else if (height >= 2160)
				{
					notes.Add("4K monitor, but under 16 GB of card memory: 1440p, scaled to the monitor.");
				}
			}
			list.Add(new KeyValuePair<string, string>("resolution", text));
			bool flag = Settings.DlssUsable(store, card);
			int num2 = RtxSeries(card);
			bool flag2 = false;
			if (flag)
			{
				string value;
				if (card.Gb > 0.0 && card.Gb < 10.0)
				{
					value = "performance";
				}
				else if (card.Gb >= 19.5)
				{
					value = ((text == "4k") ? "balanced" : "quality");
				}
				else
				{
					value = ((text == "4k") ? "performance" : "balanced");
				}
				list.Add(new KeyValuePair<string, string>("dlss", value));
				if (num2 >= 40)
				{
					notes.Add("Frame Generation is left off: on the tested PC it dropped the game to 14 fps and smeared the interface. It can still be turned on by hand.");
				}
				list.Add(new KeyValuePair<string, string>("framegen", flag2 ? "1" : "0"));
			}
			else if (card.Nvidia && num2 >= 20 && Settings.StreamlineDir(store).Length == 0)
			{
				notes.Add("DLSS is not set up: choose the Streamline folder above, then press this button again.");
			}
			list.Add(new KeyValuePair<string, string>("fps", "title"));
			if (num >= 30.0 && processorCount >= 12)
			{
				notes.Add("Frame rate 30, steady. 60 can be chosen by hand: more frames in light scenes (about 39 fps tested), busy city scenes stay near 20-30, so the rate swings.");
			}
			else
			{
				notes.Add("Frame rate 30, steady (60 also needs 30 GB of RAM and 12 processor threads or more).");
			}
			list.Add(new KeyValuePair<string, string>("vram", "auto"));
			list.Add(new KeyValuePair<string, string>("textures", "auto"));
			list.Add(new KeyValuePair<string, string>("ambient", "0.8"));
			list.Add(new KeyValuePair<string, string>("water", "light"));
			if (card.Amd)
			{
				notes.Add("AMD card: no DLSS; the game's own FidelityFX upscaling is used. AMD FSR 3 frame generation can be turned on by hand (smoother, some artefacts in rain and on edges).");
			}
			if (flag2)
			{
				notes.Add("Frame rate 30 with Frame Generation: 60 frames a second are shown.");
			}
			if (num > 0.0 && num < 30.0)
			{
				notes.Add(string.Format("{0:0} GB of RAM: the tested PC has 32 GB, and the game uses about 48 GB of memory in all. The page file must cover the rest (Play warns when it cannot).", num));
			}
			if (processorCount < 12)
			{
				notes.Add(string.Format("{0} processor threads (tested: 16): the processor is the limit in busy scenes, expect under 30 fps there.", processorCount));
			}
			return list;
		}

		public static bool Ask(IWin32Window owner, Store store, Card card, bool quiet)
		{
			List<string> list = new List<string>();
			string found;
			List<KeyValuePair<string, string>> list2 = For(store, card, out found, list);
			Opt[] array = Settings.Options(card);
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("Found on this PC\n").Append(found).Append("\n\nRecommended\n");
			int num = 0;
			foreach (KeyValuePair<string, string> pick in list2)
			{
				Predicate<Opt> match = (Opt x) =>
				{
					string key = x.Key;
					KeyValuePair<string, string> keyValuePair2 = pick;
					return key == keyValuePair2.Key;
				};
				Opt opt = Array.Find(array, match);
				if (opt == null)
				{
					continue;
				}
				string[] values = opt.Values;
				KeyValuePair<string, string> keyValuePair = pick;
				int num2 = Array.IndexOf(values, keyValuePair.Value);
				int num3 = Array.IndexOf(opt.Values, store.Get(opt.Key, opt.Otherwise));
				if (num2 >= 0)
				{
					stringBuilder.Append(opt.Label).Append(": ").Append(opt.Names[num2]);
					if (num3 != num2)
					{
						num++;
						stringBuilder.Append("   (now: ").Append((num3 < 0) ? "?" : opt.Names[num3]).Append(")");
					}
					stringBuilder.Append("\n");
				}
			}
			if (list.Count > 0)
			{
				stringBuilder.Append("\nNotes\n");
				foreach (string item in list)
				{
					stringBuilder.Append("- ").Append(item).Append("\n");
				}
			}
			stringBuilder.Append("\nMeasured on one PC (RTX 4070 SUPER 12 GB, 1440p). For other hardware these are rules, not test results.");
			if (num == 0)
			{
				if (quiet)
				{
					return false;
				}
				MessageBox.Show(owner, string.Concat(stringBuilder, "\n\nThe settings are these already."), "Recommended settings", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				return false;
			}
			if (MessageBox.Show(owner, string.Concat(stringBuilder, string.Format("\n\nSet {0}?", (num == 1) ? "this 1 setting" : ("these " + num + " settings"))), "Recommended settings", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
			{
				return false;
			}
			foreach (KeyValuePair<string, string> item2 in list2)
			{
				store.Set(item2.Key, item2.Value);
			}
			store.Save();
			return true;
		}
	}
}
