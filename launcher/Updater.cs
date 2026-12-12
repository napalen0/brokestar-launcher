// Brokestar Launcher's own updates, with no server of ours: the latest release of its GitHub repository.
//   1. At the start, api.github.com/repos/<repo>/releases/latest: its tag (v1.2) against this exe's version.
//   2. On the player's word, its zip (Brokestar-Launcher-*.zip) is downloaded and its SHA-256 checked: the one GitHub
//      gives for the asset (digest), else a "SHA-256: <hex>" line in the release notes. With neither, nothing is
//      installed: the release page opens instead.
//   3. The zip is unpacked beside the launcher (.update\), and each of its files takes the place of the old one: the
//      old one is renamed to <name>.old first (Windows lets a running exe or a loaded DLL be renamed, not replaced),
//      and put back if anything fails. Files the zip does not have (saves, caches, settings) are not touched.
//   4. The new exe starts (--updated: it waits for this one to close) and deletes the .old files.
// The repository: Repo below, or the launcher's setting update_repo. update_feed (a URL of a JSON like the API's)
// stands in for GitHub in tests.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Foxhound
{
    internal static class Updater
    {
        // The GitHub repository the releases are published in (owner/name).
        public const string Repo = "napalen0/brokestar-launcher";

        public const string Exe = "Brokestar Launcher.exe";

        public class Release
        {
            public string Tag, Version, Page, Url, Sha256;
            public long Size;
        }

        public static Version Current
        {
            get
            {
                var a = Assembly.GetExecutingAssembly();
                var info = (AssemblyInformationalVersionAttribute[])a.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                Version v;
                return (info.Length > 0 && TryVersion(info[0].InformationalVersion, out v)) ? v : a.GetName().Version;
            }
        }

        public static string CurrentText { get { return Text(Current); } }

        static string Text(Version v)
        {
            return v.Build > 0 ? v.ToString(3) : v.ToString(2);
        }

        static bool TryVersion(string s, out Version v)
        {
            v = null;
            if (s == null) return false;
            Match m = Regex.Match(s.Trim(), @"^[vV]?(\d+(?:\.\d+){1,3})");
            if (!m.Success) { int major; if (int.TryParse(s.Trim().TrimStart('v', 'V'), out major)) { v = new Version(major, 0); return true; } return false; }
            return Version.TryParse(m.Groups[1].Value, out v);
        }

        static string Feed(Store s)
        {
            string feed = s.Get("update_feed", "");
            if (feed.Length > 0) return feed;
            string repo = s.Get("update_repo", Repo);
            if (!Regex.IsMatch(repo, @"^[A-Za-z0-9-]+/[A-Za-z0-9._-]+$") || repo.StartsWith("OWNER/")) return null;
            return "https://api.github.com/repos/" + repo + "/releases/latest";
        }

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            var c = new WebClient();
            c.Headers[HttpRequestHeader.UserAgent] = "Brokestar-Launcher";
            c.Encoding = Encoding.UTF8;
            return c;
        }

        // The latest release when it is newer than this launcher, else null. Off the UI thread: it waits on the network.
        public static Release Check(Store s)
        {
            string feed = Feed(s);
            if (feed == null) return null;
            string json;
            using (WebClient c = Client())
            {
                c.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                json = c.DownloadString(feed);
            }
            var root = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) return null;
            if (true.Equals(Field(root, "draft")) || true.Equals(Field(root, "prerelease"))) return null;
            string tag = Field(root, "tag_name") as string;
            Version latest;
            if (!TryVersion(tag, out latest) || latest <= Current) return null;
            var r = new Release { Tag = tag, Version = Text(latest), Page = Field(root, "html_url") as string ?? "" };
            if (!r.Page.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase)) r.Page = "";
            var assets = Field(root, "assets") as object[];
            if (assets != null)
                foreach (object o in assets)
                {
                    var asset = o as Dictionary<string, object>;
                    string name = asset == null ? null : Field(asset, "name") as string;
                    if (name == null || !name.StartsWith("Brokestar-Launcher", StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                    r.Url = Field(asset, "browser_download_url") as string;
                    object size = Field(asset, "size");
                    if (size != null) r.Size = Convert.ToInt64(size);
                    string digest = Field(asset, "digest") as string;
                    if (digest != null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) r.Sha256 = digest.Substring(7).ToLowerInvariant();
                    break;
                }
            if (r.Sha256 == null)
            {
                Match m = Regex.Match(Field(root, "body") as string ?? "", @"SHA-?256[^0-9A-Fa-f]{0,20}([0-9A-Fa-f]{64})", RegexOptions.IgnoreCase);
                if (m.Success) r.Sha256 = m.Groups[1].Value.ToLowerInvariant();
            }
            return r;
        }

        static object Field(Dictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) ? v : null;
        }

        // Can it be installed here: a zip with its SHA-256, and a launcher folder the launcher can write.
        public static bool Installable(Release r, string here)
        {
            if (r == null || string.IsNullOrEmpty(r.Url) || r.Sha256 == null || r.Sha256.Length != 64) return false;
            if (!r.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !r.Url.StartsWith("http://127.0.0.1", StringComparison.OrdinalIgnoreCase)) return false;
            try
            {
                string probe = Path.Combine(here, ".update-write-test");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch (Exception) { return false; }
        }

        // The zip, downloaded and checked; progress in percent. Throws when it is not the one the release names.
        public static string Download(Release r, Action<int> progress)
        {
            string dir = Path.Combine(Path.GetTempPath(), "Brokestar-update");
            Directory.CreateDirectory(dir);
            string zip = Path.Combine(dir, "Brokestar-Launcher-" + r.Version + ".zip");
            using (WebClient c = Client())
            {
                var done = new System.Threading.ManualResetEvent(false);
                Exception failed = null;
                c.DownloadProgressChanged += (s, e) => progress(e.TotalBytesToReceive > 0 ? (int)(e.BytesReceived * 100 / e.TotalBytesToReceive) : (r.Size > 0 ? (int)(e.BytesReceived * 100 / r.Size) : 0));
                c.DownloadFileCompleted += (s, e) => { failed = e.Error; done.Set(); };
                c.DownloadFileAsync(new Uri(r.Url), zip);
                done.WaitOne();
                if (failed != null) throw failed;
            }
            string sum;
            using (var sha = SHA256.Create())
            using (FileStream f = File.OpenRead(zip))
                sum = BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
            if (sum != r.Sha256)
            {
                File.Delete(zip);
                throw new InvalidDataException("The download's SHA-256 is not the release's.");
            }
            return zip;
        }

        // The zip's files in place of the launcher's; all of them or (put back) none.
        public static void Install(string zip, string here)
        {
            string stage = Path.Combine(here, ".update");
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
            try
            {
                ZipFile.ExtractToDirectory(zip, stage);
                if (!File.Exists(Path.Combine(stage, Exe))) throw new InvalidDataException("The release has no " + Exe + ".");
                string list = Path.Combine(here, ".update-old.txt");
                var pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(list)) pending.UnionWith(File.ReadAllLines(list));
                var swapped = new List<string>();
                var backups = new Dictionary<string, string>();
                try
                {
                    foreach (string from in Directory.GetFiles(stage, "*", SearchOption.AllDirectories))
                    {
                        string rel = from.Substring(stage.Length).TrimStart(Path.DirectorySeparatorChar);
                        if (rel.Contains("..")) continue;
                        string to = Path.Combine(here, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(to));
                        if (File.Exists(to))
                        {
                            // A previous launcher may still be running from .old. Keep that backup
                            // and its cleanup entry until the next successful restart.
                            string old = to + ".old";
                            for (int n = 1; File.Exists(old) || Directory.Exists(old); n++)
                                old = to + "." + n + ".old";
                            File.Move(to, old);
                            backups.Add(to, old);
                        }
                        File.Move(from, to);
                        swapped.Add(to);
                    }
                    // Commit the cleanup list with the install. If this fails the previous list
                    // must remain valid and only this attempt's backups should be restored.
                    pending.UnionWith(backups.Values);
                    string next = Path.Combine(stage, ".update-old.txt");
                    File.WriteAllLines(next, pending);
                    if (File.Exists(list)) File.Replace(next, list, null);
                    else File.Move(next, list);
                }
                catch (Exception)
                {
                    foreach (string to in swapped) { try { File.Delete(to); } catch (Exception) { } }
                    foreach (var backup in backups) { try { File.Move(backup.Value, backup.Key); } catch (Exception) { } }
                    throw;
                }
            }
            finally
            {
                try { Directory.Delete(stage, true); } catch (Exception) { }
            }
            try { File.Delete(zip); } catch (Exception) { }
        }

        public static void Restart(string here)
        {
            Process.Start(new ProcessStartInfo(Path.Combine(here, Exe), "--updated") { UseShellExecute = false, WorkingDirectory = here });
        }

        public static void Log(string line)
        {
            try
            {
                Directory.CreateDirectory(Store.LogDir);
                File.AppendAllText(Path.Combine(Store.LogDir, "update.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + line + Environment.NewLine);
            }
            catch (Exception) { }
        }

        // After an update: the old files, now unused.
        public static void CleanUp(string here)
        {
            string list = Path.Combine(here, ".update-old.txt");
            try
            {
                if (!File.Exists(list)) return;
                bool all = true;
                foreach (string old in File.ReadAllLines(list))
                {
                    if (!old.EndsWith(".old", StringComparison.Ordinal) || !old.StartsWith(here, StringComparison.OrdinalIgnoreCase)) continue;
                    try { if (File.Exists(old)) File.Delete(old); } catch (Exception) { all = false; }
                }
                if (all) File.Delete(list);
            }
            catch (Exception) { }
        }
    }
}
