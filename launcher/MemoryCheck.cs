using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Foxhound
{
	internal static class MemoryCheck
	{
		[StructLayout(LayoutKind.Sequential)]
		private class Status
		{
			public uint Length = 64u;

			public uint Load;

			public ulong TotalPhys;

			public ulong AvailPhys;

			public ulong TotalPageFile;

			public ulong AvailPageFile;

			public ulong TotalVirtual;

			public ulong AvailVirtual;

			public ulong AvailExtended;
		}

		private const double Needed = 52.0;

		[DllImport("kernel32.dll")]
		private static extern bool GlobalMemoryStatusEx([In][Out] Status s);

		public static double RamGb()
		{
			Status status = new Status();
			return GlobalMemoryStatusEx(status) ? ((double)status.TotalPhys / 1073741824.0) : 0.0;
		}

		public static string Warning()
		{
			Status status = new Status();
			if (!GlobalMemoryStatusEx(status))
			{
				return null;
			}
			double num = (double)status.TotalPhys / 1073741824.0;
			double num2 = MostPageFileGb();
			if (num2 < 0.0)
			{
				return ManagedWarning(status, num);
			}
			if (num + num2 >= 52.0)
			{
				return null;
			}
			string text = ((num2 == 0.0) ? "no page file" : string.Format("a page file of at most {0:0} GB", num2));
			return string.Format("Windows can give programs at most {0:0} GB of memory on this PC: {1:0} GB of RAM and {2}.\n\nWhile the game runs, the test PC uses about 48 GB of it. When Windows runs out, the game stops, often with \"Failed to allocate\".\n\nFix: Start, type \"View advanced system settings\", then Performance: Settings, Advanced, Virtual memory: Change. Tick \"Automatically manage paging file size for all drives\" (or set a maximum of at least {3:0} MB), then restart Windows.\n\nPlay anyway?", num + num2, num, text, Math.Ceiling(52.0 - num) * 1024.0);
		}

		private static string ManagedWarning(Status s, double ram)
		{
			return ManagedWarning(PagingFiles(), ram, Math.Max(0.0, (double)(s.TotalPageFile - s.TotalPhys) / 1073741824.0), DriveGb);
		}

		private static double[] DriveGb(string drive)
		{
			try
			{
				DriveInfo driveInfo = new DriveInfo(drive);
				return new double[2]
				{
					(double)driveInfo.AvailableFreeSpace / 1073741824.0,
					(double)driveInfo.TotalSize / 1073741824.0
				};
			}
			catch (Exception)
			{
				return null;
			}
		}

		private static string ManagedWarning(string[] files, double ram, double now, Func<string, double[]> readDrive)
		{
			if (files == null)
			{
				return null;
			}
			List<string> list = new List<string>();
			foreach (string text in files)
			{
				string[] array = text.Trim().Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
				if (array.Length != 0)
				{
					long result = 0L;
					long result2 = 0L;
					if (!array[0].StartsWith("?") && array.Length >= 3 && (!long.TryParse(array[1], out result) || !long.TryParse(array[2], out result2) || result != 0 || result2 != 0))
					{
						return null;
					}
					if (!array[0].StartsWith("?") && (array[0].Length < 2 || array[0][1] != ':'))
					{
						return null;
					}
					string text2 = (array[0].StartsWith("?") ? (Environment.GetEnvironmentVariable("SystemDrive") ?? "C:") : array[0].Substring(0, 2));
					if (!list.Contains(text2.ToUpperInvariant()))
					{
						list.Add(text2.ToUpperInvariant());
					}
				}
			}
			if (list.Count == 0)
			{
				return null;
			}
			double num = 0.0;
			double num2 = 0.0;
			foreach (string item in list)
			{
				double[] array2 = readDrive(item);
				if (array2 == null)
				{
					return null;
				}
				num += array2[0];
				num2 += Math.Min(Math.Max(3.0 * ram, 4.0), array2[1] / 8.0);
			}
			double num3 = ram + Math.Min(now + num, num2);
			if (num3 >= 52.0)
			{
				return null;
			}
			string text3 = string.Join(", ", list.ToArray());
			bool flag = now + num < num2 && ram + num2 >= 52.0;
			return string.Format("Windows manages the page file's size, but it can grow only so far: Windows can give programs at most about {0:0} GB of memory on this PC ({1:0} GB of RAM, a page file of {2:0} GB now on {3}, {4}).\n\nWhile the game runs, the test PC uses about 48 GB of it. When Windows runs out, the game stops, often with \"Failed to allocate\".\n\nFix: {5}, then restart Windows.\n\nPlay anyway?", num3, ram, now, text3, flag ? string.Format("{0:0} GB free there", num) : string.Format("Windows grows it to at most {0:0} GB there", num2), flag ? string.Format("free at least {0:0} GB on {1}, or put the page file on a drive with more free space (Start, type \"View advanced system settings\", then Performance: Settings, Advanced, Virtual memory: Change)", Math.Ceiling(52.0 - num3), text3) : string.Format("set a page file of a fixed size instead (Start, type \"View advanced system settings\", then Performance: Settings, Advanced, Virtual memory: Change; untick \"Automatically manage\", choose \"Custom size\" with a maximum of at least {0:0} MB)", Math.Ceiling(52.0 - ram) * 1024.0));
		}

		private static string[] PagingFiles()
		{
			try
			{
				using (RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management"))
				{
					return (registryKey == null) ? null : (registryKey.GetValue("PagingFiles") as string[]);
				}
			}
			catch (Exception)
			{
				return null;
			}
		}

		private static double MostPageFileGb()
		{
			string[] array = PagingFiles();
			if (array == null)
			{
				return -1.0;
			}
			double num = 0.0;
			string[] array2 = array;
			foreach (string text in array2)
			{
				string[] array3 = text.Trim().Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
				if (array3.Length != 0)
				{
					if (array3[0].StartsWith("?") || array3.Length < 3)
					{
						return -1.0;
					}
					long result;
					long result2;
					if (!long.TryParse(array3[1], out result) || !long.TryParse(array3[2], out result2))
					{
						return -1.0;
					}
					if (result == 0 && result2 == 0)
					{
						return -1.0;
					}
					num += (double)result2 / 1024.0;
				}
			}
			return num;
		}
	}
}
