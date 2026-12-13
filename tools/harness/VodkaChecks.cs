using System;
using System.IO;

namespace Foxhound
{
	internal static class VodkaChecks
	{
		internal static void Run()
		{
			string here = Path.Combine(Path.GetTempPath(), "Brokestar VODKA " + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(here);
			try
			{
				var store = new Store();
				store.Set("launcher_language", "ru-RU");
				store.Set("larp.hdr", "on");
				string game = Path.Combine(here, "Game Files", "game_scarlett_master.exe");
				string cache = Path.Combine(here, "custom cache");
				string shaders = Path.Combine(here, "vodka", "shader-replace");
				Directory.CreateDirectory(shaders);
				File.WriteAllText(Path.Combine(shaders, "0000000000000000.pixel.dxil"), "fixture");
				string data = Path.Combine(here, "larp-data");
				string title = Path.Combine(data, "7952987A");
				Directory.CreateDirectory(title);
				File.WriteAllLines(Path.Combine(title, "menu_style.ini"), new[] {
					"console = series-s", "display_mode = windowed", "perf_overlay = mini",
					"stream_budget = 4000", "card_budget = 8192", "prompts = keys"
				});
				string settings = Path.Combine(title, "settings.ini");
				File.WriteAllLines(settings, new[] { "[picture]", "gamma = 12", "upscaler = fsr", "resolution = 1920X1080" });
				string old = Path.Combine(data, "controls.ini");
				const string original = "move_up = J\nsensitivity = 1.5\ninvert_y = 1\nflight_gear = NumAdd\n";
				File.WriteAllText(old, original);

				Larp.Migrate(store, here);
				var env = Larp.EnvironmentFor(store, here, game, cache);
				Check(Larp.Runtime(here) == Path.Combine(here, "vodka", "vodka.exe"));
				Check(env["LARP_GAME_DIR"] == Path.GetDirectoryName(game));
				Check(env["LARP_DATA_DIR"] == data && env["LARP_CACHE_DIR"] == cache);
				Check(env["LARP_SHADER_REPLACE"] == shaders && env["LARP_GAME_LANGUAGE"] == "ru-RU");
				Check(env["LARP_PERF_OVERLAY"] == "mini" && env["LARP_MNK"] == "1");
				string bindings = Path.Combine(data, "bindings.ini");
				Check(env["LARP_MNK_BINDINGS"] == bindings);
				Check(Larp.Arguments(store, here, game) == "run \"" + game +
					"\" --execute --console series-s --stream-budget 4000 --card-budget 8192 -- -skipToIIS");

				// A partial legacy file must still produce a complete VODKA layout.
				var keys = Larp.Entries(File.ReadAllText(bindings));
				Check(keys["MoveUp"] == "J" && keys["MoveRight"] == "D" && keys["Horn"] == "N");
				Check(keys["AircraftGear"] == "0x6B" && keys["Prompts"] == "keys");
				Check(keys["Sensitivity"] == "0.2025" && keys["InvertY"] == "1");
				var picture = Larp.Entries(File.ReadAllText(settings));
				Check(picture["gamma"] == "12" && picture["upscaler"] == "fsr");
				Check(picture["hdr"] == "on" && picture["display_mode"] == "windowed");

				Check(!picture.ContainsKey("resolution") && env["LARP_RESOLUTION"] == "1920x1080");
				// Both console presets must honor the same explicit output size.
				Larp.Set(store, here, "console", "series-x");
				Larp.Set(store, here, "display_mode", "borderless");
				Larp.Migrate(store, here);
				Check(Larp.Arguments(store, here, game).Contains("--console series-x"));
				Check(Larp.Open(here).Picture["display_mode"] == "borderless");
				Check(Larp.EnvironmentFor(store, here, game, cache)["LARP_RESOLUTION"] == "1920x1080");
				Larp.Set(store, here, "resolution", "2560x1600");
				File.AppendAllText(settings, "resolution = 3840x2160\n");
				Larp.Migrate(store, here);
				Check(Larp.EnvironmentFor(store, here, game, cache)["LARP_RESOLUTION"] == "2560x1600");
				Check(!Larp.Open(here).Picture.ContainsKey("resolution"));
				Larp.Set(store, here, "resolution", "default");
				Check(!Larp.EnvironmentFor(store, here, game, cache).ContainsKey("LARP_RESOLUTION"));

				LarpControls.Handle(here, new[] { "ctl", "larp", "bind", "move_left", "80" });
				Larp.Migrate(store, here);
				Check(Larp.Entries(File.ReadAllText(bindings))["MoveLeft"] == "P");
				LarpControls.Handle(here, new[] { "ctl", "larp", "reset", "all" });
				Check(Larp.Entries(File.ReadAllText(bindings))["AircraftGear"] == "Num2");
				Check(File.ReadAllText(old) == original);
				Console.WriteLine("VODKA profile migration, controls, paths and launch options passed.");
			}
			finally { Directory.Delete(here, true); }
		}

		private static void Check(bool success, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
		{
			if (!success) throw new InvalidOperationException("VODKA regression at line " + line);
		}
	}
}
