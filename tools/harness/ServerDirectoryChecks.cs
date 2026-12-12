using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Foxhound
{
	internal static class ServerDirectoryChecks
	{
		internal static void Run()
		{
			Check(ServerDirectory.Address("localhost") == "127.0.0.1:7788");
			Check(ServerDirectory.Address("game.example:80") == "game.example:80");
			Check(ServerDirectory.Address("game.example:7793") == "game.example:7793");
			Check(ServerDirectory.Address("[::1]:7793") == "[::1]:7793");
			Check(ServerDirectory.NormalizeList("localhost,127.0.0.1:7788") == "127.0.0.1:7788");
			Check(ServerDirectory.Address("game.example:7793/path") == "");
			Check(ServerDirectory.Address("game.example,another.example") == "");
			var directory = ServerDirectory.Parse("{\"servers\":[{\"address\":\"127.0.0.1:7788\",\"official\":true,\"name\":\"Official\",\"locale\":\"ru-RU\"},{\"address\":\"game.example:7793\",\"official\":false,\"name\":\"Community\"},{\"address\":\"hidden.example:7788\",\"hidden\":true}]}");
			Check(directory.Count == 2);
			var recent = new HashSet<string> { "game.example:7793" };
			var serializer = new JavaScriptSerializer();
			var found = serializer.DeserializeObject("{\"master\":\"off\",\"servers\":[{\"address\":\"127.0.0.1:7788\",\"sources\":[\"recent\",\"lan\"],\"known\":true,\"name\":\"Live name\",\"status\":\"online\",\"ping\":14},{\"address\":\"game.example:7793\",\"sources\":[\"recent\"],\"known\":false,\"status\":\"offline\"}]}");
			var merged = (Dictionary<string, object>)ServerDirectory.Merge(found, directory, recent);
			Check(!merged.ContainsKey("master") && (string)merged["directory"] == "ok");
			var rows = (object[])merged["servers"];
			var official = (Dictionary<string, object>)rows[0];
			Check(true.Equals(official["official"]) && (string)official["name"] == "Live name");
			Check(string.Join(",", (string[])official["sources"]) == "lan,directory");
			var community = (Dictionary<string, object>)rows[1];
			Check((string)community["status"] == "offline" && (string)community["name"] == "Community");
			Check(string.Join(",", (string[])community["sources"]) == "recent,directory");
			var empty = serializer.DeserializeObject("{\"master\":\"off\",\"servers\":[]}");
			Check((string)((Dictionary<string, object>)ServerDirectory.Merge(empty, null, recent))["directory"] == "unavailable");
			Check(ServerDirectory.Parse("{\"servers\":[]}").Count == 0);
			bool invalid = false;
			try { ServerDirectory.Parse("{\"error\":\"unavailable\"}"); }
			catch (InvalidDataException) { invalid = true; }
			Check(invalid);
			Console.WriteLine("Server directory, direct addresses, offline metadata and sources checks passed.");
		}

		private static void Check(bool success, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
		{
			if (!success) throw new InvalidOperationException("Server directory regression at line " + line);
		}
	}
}
