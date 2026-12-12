using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Foxhound
{
	internal static class ServerDirectory
	{
		internal const string Url = "https://api.redsuns.ru/v1/brokestar/servers";
		private const int MaxCharacters = 4 * 1024 * 1024;

		internal static Dictionary<string, Dictionary<string, object>> Fetch()
		{
			ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
			HttpWebRequest request = (HttpWebRequest)WebRequest.Create(Url);
			request.Timeout = 4000;
			request.ReadWriteTimeout = 4000;
			request.AllowAutoRedirect = false;
			request.Accept = "application/json";
			request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
			using (WebResponse response = request.GetResponse())
			using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
			{
				StringBuilder text = new StringBuilder();
				char[] buffer = new char[8192];
				int count;
				while ((count = reader.Read(buffer, 0, buffer.Length)) > 0)
				{
					if (text.Length + count > MaxCharacters) throw new InvalidDataException("Server directory too large");
					text.Append(buffer, 0, count);
				}
				return Parse(text.ToString());
			}
		}

		internal static string Address(string value)
		{
			Uri uri;
			if (string.IsNullOrWhiteSpace(value) || value.Length > 200 || value.IndexOfAny(new[] { ',', '"', '\\', ' ', '\r', '\n', '\t' }) >= 0
				|| !Uri.TryCreate("http://" + value.Trim(), UriKind.Absolute, out uri) || uri.Host.Length == 0
				|| uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0 || uri.Port == 0)
				return "";
			string host = uri.Host.ToLowerInvariant();
			IPAddress ip;
			if (IPAddress.TryParse(uri.DnsSafeHost, out ip))
				host = ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? "[" + ip + "]" : ip.ToString();
			if (host == "localhost") host = "127.0.0.1";
			return host + ":" + (Regex.IsMatch(value, @":\d+$") ? uri.Port : 7788);
		}

		internal static string NormalizeList(string value)
		{
			var addresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string item in value.Split(','))
			{
				string address = Address(item);
				if (address.Length > 0) addresses.Add(address);
			}
			return string.Join(",", new List<string>(addresses).ToArray());
		}

		internal static Dictionary<string, Dictionary<string, object>> Parse(string text)
		{
			var root = new JavaScriptSerializer { MaxJsonLength = MaxCharacters }.DeserializeObject(text) as Dictionary<string, object>;
			object value;
			if (root == null || !root.TryGetValue("servers", out value) || !(value is object[]))
				throw new InvalidDataException("Invalid server directory");
			var result = new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);
			foreach (object entry in (object[])value)
			{
				var row = entry as Dictionary<string, object>;
				if (row == null || !row.TryGetValue("address", out value)) continue;
				string address = Address(value as string);
				object hidden;
				if (address.Length == 0 || (row.TryGetValue("hidden", out hidden) && true.Equals(hidden))) continue;
				result[address] = row;
			}
			return result;
		}

		internal static object Merge(object found, Dictionary<string, Dictionary<string, object>> directory, HashSet<string> recent)
		{
			var result = found as Dictionary<string, object>;
			object value;
			if (result == null || !result.TryGetValue("servers", out value) || !(value is object[]))
				throw new InvalidDataException("Invalid agent response");
			result.Remove("master");
			result["directory"] = directory == null ? "unavailable" : "ok";
			foreach (object entry in (object[])value)
			{
				var row = entry as Dictionary<string, object>;
				if (row == null || !row.TryGetValue("address", out value)) continue;
				string address = Address(value as string);
				var sources = new List<string>();
				if (row.TryGetValue("sources", out value) && value is object[])
					foreach (object source in (object[])value)
						if (source as string == "lan") sources.Add("lan");
				if (recent.Contains(address)) sources.Add("recent");
				Dictionary<string, object> published;
				if (directory != null && directory.TryGetValue(address, out published))
				{
					sources.Add("directory");
					row["official"] = published.TryGetValue("official", out value) && true.Equals(value);
					if (published.TryGetValue("locale", out value) && value is string) row["locale"] = value;
					if (!row.TryGetValue("known", out value) || !true.Equals(value))
					{
						foreach (string key in new[] { "name", "description", "gamemode", "players", "max", "protocol" })
							if (published.TryGetValue(key, out value)) row[key] = value;
					}
				}
				row["sources"] = sources.ToArray();
			}
			return result;
		}
	}
}
