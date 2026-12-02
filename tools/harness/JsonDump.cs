using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Foxhound
{
	internal static class JsonDump
	{
		public static string Options(Store store, Card card)
		{
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			Opt[] array = Settings.Options(card);
			string[] keys = Leonida.Keys;
			foreach (string key in keys)
			{
				if (key.StartsWith("lx_", StringComparison.Ordinal))
				{
					dictionary[key] = new
					{
						values = Leonida.Values(key),
						names = Leonida.Names(store, card, key),
						missing = new List<string>(),
						disabled = Leonida.Unavailable(store, card, key),
						current = Leonida.Effective(store, card, key),
						enabled = (!(key == "lx_fg") || !(Leonida.Get(store, "lx_rt") == "on")),
						group = Leonida.Group(key),
						title = Leonida.Title(store, key),
						labels = true,
						control = Leonida.Control(key),
						on = Leonida.ToggleOn(key),
						order = Leonida.Order(key, Leonida.Values(key)),
						info = Leonida.Info(store, card, key)
					};
					continue;
				}
				Opt opt = Array.Find(array, (Opt o) => o.Key == key);
				if (opt != null)
				{
					dictionary[opt.Key] = new
					{
						values = opt.Values,
						names = opt.Names,
						missing = new List<string>(),
						disabled = new List<string>(),
						current = store.Get(opt.Key, opt.Otherwise),
						enabled = true,
						group = Leonida.Group(opt.Key),
						title = (string)null,
						labels = false,
						control = Leonida.Control(opt.Key),
						on = (string)null,
						order = opt.Values,
						info = new Dictionary<string, string>()
					};
				}
			}
			return new JavaScriptSerializer().Serialize(dictionary);
		}
	}
}
