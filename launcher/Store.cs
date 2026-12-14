using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Foxhound
{
	internal class Store
	{
		public static readonly bool LocalLab = File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Brokestar.local.lab"));
		public static readonly string Dir = LocalLab
			? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lab-profile")
			: Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "foxhound");

		public static readonly string LogDir = Path.Combine(Dir, "logs");

		private readonly Dictionary<string, string> values = new Dictionary<string, string>();

		public static bool Frozen;

		private static string File_
		{
			get
			{
				return Path.Combine(Dir, "launcher.ini");
			}
		}

		public static Store Load()
		{
			Store store = new Store();
			try
			{
				string[] array = File.ReadAllLines(File_, Encoding.UTF8);
				foreach (string text in array)
				{
					int num = text.IndexOf('=');
					if (num > 0)
					{
						store.values[text.Substring(0, num)] = Unescape(text.Substring(num + 1));
					}
				}
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
			return store;
		}

		private static string Unescape(string v)
		{
			StringBuilder stringBuilder = new StringBuilder(v.Length);
			for (int i = 0; i < v.Length; i++)
			{
				if (v[i] == '\\' && i + 1 < v.Length)
				{
					i++;
					stringBuilder.Append((v[i] == 'n') ? '\n' : v[i]);
				}
				else
				{
					stringBuilder.Append(v[i]);
				}
			}
			return stringBuilder.ToString();
		}

		// The launcher's settings of a game (lx_*, the Graphics page) are each engine's own: kept as <engine>.lx_* for
		// the engine chosen. An engine with none of its own yet starts from the ones the launcher had for all (lx_*).
		private string Own(string key)
		{
			if (!key.StartsWith("lx_", StringComparison.Ordinal))
			{
				return key;
			}
			string engine;
			values.TryGetValue("engine", out engine);
			if (Darner.Beside() || engine == "darner")
			{
				return "darner." + key;
			}
			return ((engine == "sandbar") ? "sandbar." : "leonida.") + key;
		}

		public string Get(string key, string otherwise)
		{
			string value;
			if (values.TryGetValue(Own(key), out value))
			{
				return value;
			}
			return values.TryGetValue(key, out value) ? value : otherwise;
		}

		public bool Has(string key)
		{
			return values.ContainsKey(Own(key)) || values.ContainsKey(key);
		}

		public void Set(string key, string value)
		{
			values[Own(key)] = value ?? "";
		}

		public void Save()
		{
			if (Frozen)
			{
				return;
			}
			try
			{
				Directory.CreateDirectory(Dir);
				List<string> list = new List<string>();
				foreach (KeyValuePair<string, string> value in values)
				{
					list.Add(value.Key + "=" + value.Value.Replace("\r", "").Replace("\\", "\\\\").Replace("\n", "\\n"));
				}
				list.Sort(StringComparer.Ordinal);
				File.WriteAllLines(File_, list.ToArray(), new UTF8Encoding(false));
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
		}
	}
}
