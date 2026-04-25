using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using System.Collections;
using System.Reflection;

namespace Potent_Strike.Potent_StrikeCode;

//You're recommended but not required to keep all your code in this package and all your assets in the Potent_Strike folder.
[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "Potent_Strike"; //At the moment, this is used only for the Logger and harmony names.
    private const string ExpectedCardId = "POTENT_STRIKE-POTENT_STRIKE";
    private static bool _diagnosticsRan;

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } =
        new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        Harmony harmony = new(ModId);

        harmony.PatchAll();
        RunStartupDiagnostics();
    }

    private static void RunStartupDiagnostics()
    {
        if (_diagnosticsRan)
            return;

        _diagnosticsRan = true;
        GD.Print($"[{ModId}] Initialize called. Verifying custom card registration for '{ExpectedCardId}'.");
        TryLogCardPresence(ExpectedCardId);
    }

    private static void TryLogCardPresence(string expectedCardId)
    {
        try
        {
            Type? modelDbType = Type.GetType("MegaCrit.Sts2.Core.Models.ModelDb, sts2");
            if (modelDbType is null)
            {
                GD.PrintErr($"[{ModId}] Could not resolve ModelDb type. Card lookup skipped.");
                return;
            }

            PropertyInfo? cardDbProperty = modelDbType.GetProperty("CardDb", BindingFlags.Public | BindingFlags.Static)
                                         ?? modelDbType.GetProperty("Cards", BindingFlags.Public | BindingFlags.Static)
                                         ?? modelDbType.GetProperty("CardModels", BindingFlags.Public | BindingFlags.Static);

            if (cardDbProperty is null)
            {
                GD.PrintErr($"[{ModId}] ModelDb does not expose a known card database property.");
                return;
            }

            object? cardDb = cardDbProperty.GetValue(null);
            if (cardDb is null)
            {
                GD.PrintErr($"[{ModId}] Card database '{cardDbProperty.Name}' is null.");
                return;
            }

            if (TryContainsCardId(cardDb, expectedCardId, out string details))
            {
                GD.Print($"[{ModId}] Found card '{expectedCardId}' in ModelDb ({details}).");
                return;
            }

            GD.PrintErr($"[{ModId}] Did not find card '{expectedCardId}' in ModelDb ({details}).");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[{ModId}] Card registration check failed: {ex}");
        }
    }

    private static bool TryContainsCardId(object cardDb, string expectedCardId, out string details)
    {
        Type cardDbType = cardDb.GetType();

        foreach (string methodName in new[] { "ContainsKey", "Contains", "Has" })
        {
            MethodInfo? containsMethod = cardDbType.GetMethod(methodName, new[] { typeof(string) });
            if (containsMethod?.ReturnType == typeof(bool))
            {
                bool found = (bool)containsMethod.Invoke(cardDb, new object[] { expectedCardId })!;
                details = $"{cardDbType.Name}.{methodName}(string)";
                return found;
            }
        }

        MethodInfo? getMethod = cardDbType.GetMethod("Get", new[] { typeof(string) })
                              ?? cardDbType.GetMethod("GetValueOrDefault", new[] { typeof(string) });
        if (getMethod is not null)
        {
            object? value = getMethod.Invoke(cardDb, new object[] { expectedCardId });
            details = $"{cardDbType.Name}.{getMethod.Name}(string)";
            return value is not null;
        }

        if (cardDb is IEnumerable enumerable)
        {
            int scanned = 0;
            foreach (object? entry in enumerable)
            {
                scanned++;
                if (EntryMatchesId(entry, expectedCardId))
                {
                    details = $"enumerated {scanned} entries";
                    return true;
                }

                if (scanned >= 5000)
                    break;
            }

            details = $"enumerated {scanned} entries";
            return false;
        }

        details = $"unsupported card DB type {cardDbType.FullName}";
        return false;
    }

    private static bool EntryMatchesId(object? entry, string expectedCardId)
    {
        if (entry is null)
            return false;

        Type entryType = entry.GetType();

        // KeyValuePair-like entries are common when enumerating dictionaries.
        PropertyInfo? keyProperty = entryType.GetProperty("Key");
        if (keyProperty?.PropertyType == typeof(string))
        {
            string? key = keyProperty.GetValue(entry) as string;
            if (string.Equals(key, expectedCardId, StringComparison.Ordinal))
                return true;
        }

        foreach (string propertyName in new[] { "Id", "ModelId", "CardId" })
        {
            PropertyInfo? idProperty = entryType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
            if (idProperty?.PropertyType == typeof(string))
            {
                string? value = idProperty.GetValue(entry) as string;
                if (string.Equals(value, expectedCardId, StringComparison.Ordinal))
                    return true;
            }
        }

        return false;
    }
}
