using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.WinForms;

namespace Foxhound
{
	// Brokestar accounts (the accounts API of brokestar-master --accounts; multiplayer protocol 8). The login and shop
	// pages of the library (library/account/auth.html, shop.html) call the API through here with
	// "acct:{id,method,path,body,key}" and get "{acct:{id,status,body}}" back. The session token stays in the launcher
	// (launcher.ini, DPAPI for this Windows user): pages never see it. The game gets only a join ticket for the one
	// server it joins (BROKESTAR_MP_TICKET), which that server turns into the account. Without a session the game starts
	// at once and asks for the login over its world (Pages.cs, page 4); the ticket goes to it in a file then
	// (BROKESTAR_MP_TICKET_FILE).
	internal partial class MainForm
	{
		private const string LibraryIndex = "https://library.brokestar.invalid/index.html";

		private const string AccountPages = "https://library.brokestar.invalid/account/";

		private static readonly byte[] AccountEntropy = Encoding.UTF8.GetBytes("Brokestar accounts session");

		// The join ticket for the server being joined, and the server waiting for a login.
		private string mpTicket;

		private string accountServer;

		// The game's login over its world: the file its agent reads a join ticket from (it deletes it after reading),
		// the server the ticket is for, and a ticket call in flight.
		private string mpTicketFile;

		private string mpTicketServer;

		private bool mpOfficial;

		private string ingameTicketPendingFile;

		private static bool IsAccountPage(string uri)
		{
			if (uri == null || !uri.StartsWith(AccountPages, StringComparison.Ordinal))
			{
				return false;
			}
			string page = uri.Substring(AccountPages.Length);
			int hash = page.IndexOf('#');
			if (hash >= 0)
			{
				page = page.Substring(0, hash);
			}
			int query = page.IndexOf('?');
			if (query >= 0)
			{
				page = page.Substring(0, query);
			}
			return page == "auth.html" || page == "shop.html";
		}

		// An account page ("auth.html#login") in the launcher's language: ?lang=<launcher_language> before the #part.
		// The pages' texts follow it (library/account/lang.js) and their calls send it as Accept-Language.
		// A page with its own query ("auth.html?ingame=1#login") gets the language after it.
		private string AccountUrl(string page)
		{
			string language = AccountLanguage(null);
			int hash = page.IndexOf('#');
			string path = (hash >= 0) ? page.Substring(0, hash) : page;
			string query = ((path.IndexOf('?') >= 0) ? "&" : "?") + "lang=" + language;
			query += "&api=" + Uri.EscapeDataString(AccountsApi());
			// The page file's time: WebView2 keeps the library's pages in its cache, and an updated launcher showed the
			// old auth.html (2026-12-07: the removed auto-join still ran).
			string file = path;
			int q = file.IndexOf('?');
			if (q >= 0) file = file.Substring(0, q);
			try
			{
				string full = Path.Combine(here, "library", "account", file);
				if (File.Exists(full)) query += "&v=" + File.GetLastWriteTimeUtc(full).Ticks.ToString("x");
			}
			catch (Exception) { }
			return AccountPages + path + query + ((hash >= 0) ? page.Substring(hash) : "");
		}

		// The language for the accounts service: the page's own (one of the launcher's), else the launcher's, else English.
		private string AccountLanguage(string asked)
		{
			if (asked != null && languages.Contains(asked))
			{
				return asked;
			}
			string language = store.Get("launcher_language", "");
			return languages.Contains(language) ? language : "en-US";
		}

		private string AccountsApi()
		{
			return AccountOrigin.Resolve(store.Get("mp_accounts", ""), "");
		}

        private string temporaryLogin = "";
        private string temporaryOrigin = "";

        private static bool PlayerApiPath(string path)
        {
            switch (path)
            {
                case "/v1/brokestar/identity/login":
                case "/v1/brokestar/identity/register":
                case "/v1/brokestar/identity/discord/start":
                case "/v1/brokestar/identity/discord/finish":
                case "/v1/auth/recovery/start":
                case "/v1/auth/recovery/status":
                case "/v1/auth/recovery/finish":
                case "/v1/account/verification":
                case "/v1/account/verification/start":
                case "/v1/account/verification/unlink":
                    return true;
                default: return false;
            }
        }

        private void OpenPlayerPage(string value)
        {
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) || uri.Scheme != "https" ||
                !uri.IsDefaultPort || uri.UserInfo.Length != 0 || !uri.IsWellFormedOriginalString()) return;
            if (uri.Host != "t.me" && !(uri.Host == "discord.com" &&
                (uri.AbsolutePath == "/oauth2/authorize" || uri.AbsolutePath == "/api/oauth2/authorize" ||
                 uri.AbsolutePath == "/invite/39gawhPvsf"))) return;
            Multiplayer("mp:open:" + Uri.EscapeDataString(uri.AbsoluteUri));
        }

        private string AccountToken()
		{
			if (temporaryLogin.Length != 0 && AccountOrigin.MatchesSession(temporaryOrigin, AccountsApi())) return temporaryLogin;
            string kept = store.Get("acct_session", "");
			string origin = store.Get("acct_session_origin", "");
			if (!AccountOrigin.MatchesSession(origin, AccountsApi())) return "";
			if (kept.Length == 0)
			{
				return "";
			}
			try
			{
				return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(kept), AccountEntropy, DataProtectionScope.CurrentUser));
			}
			catch (Exception)
			{
				return "";
			}
		}

		private void SetAccountToken(string token, bool remember = true)
		{
			string kept = "";
			temporaryLogin = remember ? "" : (token ?? "");
            temporaryOrigin = temporaryLogin.Length == 0 ? "" : AccountsApi();
            if (remember && !string.IsNullOrEmpty(token))
			{
				kept = Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(token), AccountEntropy, DataProtectionScope.CurrentUser));
			}
			store.Set("acct_session", kept);
			store.Set("acct_session_origin", kept.Length == 0 ? "" : AccountsApi());
			store.Save();
		}

		// This installation's id (2026-12-11): a random 128-bit number made once and kept in the settings, sent with
		// every call so the network counts installations. Nothing about the machine is in it.
		private static string installId = "";

		private string InstallId()
		{
			if (installId.Length == 32) return installId;
			string kept = store.Get("install_id", "");
			bool ok = kept.Length == 32;
			foreach (char c in kept) ok &= Uri.IsHexDigit(c);
			if (!ok)
			{
				byte[] raw = new byte[16];
				using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(raw);
				kept = BitConverter.ToString(raw).Replace("-", "").ToLowerInvariant();
				store.Set("install_id", kept);
				store.Save();
			}
			installId = kept;
			return installId;
		}

		// One call of the API (off the UI thread): the status (0: no answer) and the body.
		private static KeyValuePair<int, string> AccountCall(string api, string method, string path, string body, string token, string key, string language)
		{
			if (string.IsNullOrEmpty(api))
				return AccountConfigurationError(language);
			try
			{
				HttpWebRequest r = (HttpWebRequest)WebRequest.Create(api + path);
				r.AllowAutoRedirect = false;
				r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
				r.Method = method;
				r.Timeout = 10000;
				r.ReadWriteTimeout = 10000;
				r.Proxy = null;
				// The API answers at once; no 100-continue round trip.
				r.ServicePoint.Expect100Continue = false;
				r.Accept = "application/json";
				// The service's messages in the page's language.
				r.Headers["Accept-Language"] = language;
				bool publicCatalog = method == "GET" && path == "/api/v1/catalog";
				if (!publicCatalog && installId.Length == 32)
				{
					r.Headers["X-Brokestar-Install"] = installId;
				}
				if (!publicCatalog && token.Length > 0)
				{
					r.Headers["Authorization"] = "Bearer " + token;
				}
				if (!string.IsNullOrEmpty(key))
				{
					r.Headers["Idempotency-Key"] = key;
				}
				if (method == "POST")
				{
					byte[] bytes = Encoding.UTF8.GetBytes(string.IsNullOrEmpty(body) ? "{}" : body);
					r.ContentType = "application/json";
					r.ContentLength = bytes.Length;
					using (Stream s = r.GetRequestStream())
					{
						s.Write(bytes, 0, bytes.Length);
					}
				}
				using (HttpWebResponse response = (HttpWebResponse)r.GetResponse())
				{
					return new KeyValuePair<int, string>((int)response.StatusCode, ReadBody(response));
				}
			}
			catch (WebException ex)
			{
				HttpWebResponse response = ex.Response as HttpWebResponse;
				if (response != null)
				{
					using (response)
					{
						return new KeyValuePair<int, string>((int)response.StatusCode, ReadBody(response));
					}
				}
				return new KeyValuePair<int, string>(0, "{\"error\":\"io\",\"message\":\"Сервис аккаунтов недоступен\"}");
			}
			catch (Exception ex)
			{
				return new KeyValuePair<int, string>(0, new JavaScriptSerializer().Serialize(new { error = "io", message = ex.Message }));
			}
		}

		private static KeyValuePair<int, string> AccountConfigurationError(string language)
		{
			string message = language.StartsWith("ru", StringComparison.OrdinalIgnoreCase)
				? "Укажите в launcher.ini доверенный HTTPS-адрес службы входа в параметре mp_accounts. HTTP доступен только на этом компьютере."
				: "Set mp_accounts in launcher.ini to your trusted HTTPS sign-in origin. HTTP is available only on this computer.";
			return new KeyValuePair<int, string>(503, new JavaScriptSerializer().Serialize(new { error = "accounts_configuration", message = message }));
		}

		private static string ReadBody(HttpWebResponse response)
		{
			using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
			{
				return reader.ReadToEnd();
			}
		}

		// A message from an account page (or "acct-open:" from the library).
		private void AccountMessage(string text)
		{
			AccountMessage(text, LibraryAccountReply(browser));
		}

		private static Action<string> LibraryAccountReply(WebView2 view)
		{
			return reply => {
				if (view.IsDisposed || !view.IsHandleCreated) return;
				try { if (view.CoreWebView2 != null) view.CoreWebView2.PostWebMessageAsJson(reply); }
				catch (System.Runtime.InteropServices.COMException ex) { Updater.Log("account reply: " + ex.ErrorCode); }
				catch (InvalidOperationException) { }
			};
		}

		// The same from the page in view (the library's, or the one over the game: Pages.cs), which gets the answer.
		private void AccountMessage(string text, Action<string> view)
		{
			if (text == null)
			{
				return;
			}
			if (text == "acct-play")
			{
				AccountJoin(accountServer ?? store.Get("mp_server", ""));
				return;
			}
			if (text == "acct-back")
			{
				browser.CoreWebView2.Navigate(LibraryIndex);
				return;
			}
			if (text.StartsWith("acct-open:", StringComparison.Ordinal))
			{
				string page = text.Substring(10);
				if (page == "shop")
				{
					OpenAccountPage(AccountToken().Length > 0 ? "shop.html#account" : "auth.html#login");
				}
				return;
			}
			if (!text.StartsWith("acct:", StringComparison.Ordinal))
			{
				return;
			}
			Dictionary<string, object> m;
			try
			{
				m = json.DeserializeObject(text.Substring(5)) as Dictionary<string, object>;
			}
			catch (Exception)
			{
				return;
			}
			if (m == null)
			{
				return;
			}
			if (m.ContainsKey("external")) { OpenPlayerPage(m["external"] as string); return; }
            bool remember = !m.ContainsKey("remember") || !object.Equals(m["remember"], false);
            object id = m.ContainsKey("id") ? m["id"] : null;
			string method = (m.ContainsKey("method") ? m["method"] as string : null) ?? "GET";
			string path = (m.ContainsKey("path") ? m["path"] as string : null) ?? "";
			string key = m.ContainsKey("key") ? m["key"] as string : null;
			string language = AccountLanguage(m.ContainsKey("lang") ? m["lang"] as string : null);
			string body = (m.ContainsKey("body") && m["body"] != null) ? json.Serialize(m["body"]) : "{}";
			// The pages' part of the API only: never the game servers' calls.
			if ((method != "GET" && method != "POST") || (!path.StartsWith("/api/v1/", StringComparison.Ordinal) && !PlayerApiPath(path)) || path.StartsWith("/api/v1/server/", StringComparison.Ordinal) || path.IndexOf("..", StringComparison.Ordinal) >= 0)
			{
				AccountReply(id, path, new KeyValuePair<int, string>(400, "{\"error\":\"bad_request\",\"message\":\"Нельзя\"}"), view);
				return;
			}
			string api = AccountsApi();
			string token = AccountToken();
			InstallId();
			ThreadPool.QueueUserWorkItem(delegate
			{
				bool central = PlayerApiPath(path);
                bool verify = path.StartsWith("/v1/account/verification", StringComparison.Ordinal);
                KeyValuePair<int, string> res = central && api != "https://api.redsuns.ru"
                    ? AccountConfigurationError(language)
                    : AccountCall(api, method, path, body, central && !verify ? "" : token, key, language);
                if (central && res.Key == 200 && (path == "/v1/brokestar/identity/login" ||
                    path == "/v1/brokestar/identity/register" || path == "/v1/brokestar/identity/discord/finish"))
                {
                    bool signup = path == "/v1/brokestar/identity/register";
                    bool issuedSession = false;
                    try
                    {
                        var result = new JavaScriptSerializer().DeserializeObject(res.Value) as Dictionary<string, object>;
                        object issued;
                        if (result != null && result.TryGetValue("token", out issued))
                        {
                            string gameToken = issued as string;
                            if (gameToken == null || !gameToken.StartsWith("bks_", StringComparison.Ordinal))
                                throw new InvalidDataException();
                            issuedSession = true;
                            res = AccountCall(api, "POST", "/api/v1/login", "{\"redsuns\":true}", gameToken, null, language);
                        }
                        else if (path != "/v1/brokestar/identity/discord/finish")
                            throw new InvalidDataException();
                    }
                    catch (Exception) { res = new KeyValuePair<int, string>(503, "{}"); }
                    if (issuedSession) res = PlayerProfileReply(res, signup);
                }
				try
				{
					BeginInvoke((Action)delegate
					{
						if (!string.Equals(api, AccountsApi(), StringComparison.OrdinalIgnoreCase)) return;
						AccountReply(id, path, res, view, remember);
						if (method == "POST" && res.Key >= 200 && res.Key < 300 && mpTicketFile != null && game != null)
						{
							try { File.WriteAllText(Path.ChangeExtension(mpTicketFile, "refresh"), ""); }
							catch (IOException) { }
						}
					});
				}
				catch (Exception)
				{
				}
			});
		}

        // The ID has already been created before Accounts loads its first profile.
        // Don't expose the scoped token to the page or save a half-open session.
        private static KeyValuePair<int, string> PlayerProfileReply(KeyValuePair<int, string> profile, bool signup)
        {
            if (profile.Key == 200)
            {
                try
                {
                    var data = new JavaScriptSerializer().DeserializeObject(profile.Value) as Dictionary<string, object>;
                    var me = data["me"] as Dictionary<string, object>;
                    string token = data["token"] as string;
                    if (!string.IsNullOrEmpty(me["nick"] as string) && token != null && token.StartsWith("bks_", StringComparison.Ordinal))
                        return profile;
                }
                catch (Exception) { }
            }
            // A legacy profile can require support even for a newly created ID.
            if (signup)
            {
                string reason = profile.Key == 409 ? "identity_link" : "profile_pending";
                return new KeyValuePair<int, string>(200, new JavaScriptSerializer().Serialize(new {
                    accountCreated = true, profileError = reason
                }));
            }
            return profile.Key == 200 ? new KeyValuePair<int, string>(503, "{}") : profile;
        }

		private void AccountReply(object id, string path, KeyValuePair<int, string> res, Action<string> view, bool remember = true)
		{
			object body = null;
			try
			{
				body = json.DeserializeObject(res.Value);
			}
			catch (Exception)
			{
			}
			Dictionary<string, object> d = body as Dictionary<string, object>;
			// A login, a confirmed registration: the session stays here; the page gets the rest.
			if (res.Key == 200 && d != null && d.ContainsKey("token"))
			{
				SetAccountToken(d["token"] as string, remember);
				d.Remove("token");
			}
			if ((res.Key == 200 && path == "/api/v1/logout") || (res.Key == 401 && AccountToken().Length > 0 && path != "/api/v1/login" && !PlayerApiPath(path)))
			{
				SetAccountToken("");
			}
			view(json.Serialize(new
			{
				acct = new
				{
					id = id,
					status = res.Key,
					body = body
				}
			}));
		}

		private void OpenAccountPage(string page)
		{
			if (!browser.IsDisposed && browser.CoreWebView2 != null)
			{
				browser.CoreWebView2.Navigate(AccountUrl(page));
			}
		}

		// Account servers ask for the join ticket after the world loads, even for a remembered session.
		private void AccountJoin(string server)
		{
			if (server.Length == 0 || loading != null || game != null) return;
			accountServer = server;
			mpTicket = null;
			AccountPlay(server);
		}

		private void AccountPlay(string server)
		{
			mpServer = server;
			if (!browser.IsDisposed && browser.CoreWebView2 != null && IsAccountPage(browser.CoreWebView2.Source))
			{
				browser.CoreWebView2.Navigate(LibraryIndex);
			}
			Play();
		}

		// For each start of an online game (AddMultiplayer, AddDarnerMultiplayer): a fresh file for its join ticket,
		// %LOCALAPPDATA%\Brokestar\join\ticket-<random>.txt, not there yet (older ones are deleted), and the server it
		// is for.
		private string NewTicketFile(string server)
		{
			string dir = Store.LocalLab ? Path.Combine(Store.Dir, "join") : Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Brokestar"), "join");
			byte[] random = new byte[12];
			using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
			{
				rng.GetBytes(random);
			}
			string file = Path.Combine(dir, "ticket-" + BitConverter.ToString(random).Replace("-", "").ToLowerInvariant() + ".txt");
			try
			{
				Directory.CreateDirectory(dir);
				foreach (string old in Directory.GetFiles(dir, "ticket-*"))
				{
					try
					{
						File.Delete(old);
					}
					catch (Exception)
					{
					}
				}
			}
			catch (Exception ex)
			{
				Updater.Log("accounts: ticket folder " + dir + ": " + ex.Message);
			}
			mpTicketFile = file;
			mpTicketServer = server;
			mpOfficial = false;
			return file;
		}

		// Write the ticket with a unique attempt ID. The embedded page waits for the agent's reply and placement.
		private void IngameTicket(Action<string> view, Action<string> submitted)
		{
			string file = mpTicketFile;
			if (file == null || game == null || game.HasExited)
			{
				IngameReply(view, new KeyValuePair<int, string>(409, "{}"));
				return;
			}
			if (file == ingameTicketPendingFile) return;
			string api = AccountsApi();
			string token = AccountToken();
			string request = json.Serialize(new { server = mpTicketServer });
			string language = AccountLanguage(null);
			if (api.Length == 0)
			{
				IngameReply(view, AccountConfigurationError(language));
				return;
			}
			if (token.Length == 0)
			{
				IngameReply(view, new KeyValuePair<int, string>(401, "{}"));
				return;
			}
			ingameTicketPendingFile = file;
			InstallId();
			ThreadPool.QueueUserWorkItem(delegate
			{
				KeyValuePair<int, string> res = AccountCall(api, "POST", "/api/v1/ticket", request, token, null, language);
				try
				{
					BeginInvoke((Action)delegate
					{
						if (ingameTicketPendingFile == file) ingameTicketPendingFile = null;
						if (!AccountOrigin.MatchesSession(api, AccountsApi()) || token != AccountToken()) return;
						IngameTicketed(view, file, api, res, submitted);
					});
				}
				catch (Exception)
				{
				}
			});
		}

		private void IngameTicketed(Action<string> view, string file, string api, KeyValuePair<int, string> res, Action<string> submitted)
		{
			if (file != mpTicketFile || game == null || game.HasExited) return;
			if (res.Key == 200)
			{
				Dictionary<string, object> d = null;
				try
				{
					d = json.DeserializeObject(res.Value) as Dictionary<string, object>;
				}
				catch (Exception)
				{
				}
				string ticket = (d != null && d.ContainsKey("ticket")) ? d["ticket"] as string : null;
				if (string.IsNullOrEmpty(ticket) || ticket.Trim().Length == 0)
				{
					res = new KeyValuePair<int, string>(502, "{}");
				}
				else
				{
					try
					{
						string attempt = Guid.NewGuid().ToString("N");
						// Publish only the address, before the agent can consume the ticket.
						// A game server's name, events and LAN metadata grant no UI privileges.
						object verified;
						bool official = d.TryGetValue("official", out verified) && AccountOrigin.OfficialTicket(api, verified);
						mpOfficial = false;
						string marker = Path.ChangeExtension(file, "official");
						if (official) WriteTicket(marker, mpTicketServer);
						else File.Delete(marker);
						WriteTicket(file, ticket.Trim() + "\n" + attempt);
						mpOfficial = official;
						Updater.Log("accounts: join ticket for " + mpTicketServer + " written for the game");
						submitted(Path.ChangeExtension(file, attempt + ".result"));
						return;
					}
					catch (Exception ex)
					{
						Updater.Log("accounts: ticket file " + file + ": " + ex.Message);
						res = new KeyValuePair<int, string>(500, json.Serialize(new { error = "io", message = ex.Message }));
					}
				}
			}
			if (res.Key == 401)
			{
				SetAccountToken("");
			}
			IngameReply(view, res);
		}

		private void IngameReply(Action<string> view, KeyValuePair<int, string> res)
		{
			object body = null;
			try
			{
				body = json.DeserializeObject(res.Value);
			}
			catch (Exception)
			{
			}
			view(json.Serialize(new
			{
				ingame = new
				{
					status = res.Key,
					body = body
				}
			}));
		}

		// UTF-8 without a BOM, whole or not at all: <file>.tmp first, then moved over the file (the game's
		// agent may be deleting an older one at the same moment).
		private static void WriteTicket(string file, string ticket)
		{
			string tmp = file + ".tmp";
			Directory.CreateDirectory(Path.GetDirectoryName(file));
			File.WriteAllText(tmp, ticket, new UTF8Encoding(false));
			if (File.Exists(file))
			{
				try
				{
					File.Replace(tmp, file, null);
					return;
				}
				catch (IOException)
				{
					if (File.Exists(file))
					{
						throw;
					}
				}
			}
			File.Move(tmp, file);
		}
	}
}
