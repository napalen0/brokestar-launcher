using System;
using System.Net;

namespace Foxhound
{
	internal static class AccountOrigin
	{
		private const string LocalApi = "http://127.0.0.1:7790";
		private const string PublicApi = "https://api.redsuns.ru";

		private static bool Loopback(Uri uri)
		{
			IPAddress address;
			return string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase)
				|| (IPAddress.TryParse(uri.DnsSafeHost, out address) && IPAddress.IsLoopback(address));
		}

		internal static string Normalize(string value)
		{
			Uri uri;
			if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out uri)
				|| !uri.IsWellFormedOriginalString() || string.IsNullOrEmpty(uri.Host)
				|| uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0)
				return "";
			if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && Loopback(uri))) return "";
			return uri.GetLeftPart(UriPartial.Authority);
		}

		internal static string Resolve(string accounts, string master)
		{
			if (!string.IsNullOrWhiteSpace(accounts)) return Normalize(accounts);
			if (string.IsNullOrWhiteSpace(master)) return PublicApi;
			Uri directory;
			if (!Uri.TryCreate("http://" + master.Trim(), UriKind.Absolute, out directory)
				|| directory.UserInfo.Length != 0 || directory.AbsolutePath != "/" || directory.Query.Length != 0 || directory.Fragment.Length != 0) return "";
			return Loopback(directory) ? LocalApi : PublicApi;
		}

		internal static bool MatchesSession(string storedOrigin, string api)
		{
			return !string.IsNullOrEmpty(api) && string.Equals(Normalize(storedOrigin), api, StringComparison.OrdinalIgnoreCase);
		}
	}
}
