namespace Foxhound
{
	internal class Opt
	{
		public string Key;

		public string Label;

		public string Otherwise;

		public string Hint;

		public string[] Values;

		public string[] Names;

		public bool Live;

		public Opt(string key, string label, bool live, string otherwise, string[] values, string[] names, string hint)
		{
			Key = key;
			Label = label;
			Live = live;
			Otherwise = otherwise;
			Values = values;
			Names = names;
			Hint = hint;
		}
	}
}
