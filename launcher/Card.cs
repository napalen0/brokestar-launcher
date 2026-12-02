using System;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Foxhound
{
	internal class Card
	{
		public string Name = "";

		public double Gb;

		public bool Nvidia
		{
			get
			{
				return Name.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0;
			}
		}

		public bool Rtx50
		{
			get
			{
				return Nvidia && Regex.IsMatch(Name, "RTX\\s*50\\d\\d");
			}
		}

		public bool FgNative
		{
			get
			{
				return Nvidia && Regex.IsMatch(Name, "RTX\\s*[45]0\\d\\d|\\bAda\\b|Blackwell", RegexOptions.IgnoreCase);
			}
		}

		public bool Amd
		{
			get
			{
				return Name.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0 || Name.IndexOf("Radeon", StringComparison.OrdinalIgnoreCase) >= 0;
			}
		}

		public static Card Detect()
		{
			string text = Environment.GetEnvironmentVariable("VICTORY_ADAPTER") ?? "";
			string[] array = Store.Load().Get("extra", "").Split('\n');
			foreach (string text2 in array)
			{
				string text3 = text2.Trim();
				int num = text3.IndexOf('=');
				if (num > 0 && !text3.StartsWith("#"))
				{
					string text4 = text3.Substring(0, num).Trim().ToUpperInvariant();
					if (text4 == "VICTORY_ADAPTER" || text4 == "ADAPTER")
					{
						text = text3.Substring(num + 1).Trim();
					}
				}
			}
			text = text.Trim();
			Card card = new Card();
			try
			{
				Guid iid = typeof(IDxgiFactory1).GUID;
				IDxgiFactory1 factory;
				if (Native.CreateDXGIFactory1(ref iid, out factory) == 0 && factory != null)
				{
					long num2 = -1L;
					IDxgiAdapter1 adapter;
					for (uint num3 = 0u; num3 < 64 && factory.EnumAdapters1(num3, out adapter) == 0; num3++)
					{
						if (adapter == null)
						{
							break;
						}
						DxgiAdapterDesc1 desc2;
						int desc = adapter.GetDesc1(out desc2);
						Marshal.ReleaseComObject(adapter);
						if (desc == 0 && (desc2.Flags & 2) == 0)
						{
							long num4 = (long)desc2.DedicatedVideoMemory.ToUInt64();
							string text5 = (desc2.Description ?? "").Trim();
							if (text.Length > 0 && text5.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
							{
								card.Name = text5;
								card.Gb = (double)num4 / 1073741824.0;
								break;
							}
							if (num4 > num2)
							{
								num2 = num4;
								card.Name = text5;
								card.Gb = (double)num4 / 1073741824.0;
							}
						}
					}
					Marshal.ReleaseComObject(factory);
				}
			}
			catch (Exception)
			{
			}
			if (card.Name.Length == 0)
			{
				return FromRegistry(null);
			}
			Card card2 = FromRegistry(card.Name);
			if (card2.Gb > 0.0)
			{
				card.Gb = card2.Gb;
			}
			return card;
		}

		private static Card FromRegistry(string only)
		{
			Card card = new Card();
			try
			{
				using (RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}"))
				{
					if (registryKey == null)
					{
						return card;
					}
					string[] subKeyNames = registryKey.GetSubKeyNames();
					foreach (string name in subKeyNames)
					{
						try
						{
							using (RegistryKey registryKey2 = registryKey.OpenSubKey(name))
							{
								if (registryKey2 == null)
								{
									continue;
								}
								object value = registryKey2.GetValue("HardwareInformation.qwMemorySize");
								object value2 = registryKey2.GetValue("DriverDesc");
								if (value != null && value2 != null && (only == null || string.Equals(value2.ToString().Trim(), only, StringComparison.OrdinalIgnoreCase)))
								{
									double num = (double)Convert.ToInt64(value) / 1073741824.0;
									if (num > card.Gb)
									{
										card.Gb = num;
										card.Name = value2.ToString();
									}
								}
							}
						}
						catch (Exception)
						{
						}
					}
				}
			}
			catch (Exception)
			{
			}
			return card;
		}
	}
}
