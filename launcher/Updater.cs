// Looks for a newer version on the public GitHub page, downloads it, checks it and swaps it in.
// It only reads public pages, so it needs no key or sign-in, and it sends nothing about the player.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;

class Release
{
    public Version Version;
    public string Url;
    public string Sha256;
    public long Size;
}

static class Updater
{
#if TEST
    const string Api = "http://localhost:8765/latest.json";
    const string DownloadStart = "http://localhost:8765/";
#else
    const string Api = "https://api.github.com/repos/chrischen0707pro/Storm-City-Game/releases/latest";
    const string DownloadStart = "https://github.com/chrischen0707pro/Storm-City-Game/releases/download/";
#endif
    const string ZipName = "Storm-City-Game.zip";
    const string LauncherName = "Storm City.exe";

    static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Game = Path.Combine(Root, "Game");
    static readonly string OldGame = Path.Combine(Root, "Game_old");
    static readonly string Work = Path.Combine(Root, "_update");
    static readonly string OldLauncher = Path.Combine(Root, "Storm City.old.exe");

    public static volatile bool Cancel;

    public static Version Installed()
    {
        try { return Version.Parse(File.ReadAllText(Path.Combine(Game, "version.txt")).Trim()); }
        catch { return new Version(1, 0); }
    }

    // Puts things right if the last update was cut off, then removes what it left behind.
    public static void CleanUp()
    {
        try { if (!Directory.Exists(Game) && Directory.Exists(OldGame)) Directory.Move(OldGame, Game); } catch { }
        if (Directory.Exists(Game)) TryDelete(OldGame);
        TryDelete(Work);
        for (int i = 0; i < 10 && File.Exists(OldLauncher); i++)
        {
            try { File.Delete(OldLauncher); } catch { Thread.Sleep(200); }
        }
    }

    static void TryDelete(string folder)
    {
        try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch { }
    }

    static HttpWebRequest Ask(string url)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        HttpWebRequest q = (HttpWebRequest)WebRequest.Create(url);
        q.UserAgent = "StormCityLauncher";
        q.Timeout = 15000;
        q.ReadWriteTimeout = 30000;
        return q;
    }

    // Returns the newer version, or null when this one is up to date.
    public static Release Check()
    {
        string json;
        using (WebResponse a = Ask(Api).GetResponse())
        using (StreamReader s = new StreamReader(a.GetResponseStream())) json = s.ReadToEnd();
        Dictionary<string, object> d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
        Version v = Version.Parse(((string)d["tag_name"]).TrimStart('v'));
        if (v <= Installed()) return null;
        foreach (object o in (System.Collections.IEnumerable)d["assets"])
        {
            Dictionary<string, object> f = (Dictionary<string, object>)o;
            if ((string)f["name"] != ZipName) continue;
            object digest;
            f.TryGetValue("digest", out digest);
            string sum = digest as string;
            string url = (string)f["browser_download_url"];
            if (sum == null || !sum.StartsWith("sha256:") || !url.StartsWith(DownloadStart, StringComparison.Ordinal)) return null;
            Release r = new Release();
            r.Version = v; r.Url = url; r.Sha256 = sum.Substring(7); r.Size = Convert.ToInt64(f["size"]);
            return r;
        }
        return null;
    }

    public static bool GameRunning()
    {
        foreach (string n in new string[] { "StormCity", "StormCity-Win64-Shipping" })
        {
            Process[] found = Process.GetProcessesByName(n);
            foreach (Process p in found) p.Dispose();
            if (found.Length > 0) return true;
        }
        return false;
    }

    static void StopIfCancelled() { if (Cancel) throw new OperationCanceledException(); }

    // Nothing in the installed game is touched until the new one is downloaded, checked and unpacked.
    public static void Install(Release r, Action<int, string> say)
    {
        if (GameRunning()) throw new Exception("Close the game first, then try again.");
        DriveInfo drive = new DriveInfo(Path.GetPathRoot(Root));
        if (drive.AvailableFreeSpace < r.Size * 3) throw new Exception("There is not enough free space. The update needs about " + (r.Size * 3 / 1000000) + " MB.");
        TryDelete(Work);
        Directory.CreateDirectory(Work);
        try
        {
            string zip = Path.Combine(Work, "game.zip");
            Download(r, zip, say);
            say(100, "Checking the download...");
            using (SHA256 sha = SHA256.Create())
            using (FileStream f = File.OpenRead(zip))
                if (!string.Equals(BitConverter.ToString(sha.ComputeHash(f)).Replace("-", ""), r.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("The download was damaged. Please try again.");
            StopIfCancelled();
            string fresh = Path.Combine(Work, "new");
            Unpack(zip, fresh, say);
            string pack = Path.Combine(fresh, "Storm-City-Game");
            if (!File.Exists(Path.Combine(pack, "Game", "StormCity.exe")) || !File.Exists(Path.Combine(pack, "Game", "version.txt")) || !File.Exists(Path.Combine(pack, LauncherName)))
                throw new Exception("The download is missing some files.");
            StopIfCancelled();
            if (GameRunning()) throw new Exception("Close the game first, then try again.");
            say(100, "Installing...");
            Swap(pack);
        }
        finally { TryDelete(Work); }
    }

    static void Download(Release r, string zip, Action<int, string> say)
    {
        using (WebResponse a = Ask(r.Url).GetResponse())
        using (Stream s = a.GetResponseStream())
        using (FileStream f = File.Create(zip))
        {
            byte[] b = new byte[1 << 17];
            long done = 0; int n, last = -1;
            while ((n = s.Read(b, 0, b.Length)) > 0)
            {
                StopIfCancelled();
                f.Write(b, 0, n);
                done += n;
                if (done > r.Size) break;
                int now = (int)(done * 100 / r.Size);
                if (now != last) { last = now; say(now, "Downloading " + (done / 1000000) + " of " + (r.Size / 1000000) + " MB"); }
            }
            if (done != r.Size) throw new Exception("The download was cut off. Please try again.");
        }
    }

    static void Unpack(string zip, string folder, Action<int, string> say)
    {
        string start = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        using (ZipArchive z = ZipFile.OpenRead(zip))
        {
            int i = 0;
            foreach (ZipArchiveEntry e in z.Entries)
            {
                StopIfCancelled();
                say(++i * 100 / z.Entries.Count, "Unpacking...");
                string to = Path.GetFullPath(Path.Combine(folder, e.FullName));
                if (!to.StartsWith(start, StringComparison.OrdinalIgnoreCase)) throw new Exception("The download has a bad file in it.");
                if (e.Name.Length == 0) { Directory.CreateDirectory(to); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                e.ExtractToFile(to, true);
            }
        }
    }

    static void Swap(string pack)
    {
        string me = Path.Combine(Root, LauncherName);
        TryDelete(OldGame);
        if (File.Exists(OldLauncher)) File.Delete(OldLauncher);
        bool gameMoved = false, meMoved = false;
        try
        {
            if (Directory.Exists(Game)) { Directory.Move(Game, OldGame); gameMoved = true; }
            Directory.Move(Path.Combine(pack, "Game"), Game);
            // Windows lets a running program be renamed, so the launcher can replace itself.
            if (File.Exists(me)) { File.Move(me, OldLauncher); meMoved = true; }
            File.Move(Path.Combine(pack, LauncherName), me);
        }
        catch (Exception e)
        {
            if (meMoved && !File.Exists(me)) File.Move(OldLauncher, me);
            if (gameMoved)
            {
                TryDelete(Game);
                if (!Directory.Exists(Game)) Directory.Move(OldGame, Game);
            }
            throw new Exception("The files could not be replaced, so your old version was kept.\n\n" + e.Message);
        }
        try { File.Copy(Path.Combine(pack, "How to play.txt"), Path.Combine(Root, "How to play.txt"), true); } catch { }
    }

    public static void Restart()
    {
        Process.Start(new ProcessStartInfo(Path.Combine(Root, LauncherName), "--updated") { UseShellExecute = false, WorkingDirectory = Root });
    }
}