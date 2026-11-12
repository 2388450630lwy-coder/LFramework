using System;
using cfg;

namespace Game.Core
{
    public static partial class GlobalData
    {
        private static T ReadValue<T>(TbGlobalData table, string key, string expectedType, Func<string, T> parse)
        {
            GlobalDataEntry entry = table.GetOrDefault(key);
            if (entry == null)
                throw new InvalidOperationException($"GlobalData.Initialize failed, missing Key={key}");

            if (entry.Type != expectedType)
            {
                throw new InvalidOperationException($"GlobalData.Initialize failed, Key={key}, ExpectedType={expectedType}, ActualType={entry.Type}");
            }

            try
            {
                return parse(entry.Value);
            }
            catch (Exception ex) when (ex is FormatException || ex is OverflowException)
            {
                throw new InvalidOperationException($"GlobalData.Initialize failed, Key={key}, Type={expectedType}, Value={entry.Value}", ex);
            }
        }
    }
}
