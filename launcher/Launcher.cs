// Storm City launcher. It starts the game, checks that Steam is open and can add a desktop shortcut.
// It makes no internet connections and stores no keys or personal information.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Storm City")]
[assembly: AssemblyProduct("Storm City")]
[assembly: AssemblyVersion("1.0.0.0")]

class Launcher : Form
{
    static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string GameExe = Path.Combine(Root, "Game", "StormCity.exe");
    readonly Label status = new Label();
    readonly Timer timer = new Timer();

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (Array.IndexOf(args, "--shortcut") >= 0) { MakeShortcut(); return; }
        Application.Run(new Launcher());
    }

    Launcher()
    {
        Text = "Storm City";
        ClientSize = new Size(460, 330);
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

        Button play = AddButton("Play", 136, 62, Color.FromArgb(255, 217, 89), Color.FromArgb(30, 30, 30), 16);
        play.Click += delegate { Play(); };
        Button cut = AddButton("Add desktop shortcut", 212, 40, Color.FromArgb(62, 70, 90), Color.White, 10);
        cut.Click += delegate
        {
            try { MakeShortcut(); MessageBox.Show(this, "Storm City is now on your desktop.", "Storm City"); }
            catch (Exception e) { MessageBox.Show(this, "Could not add the shortcut.\n\n" + e.Message, "Storm City"); }
        };
        Button quit = AddButton("Close", 264, 40, Color.FromArgb(62, 70, 90), Color.White, 10);
        quit.Click += delegate { Close(); };

        timer.Interval = 2000;
        timer.Tick += delegate { ShowSteam(); };
        timer.Start();
        ShowSteam();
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
