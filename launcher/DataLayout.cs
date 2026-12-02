// Brokestar's files, one tree for every engine (2026-12-02):
//   <root>\saves\                 each title's saves and storage, one for all engines (LEONIDA_DATA_DIR, VICTORY_DATA_DIR)
//   <root>\leonida\cache\         Leonida Continued's translated shaders and pipelines
//   <root>\sandbar\cache\         VIctory-SandBar's translated shaders and pipelines
//   <root>\sandbar\home\          SandBar's own settings (its F1 menu), logs and MFG Unlocker copy
// Each engine's shaders and pipelines are its own (their translators differ: one cache would be translated over and
// over), the saves are one. The root: the launcher's setting (data_root), else a data folder beside the launcher
// where it can write, else %LOCALAPPDATA%\Brokestar. The launcher's own settings of each engine (the Graphics page)
// are kept apart too (store keys <engine>.lx_*, LeonidaHost.cs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace Foxhound
{
    static class DataLayout
    {
        public static string Root(Store s)
        {
            string r = s.Get("data_root", "");
            if (r.Length > 0) return r;
            string here = Path.GetDirectoryName(Application.ExecutablePath);
            if (Writable(here)) return Path.Combine(here, "data");
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Brokestar");
        }

        static bool Writable(string dir)
        {
            try
            {
                foreach (var f in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
                {
                    string pf = Environment.GetFolderPath(f);
                    if (pf.Length > 0 && dir.StartsWith(pf, StringComparison.OrdinalIgnoreCase)) return false;
                }
                string probe = Path.Combine(dir, ".brokestar-write-test");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch (Exception) { return false; }
        }

        static string Made(string dir) { Directory.CreateDirectory(dir); return dir; }

        public static string Saves(Store s) { return Made(Path.Combine(Root(s), "saves")); }
        public static string Cache(Store s, string engine) { return Made(Path.Combine(Root(s), engine, "cache")); }
        public static string Home(Store s, string engine) { return Made(Path.Combine(Root(s), engine, "home")); }

        // Once: the folders an earlier launcher used on this PC (the engines' own on D:) move into the tree, and the
        // saves are seeded from the engines' copy saved to last (the old copies stay where they are). Called at the
        // launcher's start, before anything of ours runs; tried again on the next start while a folder could not move
        // (an engine still running holds it).
        public static void Migrate(Store s)
        {
            if (s.Get("layout", "") == "1") return;
            try
            {
                var old = new Dictionary<string, string> {
                    { @"D:\leonida-cache", @"leonida\cache" }, { @"D:\sandbar-cache", @"sandbar\cache" }, { @"D:\sandbar-home", @"sandbar\home" } };
                bool any = false, moved = true;
                foreach (var p in old) if (Directory.Exists(p.Key)) any = true;
                // The development PC's: its tree beside the old folders, on the same drive (a move, not a copy).
                if (any && s.Get("data_root", "").Length == 0) s.Set("data_root", @"D:\Brokestar");
                string root = Root(s);
                Directory.CreateDirectory(root);
                foreach (var p in old)
                {
                    string to = Path.Combine(root, p.Value);
                    if (!Directory.Exists(p.Key) || Directory.Exists(to)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    try { Directory.Move(p.Key, to); } catch (Exception) { moved = false; }
                }
                // The saves: from the copy saved to last, unless there are some already.
                string saves = Path.Combine(root, "saves");
                if (!Directory.Exists(saves) || Directory.GetFileSystemEntries(saves).Length == 0)
                {
                    string newest = null; DateTime at = DateTime.MinValue;
                    foreach (string d in new[] { s.Get("leonida_data", @"D:\leonida-data"), @"D:\sandbar-data", @"D:\ztrx-data",
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "victory", "data") })
                    {
                        if (!Directory.Exists(d)) continue;
                        foreach (string f in Directory.GetFiles(d, "*", SearchOption.AllDirectories))
                        {
                            if (!Kept(f.Substring(d.Length))) continue;
                            DateTime t = File.GetLastWriteTimeUtc(f);
                            if (t > at) { at = t; newest = d; }
                        }
                    }
                    if (newest != null) CopySaves(newest, saves);
                }
                if (moved) s.Set("layout", "1");
                s.Save();
            }
            catch (Exception) { }
        }

        // What of a data folder is the player's: each title's saves and storage (its settings), not the crash dumps,
        // temp files and logs beside them.
        static bool Kept(string rel)
        {
            string r = rel.Replace('/', '\\');
            return (r.IndexOf(@"\saves\", StringComparison.OrdinalIgnoreCase) >= 0 || r.IndexOf(@"\storage\", StringComparison.OrdinalIgnoreCase) >= 0)
                && r.IndexOf(@"\temp\", StringComparison.OrdinalIgnoreCase) < 0
                && !r.EndsWith(".dmp", StringComparison.OrdinalIgnoreCase) && !r.EndsWith(".log", StringComparison.OrdinalIgnoreCase);
        }

        static void CopySaves(string from, string to)
        {
            foreach (string f in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            {
                string rel = f.Substring(from.Length).TrimStart(Path.DirectorySeparatorChar);
                if (!Kept(Path.DirectorySeparatorChar + rel)) continue;
                string dest = Path.Combine(to, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                if (!File.Exists(dest)) File.Copy(f, dest);
            }
        }
    }
}
