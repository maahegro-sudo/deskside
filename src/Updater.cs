// Finds, checks and installs new versions from the project's GitHub releases. Sends nothing about this PC.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace Deskside
{
    class Update
    {
        const string Latest = "https://api.github.com/repos/maahegro-sudo/deskside/releases/latest";
        const string Recent = "https://api.github.com/repos/maahegro-sudo/deskside/releases?per_page=10";
        const string Downloads = "https://github.com/maahegro-sudo/deskside/releases/download/";

        public Version Version; public string Installer;

        public static Version Current { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return new Version(v.Major, v.Minor, v.Build); } }

        // Only a copy put here by the installer can be replaced by it.
        public static bool Possible { get { return File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uninstall.exe")); } }

        // What changed in this version, if GitHub built it.
        public static string Notes { get { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Notes.md")) return s == null ? null : new StreamReader(s).ReadToEnd().Replace("\r", "").Trim(); } }

        // Downloads the newest version if it's newer than this one and not the one already downloaded, or returns null. Slow, so not for the window's thread.
        public static Update Fetch(Update have = null)
        {
            var release = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(System.Text.Encoding.UTF8.GetString(Get(Latest)));
            Version version; if (!Version.TryParse(((string)release["tag_name"]).TrimStart('v'), out version) || version <= Current) return null;
            if (have != null && have.Version == version && File.Exists(have.Installer)) return null;
            string name = "Deskside-Setup-" + version + ".exe";
            var asset = ((object[])release["assets"]).Cast<Dictionary<string, object>>().FirstOrDefault(a => name.Equals(a["name"]));
            if (asset == null) throw new InvalidDataException("the new version has no installer yet");
            string url = (string)asset["browser_download_url"]; object digest; asset.TryGetValue("digest", out digest);
            if (!url.StartsWith(Downloads, StringComparison.Ordinal)) throw new InvalidDataException("the download is somewhere unexpected");

            var bytes = Get(url); string sum;
            using (var sha = SHA256.Create()) sum = "sha256:" + BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            if (!sum.Equals(digest)) throw new InvalidDataException("the download doesn't match GitHub's checksum");
            string folder = Path.Combine(Path.GetTempPath(), "Deskside-update"), file = Path.Combine(folder, name);
            Directory.CreateDirectory(folder);
            foreach (string old in Directory.GetFiles(folder, "Deskside-Setup-*.exe")) try { File.Delete(old); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            File.WriteAllBytes(file, bytes);
            if (AssemblyName.GetAssemblyName(file).Version.ToString(3) != version.ToString(3)) throw new InvalidDataException("the download is a different version than it says");
            return new Update { Version = version, Installer = file };
        }

        // What changed in this version and the ones before it, newest first: version, then text.
        public static List<KeyValuePair<Version, string>> History()
        {
            var list = new List<KeyValuePair<Version, string>>();
            foreach (var release in ((object[])new JavaScriptSerializer().DeserializeObject(System.Text.Encoding.UTF8.GetString(Get(Recent)))).Cast<Dictionary<string, object>>())
            {
                Version v; if (!Version.TryParse(((string)release["tag_name"]).TrimStart('v'), out v) || v > Current) continue;
                list.Add(new KeyValuePair<Version, string>(v, ((string)release["body"] ?? "").Replace("\r", "").Trim()));
            }
            return list.OrderByDescending(r => r.Key).ToList();
        }

        static byte[] Get(string url)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var ask = (HttpWebRequest)WebRequest.Create(url); ask.UserAgent = "Deskside"; ask.Timeout = ask.ReadWriteTimeout = 20000;
            ask.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            using (var answer = ask.GetResponse()) using (var from = answer.GetResponseStream()) using (var to = new MemoryStream()) { from.CopyTo(to); return to.ToArray(); }
        }

        // The installer waits for this program to close, replaces it and, if asked, opens it again.
        public void Install(bool reopen, string how)
        {
            Process.Start(new ProcessStartInfo(Installer, "/quiet /update" + (reopen ? " /reopen" : "") + how) { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        }
    }
}
