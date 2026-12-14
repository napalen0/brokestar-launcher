using System;

namespace Foxhound
{
	internal static class AccountOriginChecks
	{
		internal static void Run()
		{
			Check(AccountOrigin.Resolve("", "") == "https://api.redsuns.ru");
			Check(AccountOrigin.OfficialTicket("https://api.redsuns.ru", true));
			Check(!AccountOrigin.OfficialTicket("https://accounts.example", true));
			Check(!AccountOrigin.OfficialTicket("https://api.redsuns.ru", "true"));
			Check(!AccountOrigin.OfficialTicket("https://api.redsuns.ru", false));
			Check(AccountOrigin.Resolve("", "localhost:7789") == "https://api.redsuns.ru");
			Check(AccountOrigin.Resolve("", "127.0.0.1:7789") == "https://api.redsuns.ru");
			Check(AccountOrigin.Resolve("", "old-invalid-master") == "https://api.redsuns.ru");
			Check(AccountOrigin.Resolve("", "directory.example:7789") == "https://api.redsuns.ru");
			Check(AccountOrigin.Resolve("http://accounts.example", "") == "");
			Check(AccountOrigin.Resolve("accounts.example", "") == "");
			string localV6 = AccountOrigin.Resolve("http://[::1]:7790", "");
			Check(localV6.Length > 0 && new Uri(localV6).IsLoopback && new Uri(localV6).Port == 7790);
			Check(AccountOrigin.Resolve("https://user@accounts.example", "") == "");
			Check(AccountOrigin.Resolve("https://accounts.example/path", "") == "");
			string official = AccountOrigin.Resolve("https://ACCOUNTS.example:443/", "directory.example:7789");
			Check(official == "https://accounts.example");
			Check(AccountOrigin.MatchesSession("https://ACCOUNTS.example:443/", official));
			Check(!AccountOrigin.MatchesSession("", official));
			Check(!AccountOrigin.MatchesSession("", ""));
			Check(!AccountOrigin.MatchesSession("http://127.0.0.1:7790", official));
			Check(!AccountOrigin.MatchesSession("https://accounts.example:444", official));
			Check(!AccountOrigin.MatchesSession("https://other.example", official));
			Console.WriteLine("Account endpoint and session checks passed.");
		}

		private static void Check(bool success, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
		{
			if (!success) throw new InvalidOperationException("Account origin regression at line " + line);
		}
	}
}
