using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace AdminPanel
{
    static class DifficultyOverrides
    {
        internal static readonly FieldInfo[] Fields = typeof(DifficultyRules).GetFields(BindingFlags.Public | BindingFlags.Instance);
        static readonly Dictionary<string, string> values = new Dictionary<string, string>();
        static Difficulty preset;
        static DifficultyRules presetRules;
        static Difficulty current;

        internal static void Load()
        {
            values.Clear();
            foreach (string part in Settings.GetString("difficulty_overrides", "").Split(';'))
            {
                int separator = part.IndexOf('=');
                if (separator > 0) values[part.Substring(0, separator)] = part.Substring(separator + 1);
            }
            Reset();
        }

        internal static void Reset()
        {
            preset = null;
            presetRules = null;
            current = null;
        }

        internal static DifficultyRules Edit(Difficulty difficulty)
            => (ReferenceEquals(difficulty, current) ? current : ForCurrent(difficulty, edit: true))?.rules;

        // The game uses Current.rules during startup as well as during play.
        // Keep registered presets untouched and supply a private copy to the current game.
        internal static Difficulty ForCurrent(Difficulty original, bool edit = false)
        {
            DifficultyRules originalRules = original?.rules;
            if (original != preset || originalRules != presetRules)
            {
                current = null;
                preset = original;
                presetRules = originalRules;
            }
            if (current != null) return current;
            if (originalRules == null) return original;

            bool applySaved = Cheats.ApplyDifficultyOverrides && values.Count > 0;
            if (!edit && !applySaved) return original;

            DifficultyRules rules = originalRules.Clone();
            if (applySaved) ApplySaved(rules);
            current = new Difficulty
            {
                id = original.id,
                order = original.order,
                source = original.source,
                titleProvider = original.titleProvider,
                subtitleProvider = original.subtitleProvider,
                iconKey = original.iconKey,
                unranked = original.unranked,
                standIn = original.standIn,
                achievementsDisabled = original.achievementsDisabled,
                hideEffectLines = original.hideEffectLines,
                rules = rules
            };
            current.notes.AddRange(original.notes);
            return current;
        }

        internal static void Save(DifficultyRules rules, DifficultyRules reference)
        {
            values.Clear();
            foreach (FieldInfo field in Fields)
            {
                object value = field.GetValue(rules);
                if (!Equals(value, field.GetValue(reference)))
                    values[field.Name] = Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            Cheats.ApplyDifficultyOverrides.Set(true);
            Persist();
            Log.Add(Loc.T("保存难度覆盖 ") + values.Count + Loc.T(" 项"));
        }

        internal static void SetAutoApply(bool enabled)
        {
            if (Cheats.ApplyDifficultyOverrides.Value == enabled) return;
            Cheats.ApplyDifficultyOverrides.Set(enabled);
            Settings.Save();
        }

        internal static void Clear()
        {
            values.Clear();
            Reset();
            Persist();
        }

        static void Persist()
        {
            Settings.SetString("difficulty_overrides", string.Join(";", values.Select(pair => pair.Key + "=" + pair.Value)));
            Settings.Save();
        }

        static void ApplySaved(DifficultyRules rules)
        {
            foreach (FieldInfo field in Fields)
            {
                if (!values.TryGetValue(field.Name, out string value)) continue;
                if (field.FieldType == typeof(int) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int integer))
                    field.SetValue(rules, integer);
                else if (field.FieldType == typeof(float) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) && !float.IsNaN(number) && !float.IsInfinity(number))
                    field.SetValue(rules, number);
                else if (field.FieldType == typeof(bool) && bool.TryParse(value, out bool flag))
                    field.SetValue(rules, flag);
            }
        }
    }

    [HarmonyPatch(typeof(Difficulty), nameof(Difficulty.Current), MethodType.Getter)]
    static class Patch_CurrentDifficulty
    {
        static void Postfix(ref Difficulty __result) => __result = DifficultyOverrides.ForCurrent(__result);
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.StartNewGame))]
    static class Patch_DifficultyNewGame
    {
        static void Prefix() => DifficultyOverrides.Reset();
    }
}
