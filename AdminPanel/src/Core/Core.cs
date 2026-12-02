using System;
using System.Collections.Generic;
using UnityEngine;

namespace AdminPanel
{
    /// <summary>数值锁定：每帧把被锁定的值写回。</summary>
    public static class Locks
    {
        class Entry { public string Label; public object Value; public Action<object> Setter; }
        static readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

        public static bool IsLocked(string key) => entries.ContainsKey(key);
        public static int Count => entries.Count;
        public static IEnumerable<KeyValuePair<string, string>> List() { foreach (var kv in entries) yield return new KeyValuePair<string, string>(kv.Key, kv.Value.Label + " = " + kv.Value.Value); }

        public static void Lock(string key, string label, Func<object> getter, Action<object> setter)
        {
            entries[key] = new Entry { Label = label, Value = getter(), Setter = setter };
            Log.Add(Loc.T("锁定 ") + label + " = " + entries[key].Value);
        }

        /// <summary>行控件每次重绘时刷新 setter/目标值（用户修改被锁定的值时更新目标）。</summary>
        public static void Refresh(string key, object newValue)
        {
            if (entries.TryGetValue(key, out Entry e)) e.Value = newValue;
        }

        public static void Unlock(string key) { if (entries.Remove(key)) Log.Add(Loc.T("解锁 ") + key); }
        public static void Clear() { entries.Clear(); }

        public static void Apply()
        {
            if (entries.Count == 0 || !Game.InRun) return;
            foreach (var e in entries.Values)
            {
                try { e.Setter(e.Value); } catch { }
            }
        }
    }

    public static class Log
    {
        public static readonly List<string> Lines = new List<string>();
        public static void Add(string s)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s;
            Lines.Add(line);
            if (Lines.Count > 400) Lines.RemoveAt(0);
            Debug.Log("[AdminPanel] " + s);
        }
        public static void Error(string what, Exception e) { Add(Loc.T("<color=#ff7070>错误</color> ") + what + Loc.T("：") + e.Message); Debug.LogError("[AdminPanel] " + what + "\n" + e); }
    }

    /// <summary>持久化设置（PlayerPrefs，前缀 adminpanel.）。</summary>
    public static class Settings
    {
        const string P = "adminpanel.";
        public static int GetInt(string k, int d) => PlayerPrefs.GetInt(P + k, d);
        public static void SetInt(string k, int v) { PlayerPrefs.SetInt(P + k, v); }
        public static float GetFloat(string k, float d) => PlayerPrefs.GetFloat(P + k, d);
        public static void SetFloat(string k, float v) { PlayerPrefs.SetFloat(P + k, v); }
        public static bool GetBool(string k, bool d) => PlayerPrefs.GetInt(P + k, d ? 1 : 0) == 1;
        public static void SetBool(string k, bool v) { PlayerPrefs.SetInt(P + k, v ? 1 : 0); }
        public static string GetString(string k, string d) => PlayerPrefs.GetString(P + k, d);
        public static void SetString(string k, string v) { PlayerPrefs.SetString(P + k, v); }
        public static void Save() { PlayerPrefs.Save(); }
    }

    /// <summary>布尔开关（持久化），作弊/补丁读取它们。</summary>
    public class Flag
    {
        public readonly string Key, Label, Hint;
        public bool Value;
        public Flag(string key, string label, string hint, bool def = false) { Key = key; Label = label; Hint = hint; Value = Settings.GetBool("flag." + key, def); }
        public void Set(bool v) { if (v == Value) return; Value = v; Settings.SetBool("flag." + Key, v); Log.Add((v ? Loc.T("开启 ") : Loc.T("关闭 ")) + Label); }
        public static implicit operator bool(Flag f) => f != null && f.Value;
    }

    public static class Safe
    {
        public static void Run(string what, Action a)
        {
            try { a(); }
            catch (Exception e) { Log.Error(what, e); }
        }
        public static T Get<T>(Func<T> f, T fallback = default(T))
        {
            try { return f(); } catch { return fallback; }
        }
    }
}
