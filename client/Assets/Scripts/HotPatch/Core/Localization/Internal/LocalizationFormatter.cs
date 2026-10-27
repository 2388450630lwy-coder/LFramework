using System.Collections.Generic;
using System.Text.RegularExpressions;
using Game.Logger;

namespace Game.Core.Internal
{
    internal static class LocalizationFormatter
    {
        static readonly Regex NamedPlaceholderRegex = new(@"\{(\w+)\}", RegexOptions.Compiled);

        public static string Format(string template, object[] args)
        {
            if (string.IsNullOrEmpty(template) || args == null || args.Length == 0)
                return template;

            try
            {
                return string.Format(template, args);
            }
            catch (System.FormatException ex)
            {
                GameLogger.LogWarning($"[L10n] Format failed: {ex.Message}, template={template}");
                return template;
            }
        }

        public static string FormatNamed(string template, IReadOnlyDictionary<string, object> namedArgs)
        {
            if (string.IsNullOrEmpty(template) || namedArgs == null || namedArgs.Count == 0)
                return template;

            return NamedPlaceholderRegex.Replace(template, match =>
            {
                string name = match.Groups[1].Value;
                if (!namedArgs.TryGetValue(name, out object value) || value == null)
                {
                    GameLogger.LogWarning($"[L10n] Missing named arg: {name}, template={template}");
                    return match.Value;
                }

                return value.ToString();
            });
        }
    }
}
