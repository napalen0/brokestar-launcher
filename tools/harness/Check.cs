using System;
using System.Collections.Generic;

namespace Foxhound
{
	internal static class Check
	{
		private static readonly string[] Main = new string[6] { "lx_console", "lx_upscaler", "lx_quality", "lx_fg", "lx_rt", "lx_model" };

		private static Store State(string engine, string[] v)
		{
			Store store = Store.Load();
			store.Set("engine", engine);
			for (int i = 0; i < Main.Length; i++)
			{
				store.Set(Main[i], v[i]);
			}
			return store;
		}

		public static void Run(Card card)
		{
			Store.Frozen = true;
			Dictionary<string, int> problems = new Dictionary<string, int>();
			Dictionary<string, string> example = new Dictionary<string, string>();
			Action<string, string> action = (string kind, string what) =>
			{
				int value;
				problems.TryGetValue(kind, out value);
				problems[kind] = value + 1;
				if (!example.ContainsKey(kind))
				{
					example[kind] = what;
				}
			};
			int num = 0;
			int num2 = 0;
			string[] array = new string[2] { "leonida", "sandbar" };
			foreach (string text in array)
			{
				string[] array2 = Leonida.Values("lx_console");
				foreach (string text2 in array2)
				{
					string[] array3 = Leonida.Values("lx_upscaler");
					foreach (string text3 in array3)
					{
						string[] array4 = Leonida.Values("lx_quality");
						foreach (string text4 in array4)
						{
							string[] array5 = Leonida.Values("lx_fg");
							foreach (string text5 in array5)
							{
								string[] array6 = Leonida.Values("lx_rt");
								foreach (string text6 in array6)
								{
									string[] array7 = new string[2] { "auto", "F" };
									foreach (string text7 in array7)
									{
										string[] array8 = new string[6] { text2, text3, text4, text5, text6, text7 };
										string text8 = text + " " + string.Join(" ", array8);
										Store s = State(text, array8);
										Leonida.Normalize(s, card);
										num++;
										string[] main = Main;
										foreach (string text9 in main)
										{
											string text10 = Leonida.Effective(s, card, text9);
											if (Leonida.Unavailable(s, card, text9).Contains(text10))
											{
												action("shown value greyed: " + text9, text8 + " -> " + text10);
											}
										}
										string text11 = Leonida.Effective(s, card, "lx_fg");
										string text12 = Leonida.Effective(s, card, "lx_upscaler");
										if (text11 != "off" && Leonida.Get(s, "lx_rt") == "on")
										{
											action("start: frame generation with ray tracing", text8);
										}
										if (text11 != "off" && text == "leonida" && text12 == "fsr")
										{
											action("start: frame generation with the game's FSR", text8);
										}
										if (text11 != "off" && text == "sandbar" && text12 != "dlss")
										{
											action("start: SandBar frame generation without DLSS", text8);
										}
										main = Main;
										foreach (string text9 in main)
										{
											string[] array9 = Leonida.Values(text9);
											foreach (string text13 in array9)
											{
												if (Leonida.Unavailable(s, card, text9).Contains(text13))
												{
													continue;
												}
												Store s2 = State(text, array8);
												Leonida.Normalize(s2, card);
												Leonida.Pick(s2, card, text9, text13);
												num2++;
												string text14 = Leonida.Effective(s2, card, text9);
												if (text14 != text13)
												{
													action("picked value not kept: " + text9, text8 + " pick " + text13 + " -> " + text14);
												}
												string[] main2 = Main;
												foreach (string text15 in main2)
												{
													if (!(text15 == text9))
													{
														string text16 = Leonida.Effective(s, card, text15);
														string text17 = Leonida.Effective(s2, card, text15);
														if (text16 != text17)
														{
															action("side effect: " + text9 + "=" + text13 + " changes " + text15 + " " + text16 + "->" + text17, text8);
														}
													}
												}
											}
										}
									}
								}
							}
						}
					}
				}
			}
			Console.WriteLine(num + " states, " + num2 + " picks");
			foreach (KeyValuePair<string, int> item in problems)
			{
				Console.WriteLine(item.Value.ToString().PadLeft(6) + "  " + item.Key + "   e.g. " + example[item.Key]);
			}
			if (problems.Count == 0)
			{
				Console.WriteLine("no problems");
			}
		}
	}
}
