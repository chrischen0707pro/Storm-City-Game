using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

// The "Change log" window. It shows CHANGELOG.md, which build.ps1 puts inside the launcher.
static class Changes
{
    public static Form Window()
    {
        Form f = new Form();
        f.Text = "Change log"; f.ClientSize = new Size(640, 540); f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = false; f.MinimizeBox = false;
        f.StartPosition = FormStartPosition.CenterParent; f.BackColor = Color.FromArgb(22, 27, 38); f.Padding = new Padding(24, 16, 8, 16);
        RichTextBox b = new RichTextBox();
        b.Dock = DockStyle.Fill; b.ReadOnly = true; b.BorderStyle = BorderStyle.None; b.BackColor = f.BackColor; b.DetectUrls = false; b.TabStop = false;
        f.Controls.Add(b);
        bool first = true;
        foreach (string raw in Read().Split('\n'))
        {
            string t = raw.Trim();
            if (t == "" || t.StartsWith("# ")) continue;
            if (t.StartsWith("### ")) Add(b, "\n" + t.Substring(4), 10, true, Color.FromArgb(140, 225, 160), 0);
            else if (t.StartsWith("## ")) { Add(b, (first ? "" : "\n\n") + t.Substring(3), 15, true, Color.FromArgb(255, 217, 89), 0); first = false; }
            else if (t.StartsWith("- ")) Add(b, "\u2022 " + t.Substring(2), 10, false, Color.FromArgb(225, 230, 240), 14);
            else Add(b, t, 10, false, Color.FromArgb(225, 230, 240), 0);
        }
        b.Select(0, 0);
        return f;
    }

    static void Add(RichTextBox b, string t, float size, bool bold, Color c, int hang)
    {
        b.SelectionStart = b.TextLength; b.SelectionLength = 0;
        b.SelectionFont = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular); b.SelectionColor = c; b.SelectionHangingIndent = hang; b.SelectionRightIndent = 12;
        b.AppendText(t + "\n");
    }

    static string Read()
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("CHANGELOG.md"))
        {
            if (s == null) return "The change log is missing.";
            using (StreamReader r = new StreamReader(s)) return r.ReadToEnd();
        }
    }
}
