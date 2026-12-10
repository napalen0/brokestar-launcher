using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Foxhound
{
	// What one build of an engine can and cannot do with the launcher's settings, read from a description of that build
	// instead of being written into the launcher: which choices it cannot take together and why (shown beside the
	// greyed choice), what a choice costs (a quiet note), where a setting falls back to, which settings it ignores, and
	// the game's own languages. A new build, or another engine (Victory, SandBar), changes its description, not the code.
	//
	// The description is the engine folder's brokestar-rules.json if there is one (the build carries its own), else
	// library\builds\<engine>.json beside the launcher. Format (docs: library\builds\README.md):
	//   "rules":    [{ "id", "if": [clause...], "block": { key: [value... | "*"] }, "why": { "ru": ..., "en": ... },
	//                  "source": where in the build the condition is }]
	//   "notes":    [{ "id", "key", "value" (optional), "if": [clause...], "text": { lang: ... } }]
	//   "fallback": { key: [value...] }  where a value that became unavailable goes (the first one left)
	//   "hidden":   [key...]             not shown for this engine
	//   "unsupported": { "controls.keys": { lang: why } }  launcher features the build does not read
	//   "game":     { "locales": [tag...], "locale_map": { launcher tag: game tag } }
	// A clause is "key=a|b", "key!=a|b" (the setting as it will be used) or "fact" / "!fact" (the PC: nvidia, dlss,
	// fg_native, rtx50, mfg_unlocker, fsr_fg_files).
	internal sealed class Rules
	{
		internal sealed class Rule
		{
			public string Id = "";
			public string[] If = new string[0];
			public Dictionary<string, string[]> Block = new Dictionary<string, string[]>();
			public Dictionary<string, string> Why = new Dictionary<string, string>();
		}

		internal sealed class Note
		{
			public string Id = "";
			public string Key = "";
			public string Value;
			public string[] If = new string[0];
			public Dictionary<string, string> Text = new Dictionary<string, string>();
		}

		public string Engine = "";
		public string Build = "";
		public string File = "";
		public string Error = "";
		public readonly List<Rule> List = new List<Rule>();
		public readonly List<Note> Notes = new List<Note>();
		public readonly Dictionary<string, string[]> Fallback = new Dictionary<string, string[]>();
		public readonly List<string> Hidden = new List<string>();
		public readonly Dictionary<string, Dictionary<string, string>> Unsupported = new Dictionary<string, Dictionary<string, string>>();
		public readonly List<string> Locales = new List<string>();
		public readonly Dictionary<string, string> LocaleMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		private static readonly Dictionary<string, Rules> Loaded = new Dictionary<string, Rules>(StringComparer.OrdinalIgnoreCase);

		// Where the launcher keeps the descriptions it ships (library\builds beside its exe).
		public static string Shipped(string engine)
		{
			return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "library", "builds", engine + ".json");
		}

		public static string EngineOf(Store s)
		{
			return Darner.Chosen(s) ? "darner" : (SandBar.Chosen(s) ? "sandbar" : "leonida");
		}

		// The description for the engine chosen: the build's own file, else the launcher's.
		public static Rules For(Store s)
		{
			string engine = EngineOf(s);
			string own = "";
			try
			{
				string dir = (engine == "darner") ? Path.GetDirectoryName(Darner.Exe(s)) : ((engine == "sandbar") ? Path.GetDirectoryName(SandBar.Exe(s)) : Leonida.Dir(s));
				if (!string.IsNullOrEmpty(dir))
				{
					own = Path.Combine(dir, "brokestar-rules.json");
				}
			}
			catch (Exception)
			{
			}
			string path = (own.Length > 0 && System.IO.File.Exists(own)) ? own : Shipped(engine);
			return Load(engine, path);
		}

		public static Rules Load(string engine, string path)
		{
			string stamp = path + "|" + (System.IO.File.Exists(path) ? System.IO.File.GetLastWriteTimeUtc(path).Ticks.ToString() : "none");
			Rules rules;
			lock (Loaded)
			{
				if (Loaded.TryGetValue(stamp, out rules))
				{
					return rules;
				}
			}
			rules = new Rules { Engine = engine, File = path };
			try
			{
				if (!System.IO.File.Exists(path))
				{
					rules.Error = "no description of the build (" + path + "): every choice is offered";
				}
				else
				{
					rules.Parse(System.IO.File.ReadAllText(path));
				}
			}
			catch (Exception ex)
			{
				rules.Error = "the build's description could not be read (" + path + "): " + ex.Message;
			}
			lock (Loaded)
			{
				Loaded[stamp] = rules;
			}
			return rules;
		}

		private static string[] Strings(object o)
		{
			object[] a = o as object[];
			if (a == null)
			{
				System.Collections.ArrayList l = o as System.Collections.ArrayList;
				a = (l != null) ? l.ToArray() : null;
			}
			if (a == null)
			{
				string one = o as string;
				return (one != null) ? new string[1] { one } : new string[0];
			}
			List<string> list = new List<string>();
			foreach (object x in a)
			{
				if (x != null)
				{
					list.Add(x.ToString());
				}
			}
			return list.ToArray();
		}

		private static Dictionary<string, string> Texts(object o)
		{
			Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, object> m = o as Dictionary<string, object>;
			if (m != null)
			{
				foreach (KeyValuePair<string, object> kv in m)
				{
					d[kv.Key] = (kv.Value != null) ? kv.Value.ToString() : "";
				}
			}
			else if (o is string)
			{
				d["en"] = (string)o;
			}
			return d;
		}

		private static object Field(Dictionary<string, object> m, string key)
		{
			object o;
			return (m != null && m.TryGetValue(key, out o)) ? o : null;
		}

		public void Parse(string json)
		{
			JavaScriptSerializer js = new JavaScriptSerializer();
			Dictionary<string, object> root = js.DeserializeObject(json) as Dictionary<string, object>;
			if (root == null)
			{
				throw new FormatException("not a JSON object");
			}
			object o = Field(root, "build");
			Build = (o != null) ? o.ToString() : "";
			foreach (object r in Strings2(Field(root, "rules")))
			{
				Dictionary<string, object> m = r as Dictionary<string, object>;
				if (m == null)
				{
					continue;
				}
				Rule rule = new Rule();
				o = Field(m, "id");
				rule.Id = (o != null) ? o.ToString() : "";
				rule.If = Strings(Field(m, "if"));
				Dictionary<string, object> block = Field(m, "block") as Dictionary<string, object>;
				if (block != null)
				{
					foreach (KeyValuePair<string, object> kv in block)
					{
						rule.Block[kv.Key] = Strings(kv.Value);
					}
				}
				rule.Why = Texts(Field(m, "why"));
				List.Add(rule);
			}
			foreach (object n in Strings2(Field(root, "notes")))
			{
				Dictionary<string, object> m = n as Dictionary<string, object>;
				if (m == null)
				{
					continue;
				}
				Note note = new Note();
				o = Field(m, "id");
				note.Id = (o != null) ? o.ToString() : "";
				o = Field(m, "key");
				note.Key = (o != null) ? o.ToString() : "";
				o = Field(m, "value");
				note.Value = (o != null) ? o.ToString() : null;
				note.If = Strings(Field(m, "if"));
				note.Text = Texts(Field(m, "text"));
				Notes.Add(note);
			}
			Dictionary<string, object> fallback = Field(root, "fallback") as Dictionary<string, object>;
			if (fallback != null)
			{
				foreach (KeyValuePair<string, object> kv in fallback)
				{
					Fallback[kv.Key] = Strings(kv.Value);
				}
			}
			Hidden.AddRange(Strings(Field(root, "hidden")));
			Dictionary<string, object> unsupported = Field(root, "unsupported") as Dictionary<string, object>;
			if (unsupported != null)
			{
				foreach (KeyValuePair<string, object> kv in unsupported)
				{
					Unsupported[kv.Key] = Texts(kv.Value);
				}
			}
			Dictionary<string, object> game = Field(root, "game") as Dictionary<string, object>;
			if (game != null)
			{
				Locales.AddRange(Strings(Field(game, "locales")));
				Dictionary<string, object> map = Field(game, "locale_map") as Dictionary<string, object>;
				if (map != null)
				{
					foreach (KeyValuePair<string, object> kv in map)
					{
						LocaleMap[kv.Key] = (kv.Value != null) ? kv.Value.ToString() : "";
					}
				}
			}
		}

		private static object[] Strings2(object o)
		{
			object[] a = o as object[];
			if (a != null)
			{
				return a;
			}
			System.Collections.ArrayList l = o as System.Collections.ArrayList;
			return (l != null) ? l.ToArray() : new object[0];
		}

		// The PC's side of the clauses.
		// Within one choice, or one page sent to the library, the build's description and the PC's facts stay as they are:
		// read once (files on disk) instead of for each of the many questions the rules ask on the way.
		internal sealed class Batch : IDisposable
		{
			[ThreadStatic]
			private static Batch current;

			private readonly Batch outer;
			private readonly bool own;
			internal readonly Store S;
			internal readonly Card C;
			internal Rules R;
			internal Dictionary<string, bool> F;

			private Batch(Store s, Card card, Batch outer, bool own)
			{
				S = s;
				C = card;
				this.outer = outer;
				this.own = own;
			}

			public static Batch Open(Store s, Card card)
			{
				if (current != null && current.S == s && current.C == card)
				{
					return new Batch(s, card, current, false);
				}
				Batch b = new Batch(s, card, current, true);
				current = b;
				return b;
			}

			public void Dispose()
			{
				if (own)
				{
					current = outer;
				}
			}

			internal static Batch Of(Store s, Card card)
			{
				Batch b = current;
				return (b != null && b.S == s && (card == null || b.C == card)) ? b : null;
			}
		}

		// The description and the facts, from the batch open for this store (and card), else read now.
		public static Rules Of(Store s)
		{
			Batch b = Batch.Of(s, null);
			if (b == null)
			{
				return For(s);
			}
			if (b.R == null)
			{
				b.R = For(s);
			}
			return b.R;
		}

		public static Dictionary<string, bool> FactsOf(Store s, Card card)
		{
			Batch b = Batch.Of(s, card);
			if (b == null)
			{
				return Facts(s, card);
			}
			if (b.F == null)
			{
				b.F = Facts(s, card);
			}
			return b.F;
		}

		public static Dictionary<string, bool> Facts(Store s, Card card)
		{
			bool sandbar = SandBar.Chosen(s);
			Dictionary<string, bool> facts = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
			facts["nvidia"] = card.Nvidia;
			facts["dlss"] = Settings.DlssUsable(s, card);
			facts["fg_native"] = card.FgNative;
			facts["rtx50"] = card.Rtx50;
			facts["mfg_unlocker"] = Darner.Chosen(s) ? Darner.MfgThere(s) : (sandbar ? SandBar.MfgThere(s) : Settings.MfgUnlockerThere());
			facts["fsr_fg_files"] = Settings.FsrThere();
			return facts;
		}

		// One clause, against the facts and the settings as they will be used (value).
		public static bool Holds(string clause, Dictionary<string, bool> facts, Func<string, string> value)
		{
			string c = clause.Trim();
			int eq = c.IndexOf('=');
			if (eq < 0)
			{
				bool not = c.StartsWith("!", StringComparison.Ordinal);
				string name = not ? c.Substring(1).Trim() : c;
				bool fact;
				facts.TryGetValue(name, out fact);
				return fact != not;
			}
			bool negated = eq > 0 && c[eq - 1] == '!';
			string key = c.Substring(0, negated ? (eq - 1) : eq).Trim();
			string[] values = c.Substring(eq + 1).Split('|');
			string now = value(key) ?? "";
			bool any = false;
			foreach (string v in values)
			{
				if (v.Trim() == now)
				{
					any = true;
				}
			}
			return any != negated;
		}

		public static bool AllHold(string[] clauses, Dictionary<string, bool> facts, Func<string, string> value)
		{
			foreach (string c in clauses)
			{
				if (!Holds(c, facts, value))
				{
					return false;
				}
			}
			return true;
		}

		// The values of key that a rule in force takes away, each with the first rule that does.
		public Dictionary<string, Rule> Blocked(string key, string[] all, Dictionary<string, bool> facts, Func<string, string> value)
		{
			Dictionary<string, Rule> blocked = new Dictionary<string, Rule>();
			foreach (Rule rule in List)
			{
				string[] values;
				if (!rule.Block.TryGetValue(key, out values) || !AllHold(rule.If, facts, value))
				{
					continue;
				}
				foreach (string v in values)
				{
					if (v == "*")
					{
						if (all != null)
						{
							foreach (string a in all)
							{
								if (!blocked.ContainsKey(a))
								{
									blocked[a] = rule;
								}
							}
						}
					}
					else if (!blocked.ContainsKey(v))
					{
						blocked[v] = rule;
					}
				}
			}
			return blocked;
		}

		// The notes in force for key (and, if a note names one, for its value now).
		public List<string> NotesFor(string key, string current, string language, Dictionary<string, bool> facts, Func<string, string> value)
		{
			List<string> list = new List<string>();
			foreach (Note note in Notes)
			{
				if (note.Key != key || (note.Value != null && note.Value != current) || !AllHold(note.If, facts, value))
				{
					continue;
				}
				string text = Text(note.Text, language);
				if (text.Length > 0 && !list.Contains(text))
				{
					list.Add(text);
				}
			}
			return list;
		}

		// A text in the launcher's language: the whole tag, then its language, then English.
		public static string Text(Dictionary<string, string> texts, string language)
		{
			if (texts == null || texts.Count == 0)
			{
				return "";
			}
			string text;
			string lang = language ?? "";
			if (lang.Length > 0 && texts.TryGetValue(lang, out text))
			{
				return text;
			}
			int dash = lang.IndexOf('-');
			if (dash > 0 && texts.TryGetValue(lang.Substring(0, dash), out text))
			{
				return text;
			}
			if (texts.TryGetValue("en", out text))
			{
				return text;
			}
			foreach (string t in texts.Values)
			{
				return t;
			}
			return "";
		}

		// The game's language for the launcher's: its own tag if the game has it, a mapped one, else the first of the
		// game's tags in that language, else English. "" when the build names no languages (the PC's stays).
		public string GameLocale(string launcherTag)
		{
			if (string.IsNullOrEmpty(launcherTag) || Locales.Count == 0)
			{
				return "";
			}
			string mapped;
			if (LocaleMap.TryGetValue(launcherTag, out mapped) && mapped.Length > 0)
			{
				return mapped;
			}
			foreach (string l in Locales)
			{
				if (string.Equals(l, launcherTag, StringComparison.OrdinalIgnoreCase))
				{
					return l;
				}
			}
			string lang = launcherTag.Split('-')[0];
			foreach (string l in Locales)
			{
				if (string.Equals(l.Split('-')[0], lang, StringComparison.OrdinalIgnoreCase))
				{
					return l;
				}
			}
			return Locales.Contains("en-US") ? "en-US" : Locales[0];
		}
	}
}
