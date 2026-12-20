// Storm City launcher. It starts the game, gets updates, checks that Steam is open and can add a desktop shortcut.
// The only internet use is reading the public GitHub page for updates (Updater.cs). It has no keys and stores nothing personal.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Storm City")]
[assembly: AssemblyProduct("Storm City")]
[assembly: AssemblyVersion("1.5.0.0")]

class Launcher : Form
{
    static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string GameExe = Path.Combine(Root, "Game", "StormCity.exe");
    readonly Label status = new Label();
    readonly Label news = new Label();
    readonly ProgressBar bar = new ProgressBar();
    readonly TextBox who = new TextBox();
    readonly Label whoHelp = new Label();
    readonly Button play;
    readonly Button skip;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly ComboBox pickVersion = new ComboBox();
    readonly LookPanel look = new LookPanel();
    Release release; // the version to switch to, or null when the chosen one is already installed
    bool updating;

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (Array.IndexOf(args, "--shortcut") >= 0) { MakeShortcut(); return; }
#if TEST
        if (Array.IndexOf(args, "--names") >= 0) { Environment.Exit(Names.SelfTest()); }
        int sh = Array.IndexOf(args, "--sheet");
        if (sh >= 0) { Sheet(args[sh + 1]); return; }
#endif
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

#if TEST
    // pictures of some outfits and of the window, to check them by eye
    static void Sheet(string file)
    {
        int[][] fits = { new int[] { 0, 0, 1, 0, 0, 1 }, new int[] { 1, 1, 0, 1, 1, 3 }, new int[] { 4, 2, 4, 0, 2, 2 }, new int[] { 5, 4, 5, 1, 0, 0 }, new int[] { 6, 5, 6, 2, 4, 4 }, new int[] { 7, 3, 7, 0, 3, 1 } };
        using (Bitmap b = new Bitmap(1800, 440))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(28, 34, 48)); for (int i = 0; i < 6; i++) g.DrawImage(Look.Draw(fits[i]), i * 300, 0, 300, 440); }
            b.Save(file);
        }
        using (Launcher l = new Launcher()) using (Bitmap b = new Bitmap(l.Width, l.Height)) { l.Show(); for (int i = 0; i < 6; i++) l.look.Change(2, 1); Application.DoEvents(); using (Form f = l.look.Wins()) using (Bitmap c = new Bitmap(f.Width, f.Height)) { f.Show(); Application.DoEvents(); f.DrawToBitmap(c, new Rectangle(0, 0, f.Width, f.Height)); c.Save(file + ".wins.png"); } l.DrawToBitmap(b, new Rectangle(0, 0, l.Width, l.Height)); b.Save(file + ".window.png"); }
    }
#endif

    Launcher()
    {
        Text = "Storm City";
        ClientSize = new Size(1000, 534);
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
        bar.SetBounds(30, 148, 400, 8);
        bar.Visible = false;
        Controls.Add(bar);

        Label whoTitle = new Label();
        whoTitle.Text = "Your name"; whoTitle.SetBounds(30, 172, 90, 24);
        AddLabel("(Doesn't work in 1.1 and below.)", 30, 157, 8, Color.FromArgb(175, 184, 205));
        whoTitle.Font = new Font("Segoe UI", 10, FontStyle.Bold); whoTitle.ForeColor = Color.White;
        Controls.Add(whoTitle);
        whoHelp.SetBounds(120, 172, 310, 24);
        whoHelp.Font = new Font("Segoe UI", 9); whoHelp.TextAlign = ContentAlignment.TopRight;
        Controls.Add(whoHelp);
        who.SetBounds(30, 198, 290, 30);
        who.Font = new Font("Segoe UI", 12); who.MaxLength = 16;
        who.BackColor = Color.FromArgb(38, 45, 62); who.ForeColor = Color.White; who.BorderStyle = BorderStyle.FixedSingle;
        who.Text = Names.Load();
        who.TextChanged += delegate { ShowName(false); };
        Controls.Add(who);
        Button pick = AddButton("Pick for me", 198, 29, Color.FromArgb(62, 70, 90), Color.White, 9);
        pick.SetBounds(330, 198, 100, 29);
        pick.Click += delegate { who.Text = Names.Suggest(); };
        ShowName(false);

        Label verTitle = new Label();
        verTitle.Text = "Game version"; verTitle.SetBounds(30, 238, 110, 24);
        verTitle.Font = new Font("Segoe UI", 10, FontStyle.Bold); verTitle.ForeColor = Color.White;
        Controls.Add(verTitle);
        Label verHelp = new Label();
        verHelp.Text = "Friends need the same version as you."; verHelp.SetBounds(140, 238, 290, 24);
        verHelp.Font = new Font("Segoe UI", 9); verHelp.TextAlign = ContentAlignment.TopRight; verHelp.ForeColor = Color.FromArgb(175, 184, 205);
        Controls.Add(verHelp);
        pickVersion.SetBounds(30, 264, 400, 30);
        pickVersion.DropDownStyle = ComboBoxStyle.DropDownList; pickVersion.FlatStyle = FlatStyle.Flat;
        pickVersion.Font = new Font("Segoe UI", 11);
        pickVersion.BackColor = Color.FromArgb(38, 45, 62); pickVersion.ForeColor = Color.White;
        pickVersion.Items.Add("Version " + Updater.Installed() + "  (installed)");
        pickVersion.SelectedIndex = 0; pickVersion.Enabled = false;
        pickVersion.SelectedIndexChanged += delegate { ShowChoice(); };
        Controls.Add(pickVersion);

        play = AddButton("Play", 308, 62, Color.FromArgb(255, 217, 89), Color.FromArgb(30, 30, 30), 16);
        play.Click += delegate { if (release == null) Play(); else StartUpdate(); };
        skip = AddButton("Play without updating", 378, 32, BackColor, Color.FromArgb(175, 184, 205), 9);
        skip.Visible = false;
        skip.Click += delegate { Play(); };
        Button cut = AddButton("Add desktop shortcut", 420, 40, Color.FromArgb(62, 70, 90), Color.White, 10);
        cut.Width = 195;
        Button log = AddButton("Change log", 420, 40, Color.FromArgb(62, 70, 90), Color.White, 10);
        log.SetBounds(235, 420, 195, 40);
        log.Click += delegate { using (Form f = Changes.Window()) f.ShowDialog(this); };
        cut.Click += delegate
        {
            try { MakeShortcut(); MessageBox.Show(this, "Storm City is now on your desktop.", "Storm City"); }
            catch (Exception e) { MessageBox.Show(this, "Could not add the shortcut.\n\n" + e.Message, "Storm City"); }
        };
        Button quit = AddButton("Close", 472, 40, Color.FromArgb(62, 70, 90), Color.White, 10);
        quit.Click += delegate { Close(); };

        look.Location = new Point(460, 0);
        Controls.Add(look);

        timer.Interval = 2000;
        timer.Tick += delegate { ShowSteam(); };
        timer.Start();
        ShowSteam();

        news.Text = "Version " + Updater.Installed() + ". Looking for updates...";
        Shown += delegate { Run(LookForUpdate); };
        FormClosing += delegate(object o, FormClosingEventArgs e)
        {
            if (!updating) return;
            if (MessageBox.Show(this, "The download is not finished. Stop it and keep the version you have?", "Storm City", MessageBoxButtons.YesNo) == DialogResult.Yes) Updater.Cancel = true;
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
        List<Release> all = null;
        try { all = Updater.All(); } catch { }
        OnScreen(delegate
        {
            Version have = Updater.Installed();
            if (all == null || all.Count == 0) { news.Text = "Version " + have + ". Could not look for other versions."; return; }
            // The installed version is always in the list, even if it is not on the page.
            int mine = all.FindIndex(delegate(Release r) { return r.Version.Equals(have); });
            if (mine < 0)
            {
                Release r = new Release(); r.Version = have;
                mine = all.FindIndex(delegate(Release o) { return o.Version < have; });
                if (mine < 0) mine = all.Count;
                all.Insert(mine, r);
            }
            pickVersion.Items.Clear();
            foreach (Release r in all) pickVersion.Items.Add(r);
            // Offer the newest one, unless the player chose to stay on an older version.
            pickVersion.SelectedIndex = Updater.KeepInstalled() ? mine : 0;
            pickVersion.Enabled = all.Count > 1;
            ShowChoice();
        });
    }

    void ShowChoice()
    {
        Release r = pickVersion.SelectedItem as Release;
        if (r == null || updating) return;
        Version have = Updater.Installed();
        Release top = (Release)pickVersion.Items[0];
        release = r.Version.Equals(have) ? null : r;
        skip.Visible = release != null;
        skip.Text = "Play version " + have + " instead";
        if (release == null)
        {
            play.Text = "Play";
            news.Text = top.Version > have ? "Version " + have + ". Version " + top.Version + " is out." : "Version " + have + ". You have the newest version.";
        }
        else
        {
            play.Text = Verb() + r.Version;
            news.Text = "Version " + have + " is installed. This is a " + r.Size / 1000000 + " MB download.";
        }
    }

    string Verb() { return release.Version > Updater.Installed() ? "Update to " : "Go back to "; }

    void StartUpdate()
    {
        updating = true;
        Updater.Cancel = false;
        play.Enabled = false; skip.Visible = false; pickVersion.Enabled = false;
        bar.Value = 0; bar.Visible = true;
        play.Text = "Getting version " + release.Version + "...";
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
            try { Updater.Restart(); } catch { MessageBox.Show(this, "The new version is ready. Open Storm City again.", "Storm City"); }
            Close();
            return;
        }
        bar.Visible = false; play.Enabled = true; pickVersion.Enabled = true;
        ShowChoice();
        news.Text = "Version " + Updater.Installed() + ". The download did not finish.";
        if (!(bad is OperationCanceledException)) MessageBox.Show(this, "The download did not finish. You can still play the version you have.\n\n" + bad.Message, "Storm City");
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

    // Friends see this name above your head and on the map.
    bool ShowName(bool strict)
    {
        string bad = Names.Problem(who.Text);
        bool empty = Names.Tidy(who.Text) == "";
        whoHelp.Text = bad == "" ? "Friends see this in the game." : empty ? "Pick a name friends will see." : bad;
        whoHelp.ForeColor = bad != "" && (strict || !empty) ? Color.FromArgb(255, 170, 120) : Color.FromArgb(175, 184, 205);
        return bad == "";
    }

    void Play()
    {
        if (!ShowName(true)) { who.Focus(); System.Media.SystemSounds.Beep.Play(); return; }
        Names.Save(who.Text);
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
            // Names.Problem allows only letters, numbers, spaces, - and _ so nothing else can get into this line
            info.Arguments = "-ChaserName=\"" + Names.Tidy(who.Text) + "\" -Outfit=" + look.Code();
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
