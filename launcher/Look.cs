// Character customization: clothes, hats and achievements.
// The game writes the achievements to its settings file on this PC. The launcher only reads them, to know which items are unlocked.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

class Item
{
    public string Name; public Color Tint; public Color Second; public string Layer; public int Needs;
    public Item(string name, double r, double g, double b, int needs) { Name = name; Tint = Look.Rgb(r, g, b); Second = Look.Rgb(.03, .03, .035); Needs = needs; Layer = ""; }
    public Item With(string layer, double r, double g, double b) { Layer = layer; Second = Look.Rgb(r, g, b); return this; }
}

static class Look
{
    public const int Width = 300, Height = 440;
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StormCity");
    static string Dir
    {
        get
        {
#if TEST
            string t = Environment.GetEnvironmentVariable("STORM_TEST_DIR"); if (!string.IsNullOrEmpty(t)) return t;
#endif
            return Folder;
        }
    }

    // The order of slots, items and achievements must stay the same as in the game (BP_StormWalker.FitColor, BP_StormPC.AchName).
    public static readonly string[] Slots = { "Jacket", "Pants", "Hat", "Glasses", "Backpack", "Skin" };
    public static readonly string[] Wins = { "First Reading", "On the News", "Media Star", "Tornado Hunter", "Nest Egg", "Big Money", "Open for Business", "Tycoon", "Probe Pro", "Storm Scientist", "Heavy Metal", "Hurricane Survivor", "Eye of the Storm", "Lifesaver", "Road Trip", "One Week In" };
    public static readonly string[] How = { "Collect storm data", "Sell a storm video", "Finish 5 media jobs", "Collect tornado data", "Have $5,000", "Have $25,000", "Buy a business", "Own all 6 businesses", "Get a probe upgrade to level 3", "Finish all storm research", "Unlock Titanium in R&D", "Spend a minute outside in a hurricane", "Stand in the eye of a hurricane", "Revive a friend", "Drive 20 km", "Reach day 7" };
    public static readonly Item[][] Items = {
        new Item[] { new Item("Storm orange", .9, .32, .03, -1), new Item("Sky blue", .05, .25, .7, -1), new Item("Forest green", .06, .28, .08, -1), new Item("Red", .6, .03, .03, -1),
            new Item("Safety yellow", .85, .8, .03, 0), new Item("Press black", .02, .02, .025, 2), new Item("Lab white", .75, .76, .78, 9), new Item("Gold", .8, .5, .05, 5), new Item("Electric purple", .32, .04, .75, 12) },
        new Item[] { new Item("Navy", .05, .07, .15, -1), new Item("Grey", .2, .21, .23, -1), new Item("Black", .02, .02, .025, -1), new Item("Army green", .12, .15, .05, -1), new Item("Desert tan", .5, .36, .2, 6), new Item("Rescue red", .5, .03, .03, 13) },
        new Item[] { new Item("No hat", .07, .035, .018, -1).With("h0", 0, 0, 0), new Item("Red cap", .55, .03, .03, -1).With("h1", .03, .03, .035), new Item("Blue cap", .04, .16, .55, -1).With("h1", .03, .03, .035), new Item("Black cap", .02, .02, .025, -1).With("h1", .2, .2, .2),
            new Item("Hard hat", .9, .7, .03, 11).With("h2", .03, .03, .035), new Item("Cowboy hat", .3, .15, .06, 3).With("h3", .05, .02, .01), new Item("Beanie", .05, .32, .36, 14).With("h4", .8, .8, .78), new Item("Crown", .9, .58, .06, 7).With("h5", .6, .02, .05) },
        new Item[] { new Item("None", 0, 0, 0, -1), new Item("Sunglasses", .02, .02, .025, 1).With("e1", .012, .016, .025), new Item("Storm goggles", .05, .05, .055, 8).With("e2", .9, .4, .05) },
        new Item[] { new Item("Grey", .12, .13, .14, -1), new Item("Green", .08, .2, .07, -1), new Item("Blue", .05, .16, .5, 4), new Item("Steel", .45, .47, .5, 10), new Item("Pink", .8, .16, .4, 15) },
        new Item[] { new Item("Tone 1", .85, .62, .48, -1), new Item("Tone 2", .72, .48, .34, -1), new Item("Tone 3", .5, .3, .18, -1), new Item("Tone 4", .3, .16, .09, -1), new Item("Tone 5", .15, .08, .048, -1) }
    };
    public static readonly int[] Start = { 0, 0, 1, 0, 0, 1 };

    // the game uses plain light values, a screen needs them brighter
    public static Color Rgb(double r, double g, double b) { return Color.FromArgb(Up(r), Up(g), Up(b)); }
    static int Up(double v) { return (int)Math.Round(255 * Math.Pow(v, 1 / 2.2)); }

    public static bool[] Unlocked()
    {
        bool[] got = new bool[Wins.Length];
        try
        {
            string all;
            using (FileStream f = new FileStream(Path.Combine(Dir, "Saved", "SaveGames", "StormCfg.sav"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader r = new StreamReader(f, Encoding.GetEncoding(28591))) all = r.ReadToEnd();
            int at = all.IndexOf("ACH:", StringComparison.Ordinal);
            if (at >= 0) for (int i = 0; i < got.Length && at + 4 + i < all.Length; i++) got[i] = all[at + 4 + i] == '1';
        }
        catch { }
        return got;
    }

    public static bool Open(int slot, int item, bool[] got)
    {
        int n = Items[slot][item].Needs;
        return n < 0 || got[n];
    }

    public static int[] Load(bool[] got)
    {
        int[] fit = (int[])Start.Clone();
        try
        {
            string[] p = File.ReadAllText(Path.Combine(Dir, "outfit.txt")).Trim().Split('-');
            for (int i = 0; i < fit.Length && i < p.Length; i++)
            {
                int v;
                if (int.TryParse(p[i], out v) && v >= 0 && v < Items[i].Length && Open(i, v, got)) fit[i] = v;
            }
        }
        catch { }
        return fit;
    }

    public static string Code(int[] fit) { return string.Join("-", Array.ConvertAll<int, string>(fit, delegate(int v) { return v.ToString(); })); }

    public static void Save(int[] fit)
    {
        try { Directory.CreateDirectory(Dir); File.WriteAllText(Path.Combine(Dir, "outfit.txt"), Code(fit)); } catch { }
    }

    static readonly Dictionary<string, Image> Cache = new Dictionary<string, Image>();
    static Image Layer(string n)
    {
        Image i;
        if (Cache.TryGetValue(n, out i)) return i;
        Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n + ".png");
        i = s == null ? null : Image.FromStream(s);
        Cache[n] = i;
        return i;
    }

    static void Put(Graphics g, string layer, Color c)
    {
        Image i = Layer(layer);
        if (i == null) return;
        ColorMatrix m = new ColorMatrix();
        m.Matrix00 = c.R / 225f; m.Matrix11 = c.G / 225f; m.Matrix22 = c.B / 225f;
        using (ImageAttributes a = new ImageAttributes())
        {
            a.SetColorMatrix(m);
            g.DrawImage(i, new Rectangle(0, 0, Width, Height), 0, 0, Width, Height, GraphicsUnit.Pixel, a);
        }
    }

    // The picture is made of grey layers (made in Blender) that get the chosen colors.
    public static Bitmap Draw(int[] fit)
    {
        Bitmap b = new Bitmap(Width, Height);
        using (Graphics g = Graphics.FromImage(b))
        {
            Color dark = Rgb(.05, .05, .055), light = Rgb(.8, .82, .78);
            Put(g, "b_boots", Rgb(.22, .12, .05)); Put(g, "b_dark", dark); Put(g, "b_reflect", light);
            Put(g, "b_brow", Rgb(.07, .035, .018)); Put(g, "b_eyewhite", Rgb(.93, .93, .92)); Put(g, "b_iris", Rgb(.18, .32, .42)); Put(g, "b_pupil", Rgb(.01, .01, .01));
            Put(g, "b_jacket", Items[0][fit[0]].Tint); Put(g, "b_pants", Items[1][fit[1]].Tint); Put(g, "b_skin", Items[5][fit[5]].Tint);
            Put(g, "k_pack", Items[4][fit[4]].Tint); Put(g, "k_dark", dark); Put(g, "k_reflect", light);
            foreach (int s in new int[] { 2, 3 })
            {
                Item i = Items[s][fit[s]];
                if (i.Layer != "") { Put(g, i.Layer + "_main", i.Tint); Put(g, i.Layer + "_dark", i.Second); }
            }
        }
        return b;
    }
}

// The right side of the launcher: a picture of your character and a row for each thing you can change.
class LookPanel : Panel
{
    readonly PictureBox face = new PictureBox();
    readonly Label[] names = new Label[Look.Slots.Length];
    readonly Label help = new Label();
    readonly int[] shown, worn;
    readonly bool[] got = Look.Unlocked();
    static readonly Color Soft = Color.FromArgb(175, 184, 205), Warn = Color.FromArgb(255, 170, 120);

    public LookPanel()
    {
        Size = new Size(540, 534); BackColor = Color.FromArgb(28, 34, 48);
        worn = Look.Load(got); shown = (int[])worn.Clone();
        Write("Your character", 20, 24, 14, Color.White);
        Write("(Only works in update 1.3 or higher.)", 21, 49, 9, Soft);
        face.SetBounds(6, 66, Look.Width, Look.Height); Controls.Add(face);
        for (int i = 0; i < Look.Slots.Length; i++)
        {
            int s = i, y = 66 + i * 54;
            Write(Look.Slots[i], 312, y, 9, Soft);
            Step("<", 312, y + 20, delegate { Change(s, -1); });
            Step(">", 486, y + 20, delegate { Change(s, 1); });
            names[i] = new Label(); names[i].SetBounds(344, y + 20, 142, 28); names[i].TextAlign = ContentAlignment.MiddleCenter;
            names[i].BackColor = Color.FromArgb(38, 45, 62); names[i].Font = new Font("Segoe UI", 10, FontStyle.Bold); Controls.Add(names[i]);
        }
        help.SetBounds(312, 394, 204, 62); help.Font = new Font("Segoe UI", 9); Controls.Add(help);
        int n = 0; foreach (bool g in got) if (g) n++;
        Button b = new Button(); b.Text = "Achievements  " + n + " / " + got.Length; b.SetBounds(312, 472, 204, 40); Flat(b); b.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        b.Click += delegate { ShowWins(); }; Controls.Add(b);
        Show(-1);
    }

    // what you wear in the game: only unlocked items
    public string Code() { return Look.Code(worn); }

    public void Change(int slot, int by)
    {
        int n = Look.Items[slot].Length;
        shown[slot] = (shown[slot] + by + n) % n;
        if (Look.Open(slot, shown[slot], got)) { worn[slot] = shown[slot]; Look.Save(worn); }
        Show(slot);
    }

    void Show(int slot)
    {
        Image old = face.Image; face.Image = Look.Draw(shown); if (old != null) old.Dispose();
        bool locked = false;
        for (int i = 0; i < names.Length; i++)
        {
            bool open = Look.Open(i, shown[i], got); if (!open) locked = true;
            names[i].Text = Look.Items[i][shown[i]].Name; names[i].ForeColor = open ? Color.White : Warn;
        }
        if (slot >= 0 && !Look.Open(slot, shown[slot], got))
        {
            int w = Look.Items[slot][shown[slot]].Needs;
            help.Text = "Locked. Get \"" + Look.Wins[w] + "\":\n" + Look.How[w] + ".\nYou keep " + Look.Items[slot][worn[slot]].Name + " until then."; help.ForeColor = Warn;
        }
        else { help.Text = locked ? "Orange items are still locked. You wear your last unlocked ones." : "Friends see this in the game.\nAchievements unlock more items."; help.ForeColor = Soft; }
    }

    void ShowWins() { using (Form f = Wins()) f.ShowDialog(FindForm()); }

    public Form Wins()
    {
            Form f = new Form();
            f.Text = "Achievements"; f.ClientSize = new Size(620, 40 + got.Length * 30); f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterParent; f.BackColor = Color.FromArgb(22, 27, 38);
            for (int i = 0; i < got.Length; i++)
            {
                string gift = "";
                for (int s = 0; s < Look.Items.Length; s++) foreach (Item t in Look.Items[s]) if (t.Needs == i) gift = t.Name + " (" + Look.Slots[s].ToLowerInvariant() + ")";
                Cell(f, got[i] ? "Done" : "", 20, i, 44, Color.FromArgb(140, 225, 160), true); Cell(f, Look.Wins[i], 66, i, 150, got[i] ? Color.White : Soft, true);
                Cell(f, Look.How[i], 218, i, 226, Soft, false); Cell(f, gift, 446, i, 166, Color.FromArgb(255, 217, 89), false);
            }
            return f;
    }

    static void Cell(Form f, string t, int x, int row, int w, Color c, bool bold)
    {
        Label l = new Label(); l.Text = t; l.SetBounds(x, 20 + row * 30, w, 24); l.ForeColor = c; l.UseMnemonic = false; l.Font = new Font("Segoe UI", 9, bold ? FontStyle.Bold : FontStyle.Regular); f.Controls.Add(l);
    }

    void Write(string t, int x, int y, float size, Color c)
    {
        Label l = new Label(); l.Text = t; l.AutoSize = true; l.Location = new Point(x, y); l.ForeColor = c; l.Font = new Font("Segoe UI", size, FontStyle.Bold); Controls.Add(l);
    }

    void Step(string t, int x, int y, EventHandler go)
    {
        Button b = new Button(); b.Text = t; b.SetBounds(x, y, 30, 28); Flat(b); b.Font = new Font("Segoe UI", 10, FontStyle.Bold); b.Click += go; Controls.Add(b);
    }

    static void Flat(Button b) { b.BackColor = Color.FromArgb(62, 70, 90); b.ForeColor = Color.White; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; }
}
