using System.Collections.Generic;
using UnityEngine;

namespace AdminPanel
{
    /// <summary>界面语言：中文原文为键，English 来自 LocData。T() 双向查表，所以缓存过的文字切换语言后也能换过来。</summary>
    public static class Loc
    {
        static Dictionary<string, string> toEn, toZh;
        static bool en;
        static bool loaded;

        public static bool En
        {
            get { Load(); return en; }
            set { Load(); en = value; Settings.SetString("lang", value ? "en" : "zh"); Settings.Save(); }
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            toEn = new Dictionary<string, string>(LocData.Pairs.Length / 2);
            toZh = new Dictionary<string, string>(LocData.Pairs.Length / 2);
            for (int i = 0; i + 1 < LocData.Pairs.Length; i += 2)
            {
                string z = LocData.Pairs[i], e = LocData.Pairs[i + 1];
                if (!toEn.ContainsKey(z)) toEn[z] = e;
                if (e.Length > 2 && !toZh.ContainsKey(e)) toZh[e] = z;
            }
            string saved = Settings.GetString("lang", "");
            if (saved == "en") en = true;
            else if (saved == "zh") en = false;
            else
            {
                SystemLanguage l = Application.systemLanguage;
                en = !(l == SystemLanguage.Chinese || l == SystemLanguage.ChineseSimplified || l == SystemLanguage.ChineseTraditional);
            }
        }

        public static string T(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            Load();
            string r;
            if (en) return toEn.TryGetValue(s, out r) ? r : s;
            return toZh.TryGetValue(s, out r) ? r : s;
        }
    }
}
