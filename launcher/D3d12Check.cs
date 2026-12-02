using System;
using System.IO;
using Microsoft.Win32;

namespace Foxhound
{
	internal static class D3d12Check
	{
		public const string Question = "This is Windows 10. Its own Direct3D 12 refuses the root signatures the game's translated shaders need, and the game would stop at the start.\n\nMicrosoft's newer runtime (the D3D12 Agility SDK, D3D12Core.dll) takes them. Download it now from nuget.org (about 20 MB, once)?\n\nIt goes into the D3D12 folder beside victory.exe and is kept only when Microsoft signed it. It is Microsoft's, under Microsoft's licence (saved beside it).";

		private static bool Windows10()
		{
			try
			{
				using (RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion"))
				{
					int result;
					return registryKey != null && int.TryParse(Convert.ToString(registryKey.GetValue("CurrentBuildNumber", "")), out result) && result < 22000;
				}
			}
			catch (Exception)
			{
				return false;
			}
		}

		public static bool Missing(string here)
		{
			return Windows10() && !File.Exists(Path.Combine(Path.Combine(here, "D3D12"), "D3D12Core.dll"));
		}
	}
}
