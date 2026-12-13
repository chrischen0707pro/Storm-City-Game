// The player's name: checks that it is suitable and remembers it on this PC only.
using System;
using System.IO;
using System.Text;

static class Names
{
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StormCity");
    static readonly string Saved = Path.Combine(Folder, "name.txt");
    static readonly string[] First = { "Storm", "Thunder", "Cyclone", "Twister", "Cloud", "Hail", "Radar", "Lightning", "Gale", "Rain" };
    static readonly string[] Last = { "Rider", "Scout", "Hunter", "Pilot", "Racer", "Seeker", "Fox", "Hawk", "Wolf", "Ace" };
    // rude words, found anywhere in the name
    static readonly string[] Rude = { "fuck", "shit", "bitch", "cunt", "nigg", "fagg", "whore", "slut", "dildo", "penis", "vagina", "pussy", "asshole", "bastard", "wank", "porn", "hitler", "nazi", "retard" };
    // rude only as a whole word, so names like "Cassidy" and "Grape" are fine
    static readonly string[] RudeWord = { "ass", "cock", "dick", "cum", "tit", "tits", "rape", "rapist", "sex", "fag", "kkk", "twat" };

    // Empty text means the name is fine. Otherwise it says what to change.
    public static string Problem(string name)
    {
        name = Tidy(name);
        if (name.Length < 2) return "Use at least 2 letters.";
        if (name.Length > 16) return "Use 16 letters or fewer.";
        bool letter = false;
        foreach (char c in name)
        {
            bool az = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
            if (az) letter = true;
            else if (!((c >= '0' && c <= '9') || c == ' ' || c == '_' || c == '-')) return "Only use letters, numbers, spaces, - and _";
        }
        if (!letter) return "Use at least 1 letter.";
        string plain = Plain(name, false), words = " " + Plain(name, true) + " ";
        foreach (string r in Rude) if (plain.Contains(r)) return "Please pick a friendlier name.";
        foreach (string r in RudeWord) if (words.Contains(" " + r + " ") || plain == r) return "Please pick a friendlier name.";
        return "";
    }

    public static string Tidy(string name)
    {
        return string.Join(" ", (name ?? "").Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
    }

    // lower case, numbers that stand in for letters turned back
    static string Plain(string s, bool keepGaps)
    {
        StringBuilder b = new StringBuilder();
        foreach (char c in s.ToLowerInvariant())
        {
            int k = "013457".IndexOf(c);
            if (k >= 0) b.Append("oieast"[k]);
            else if (c >= 'a' && c <= 'z') b.Append(c);
            else if (keepGaps) b.Append(' ');
        }
        return b.ToString();
    }

    public static string Load()
    {
        try { string n = Tidy(File.ReadAllText(Saved)); return Problem(n) == "" ? n : ""; } catch { return ""; }
    }

    public static void Save(string name)
    {
        try { Directory.CreateDirectory(Folder); File.WriteAllText(Saved, Tidy(name)); } catch { }
    }

    public static string Suggest()
    {
        Random r = new Random();
        return First[r.Next(First.Length)] + " " + Last[r.Next(Last.Length)];
    }

#if TEST
    public static int SelfTest()
    {
        string[] good = { "Al", "Storm Rider", "Cassidy", "Grape", "x_Hawk-99", "  Max  ", "Sixteen Letters1", "Hancock", "Essex" };
        string[] bad = { "", "a", "123", "Seventeen Letters", "Sh1t", "f u c k", "<b>", "a\"b", "Dick", "big ass", "na/me", "N4z1" };
        foreach (string g in good) if (Problem(g) != "") { File.WriteAllText("names_test.txt", "FAIL good: " + g + " -> " + Problem(g)); return 1; }
        foreach (string b in bad) if (Problem(b) == "") { File.WriteAllText("names_test.txt", "FAIL bad: " + b); return 1; }
        for (int i = 0; i < First.Length; i++) for (int j = 0; j < Last.Length; j++) if (Problem(First[i] + " " + Last[j]) != "") { File.WriteAllText("names_test.txt", "FAIL suggestion " + First[i] + Last[j]); return 1; }
        File.WriteAllText("names_test.txt", "PASS"); return 0;
    }
#endif
}