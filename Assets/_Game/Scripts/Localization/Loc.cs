using System;
using System.Collections.Generic;
using System.Globalization;
using Razef.Stats;
using UnityEngine;

namespace Razef.Localization
{
    /// <summary>
    /// The current UI language and every player-facing string (spec 2026-10-17 §2). A key missing in English falls back
    /// to Indonesian, then to the key itself, so a text is never empty.
    /// </summary>
    public static class Loc
    {
        public static Language Current { get; private set; } = Language.Id;

        /// <summary>Raised after <see cref="Set"/> actually changes the language.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = Language.Id;
            Changed = null;
        }

        public static void Set(Language language)
        {
            if (language == Current) return;
            Current = language;
            Changed?.Invoke();
        }

        public static IReadOnlyDictionary<string, string> Table(Language language) =>
            language == Language.En ? StringsEn.Table : StringsId.Table;

        public static string T(string key)
        {
            if (key == null) return "";
            if (Table(Current).TryGetValue(key, out var text)) return text;
            if (StringsId.Table.TryGetValue(key, out text)) return text;
            return key;
        }

        public static string T(string key, params object[] args) => string.Format(CultureInfo.InvariantCulture, T(key), args);

        /// <summary>"0.##" with the language's decimal mark: 3,75 (Id) or 3.75 (En).</summary>
        public static string Number(float value)
        {
            string s = value.ToString("0.##", CultureInfo.InvariantCulture);
            return Current == Language.Id ? s.Replace('.', ',') : s;
        }

        public static string WeaponName(WeaponDefinition w) => Lookup($"weapon.{w.id}.name", w.displayName);
        /// <summary>One line on the weapon's special technique (spec 2026-12-12 ciri khas).</summary>
        public static string WeaponTechnique(WeaponDefinition w) => Lookup($"weapon.{w.id}.technique", "");
        public static string BuffName(BuffDefinition b) => Lookup($"buff.{b.id}.name", b.displayName);
        public static string BuffBenefit(BuffDefinition b) => Lookup($"buff.{b.id}.benefit", b.benefitText);
        public static string BuffTradeoff(BuffDefinition b) => Lookup($"buff.{b.id}.tradeoff", b.tradeoffText);
        public static string EnemyName(string enemyId, string fallback) => Lookup($"enemy.{enemyId}.name", fallback);

        static string Lookup(string key, string fallback)
        {
            string text = T(key);
            return text == key ? fallback : text;
        }
    }
}
