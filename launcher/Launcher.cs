// Storm City launcher. It starts the game, gets updates, checks that Steam is open and can add a desktop shortcut.
// The only internet use is reading the public GitHub page for updates (Updater.cs). It has no keys and stores nothing personal.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Storm City")]
[assembly: AssemblyProduct("Storm City")]
[assembly: AssemblyVersion("1.1.0.0")]

class Launcher : Form
{
    static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string GameExe = Path.Combine(Root, "Game", "StormCity.exe");
    readonly Label status = new Label();
    readonly Label news = new Label();
    readonly ProgressBar bar = new ProgressBar();
    readonly Button play;
    readonly Button skip;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    Release release;
    bool updating;

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (Array.IndexOf(args, "--shortcut") >= 0) { MakeShortcut(); return; }
        using (Mutex one = new Mutex(false, "StormCityLauncher"))
        {
            // After an update the old launcher may need a moment to close.
            bool mine;
            try { mine = one.WaitOne(Array.IndexOf(args, "--updated") >= 0 ? 10000 : 0); }
            catch (AbandonedMutexException) { mine = true; }
            if (!mine) { MessageBox.Show("The launcher is already open.", "Storm City"); return; }
            Updater.CleanUp();
            Application.Run(new Launcher());
            one.ReleaseMutex();
        }
    }

    Launcher()
    {
        Text = "Storm City";
        ClientSize = new Size(460, 396);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(22, 27, 38);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        AddLabel("STORM", 26, 20, 28, Color.White);
        AddLabel("CITY", 170, 20, 28, Color.FromArgb(255, 217, 89));

        status.SetBounds(30, 84, 400, 44);
        status.Font = new Font("Segoe UI", 10);
        Controls.Add(status);

        news.SetBounds(30, 128, 400, 24);
        news.Font = new Font("Segoe UI", 10);
        news.ForeColor = Color.FromArgb(175, 184, 205);
        Controls.Add(news);
        bar.SetBounds(30, 154, 400, 8);
        bar.Visible = false;
        Controls.Add(bar);

        play = AddButton("Play", 170, 62, Color.FromArgb(255, 217, 89), Color.FromArgb(30, 30, 30), 16);
        play.Click += delegate { if (release == null) Play(); else StartUpdate(); };
        skip = AddButton("Play without updating", 240, 32, BackColor, Color.FromArgb(175, 184, 205), 9);
        skip.Visible = false;
        skip.Click += delegate { Play(); };
        Button cut = AddButton("Add desktop shortcut", 282, 40, Color.FromArgb(62, 70, 90), Color.White, 10);
        cut.Click += delegate
        {
            try { MakeShortcut(); MessageBox.Show(this, "Storm City is now on your desktop.", "Storm City"); }
            catch (Exception e) { MessageBox.Show(this, "Could not add the shortcut.\n\n" + e.Message, "Storm City"); }
        };
        Button quit = AddButton("Close", 334, 40, Color.FromArgb(62, 70, 90), Color.White, 10);
        quit.Click += delegate { Close(); };

        timer.Interval = 2000;
        timer.Tick += delegate { ShowSteam(); };
        timer.Start();
        ShowSteam();

        news.Text = "Version " + Updater.Installed() + ". Looking for updates...";
        Shown += delegate { Run(LookForUpdate); };
        FormClosing += delegate(object o, FormClosingEventArgs e)
        {
            if (!updating) return;
            if (MessageBox.Show(this, "The update is not finished. Stop it and keep the old version?", "Storm City", MessageBoxButtons.YesNo) == DialogResult.Yes) Updater.Cancel = true;
            e.Cancel = updating;
        };
    }

    static void Run(ThreadStart work)
    {
        Thread t = new Thread(work);
        t.IsBackground = true;
        t.Start();
    }

    void OnScreen(Action a)
    {
        try { BeginInvoke(a); } catch (InvalidOperationException) { }
    }

    void LookForUpdate()
    {
        Release found = null; bool failed = false;
        try { found = Updater.Check(); } catch { failed = true; }
        OnScreen(delegate
        {
            string v = "Version " + Updater.Installed() + ". ";
            if (failed) news.Text = v + "Could not look for updates.";
            else if (found == null) news.Text = v + "You have the newest version.";
            else
            {
                release = found;
                news.Text = v + "Version " + found.Version + " is out (" + found.Size / 1000000 + " MB).";
                play.Text = "Update to " + found.Version;
                skip.Visible = true;
            }
        });
    }

    void StartUpdate()
    {
        updating = true;
        Updater.Cancel = false;
        play.Enabled = false; skip.Visible = false;
        bar.Value = 0; bar.Visible = true;
        play.Text = "Updating...";
        Release r = release;
        Run(delegate
        {
            Exception bad = null;
            try { Updater.Install(r, delegate(int p, string t) { OnScreen(delegate { bar.Value = Math.Max(0, Math.Min(100, p)); news.Text = t; }); }); }
            catch (Exception e) { bad = e; }
            OnScreen(delegate { UpdateDone(bad); });
        });
    }

    void UpdateDone(Exception bad)
    {
        updating = false;
        if (bad == null)
        {
            try { Updater.Restart(); } catch { MessageBox.Show(this, "The update is done. Open Storm City again.", "Storm City"); }
            Close();
            return;
        }
        bar.Visible = false; play.Enabled = true; skip.Visible = true;
        play.Text = "Update to " + release.Version;
        news.Text = "Version " + Updater.Installed() + ". The update did not finish.";
        if (!(bad is OperationCanceledException)) MessageBox.Show(this, "The update did not finish. You can still play the version you have.\n\n" + bad.Message, "Storm City");
    }

    void AddLabel(string text, int x, int y, float size, Color color)
    {
        Label l = new Label();
        l.Text = text; l.AutoSize = true; l.Location = new Point(x, y); l.ForeColor = color;
        l.Font = new Font("Segoe UI", size, FontStyle.Bold);
        Controls.Add(l);
    }

    Button AddButton(string text, int y, int h, Color back, Color fore, float size)
    {
        Button b = new Button();
        b.Text = text; b.SetBounds(30, y, 400, h); b.BackColor = back; b.ForeColor = fore;
        b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
        b.Font = new Font("Segoe UI", size, FontStyle.Bold);
        Controls.Add(b);
        return b;
    }

    static bool SteamOpen()
    {
        Process[] found = Process.GetProcessesByName("steam");
        foreach (Process p in found) p.Dispose();
        return found.Length > 0;
    }

    void ShowSteam()
    {
        bool open = SteamOpen();
        status.Text = open ? "Steam is open. You can play with friends online."
                           : "Steam is closed. Open Steam first to play with friends online.";
        status.ForeColor = open ? Color.FromArgb(140, 225, 160) : Color.FromArgb(255, 170, 120);
    }

    void Play()
    {
        if (!File.Exists(GameExe))
        {
            MessageBox.Show(this, "The Game folder is missing.\n\nUnzip the whole download and keep this launcher next to the Game folder.", "Storm City");
            return;
        }
        if (!SteamOpen() && MessageBox.Show(this, "Steam is closed, so you can only play alone or on the same Wi-Fi.\n\nStart anyway?", "Storm City", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;
        try
        {
            ProcessStartInfo info = new ProcessStartInfo(GameExe);
            info.WorkingDirectory = Path.GetDirectoryName(GameExe);
            info.UseShellExecute = false;
            // 480 is Valve's public test id ("Spacewar"), not a key
            info.EnvironmentVariables["SteamAppId"] = "480";
            Process.Start(info);
            Close();
        }
        catch (Exception e) { MessageBox.Show(this, "The game could not start.\n\n" + e.Message, "Storm City"); }
    }

    static void MakeShortcut()
    {
        string link = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Storm City.lnk");
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        object shell = Activator.CreateInstance(t);
        object s = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { link });
        Type st = s.GetType();
        st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, s, new object[] { Application.ExecutablePath });
        st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, s, new object[] { Root });
        st.InvokeMember("Description", BindingFlags.SetProperty, null, s, new object[] { "Play Storm City" });
        st.InvokeMember("Save", BindingFlags.InvokeMethod, null, s, null);
    }
}
