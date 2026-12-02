using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Foxhound
{
	internal class ControlSet
	{
		public static readonly string FilePath = Path.Combine(Store.Dir, "controls.txt");

		public static readonly string[] Names = new string[24]
		{
			"menu", "view", "a", "b", "x", "y", "up", "down", "left", "right",
			"lb", "rb", "ls", "rs", "lt", "rt", "move_up", "move_down", "move_left", "move_right",
			"look_up", "look_down", "look_left", "look_right"
		};

		public static readonly string[] Labels = new string[24]
		{
			"Menu (Start)", "View (Back)", "A", "B", "X", "Y", "D-pad up", "D-pad down", "D-pad left", "D-pad right",
			"Left bumper (LB)", "Right bumper (RB)", "Left stick click (LS)", "Right stick click (RS)", "Left trigger (LT)", "Right trigger (RT)", "Move forward", "Move back", "Move left", "Move right",
			"Look up", "Look down", "Look left", "Look right"
		};

		private static readonly int[] Defaults = new int[48]
		{
			27, 0, 9, 0, 13, 32, 8, 0, 88, 0,
			89, 0, 38, 0, 40, 0, 37, 0, 39, 0,
			81, 0, 69, 0, 70, 16, 72, 4, 90, 2,
			67, 1, 87, 0, 83, 0, 65, 0, 68, 0,
			73, 0, 75, 0, 74, 0, 76, 0
		};

		public readonly int[] Keys = new int[48];

		public bool Mouse = true;

		public double Sensitivity = 1.0;

		public bool InvertY;

		public double Deadzone = 0.2;

		public ControlSet()
		{
			Reset();
		}

		public void Reset()
		{
			Array.Copy(Defaults, Keys, Keys.Length);
			Mouse = true;
			Sensitivity = 1.0;
			InvertY = false;
			Deadzone = 0.2;
		}

		public static ControlSet Load()
		{
			ControlSet controlSet = new ControlSet();
			if (!File.Exists(FilePath))
			{
				return controlSet;
			}
			try
			{
				string[] array = File.ReadAllLines(FilePath);
				foreach (string text in array)
				{
					string[] array2 = text.Split(new char[2] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
					if (array2.Length < 2)
					{
						continue;
					}
					if (array2[0] == "mouse")
					{
						controlSet.Mouse = array2[1] != "0";
						continue;
					}
					if (array2[0] == "invert_y")
					{
						controlSet.InvertY = array2[1] == "1";
						continue;
					}
					double result;
					if (array2[0] == "sensitivity" && double.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result))
					{
						controlSet.Sensitivity = result;
						continue;
					}
					if (array2[0] == "deadzone" && double.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result))
					{
						controlSet.Deadzone = result;
						continue;
					}
					int num = Array.IndexOf(Names, array2[0]);
					if (num < 0)
					{
						continue;
					}
					for (int j = 0; j < 2; j++)
					{
						int result2 = 0;
						if (j + 1 < array2.Length)
						{
							int.TryParse(array2[j + 1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result2);
						}
						controlSet.Keys[2 * num + j] = result2 & 0xFF;
					}
				}
			}
			catch (IOException)
			{
			}
			return controlSet;
		}

		public void Save()
		{
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < Names.Length; i++)
			{
				stringBuilder.AppendFormat(CultureInfo.InvariantCulture, "{0} {1:X2} {2:X2}\n", Names[i], Keys[2 * i], Keys[2 * i + 1]);
			}
			stringBuilder.AppendFormat(CultureInfo.InvariantCulture, "mouse {0}\nsensitivity {1:0.##}\ninvert_y {2}\ndeadzone {3:0.##}\n", Mouse ? 1 : 0, Sensitivity, InvertY ? 1 : 0, Deadzone);
			try
			{
				Directory.CreateDirectory(Store.Dir);
				File.WriteAllText(FilePath, stringBuilder.ToString());
			}
			catch (IOException)
			{
			}
		}

		public static string KeyName(int vk)
		{
			switch (vk)
			{
			case 0:
				return "-";
			case 1:
				return "Mouse left";
			case 2:
				return "Mouse right";
			case 4:
				return "Mouse middle";
			case 5:
				return "Mouse side 1";
			case 6:
				return "Mouse side 2";
			case 8:
				return "Backspace";
			case 9:
				return "Tab";
			case 13:
				return "Enter";
			case 16:
				return "Shift";
			case 17:
				return "Ctrl";
			case 18:
				return "Alt";
			case 20:
				return "Caps Lock";
			case 27:
				return "Esc";
			case 32:
				return "Space";
			case 33:
				return "Page Up";
			case 34:
				return "Page Down";
			case 35:
				return "End";
			case 36:
				return "Home";
			case 37:
				return "Left";
			case 38:
				return "Up";
			case 39:
				return "Right";
			case 40:
				return "Down";
			case 45:
				return "Insert";
			case 46:
				return "Delete";
			default:
				if (vk < 65 || vk > 90)
				{
					break;
				}
				goto case 48;
			case 48:
			case 49:
			case 50:
			case 51:
			case 52:
			case 53:
			case 54:
			case 55:
			case 56:
			case 57:
				return ((char)vk).ToString();
			}
			if (vk >= 96 && vk <= 105)
			{
				return "Num " + (vk - 96);
			}
			if (vk >= 112 && vk <= 135)
			{
				return "F" + (vk - 111);
			}
			return ((Keys)vk).ToString();
		}
	}
}
