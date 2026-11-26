using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace LittleLich.Reworked
{
    public static class ReworkedText
    {
        const string Preference = "LittleLich.Language";
        static readonly Dictionary<string, (string English, string Russian)> strings = new Dictionary<string, (string, string)>();
        static bool russian, ready;
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            ready = false;
            Changed = null;
        }

        static void Initialize()
        {
            if (ready) return;
            ready = true;
            russian = PlayerPrefs.GetString(Preference, Application.systemLanguage == SystemLanguage.Russian ? "ru" : "en") == "ru";
            strings.Clear();
            var table = Resources.Load<TextAsset>("LittleLichTranslations");
            if (!table)
            {
                Debug.LogError("LittleLichTranslations was not found.");
                return;
            }
            foreach (var line in table.text.Split('\n'))
            {
                var columns = line.TrimEnd('\r').Split('|');
                if (columns.Length != 3) continue;
                strings.Add(columns[0], (columns[1].Replace("\\n", "\n"), columns[2].Replace("\\n", "\n")));
            }
        }

        public static void SelectLocale(string code)
        {
            Initialize();
            if (code != "en" && code != "ru") return;
            russian = code == "ru";
            PlayerPrefs.SetString(Preference, code);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string Get(string key)
        {
            Initialize();
            return strings.TryGetValue(key, out var value) ? (russian ? value.Russian : value.English) : key;
        }

        public static string Format(string key, params object[] arguments)
        {
            var text = Get(key);
            return string.Format(russian ? CultureInfo.GetCultureInfo("ru-RU") : CultureInfo.GetCultureInfo("en-US"), text, arguments);
        }

        public static string Name(StaffDefinition weapon) => weapon ? Get("weapon." + weapon.Id) : string.Empty;
        public static string Name(UnitDefinition unit) => unit ? Get("unit." + unit.Id) : string.Empty;
        public static string MissingCorpses(int count)
        {
            Initialize();
            int ending = russian ? count % 100 >= 11 && count % 100 <= 14 ? 2 : count % 10 == 1 ? 0 : count % 10 >= 2 && count % 10 <= 4 ? 1 : 2 : count == 1 ? 0 : 2;
            return Format("summon.missing." + ending, count);
        }
    }
}
