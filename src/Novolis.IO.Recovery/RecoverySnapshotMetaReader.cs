using System.Text.Json;

namespace Novolis.IO.Recovery;

internal static class RecoverySnapshotMetaReader
{
    public static (DateTime TimestampUtc, string? ContentHash) Read(string metaPath, DateTime fallbackTimestampUtc)
    {
        if (!File.Exists(metaPath))
            return (fallbackTimestampUtc, null);

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(metaPath));
            return (ReadTimestamp(doc, fallbackTimestampUtc), ReadContentHash(doc));
        }
        catch
        {
            return (fallbackTimestampUtc, null);
        }
    }

    private static DateTime ReadTimestamp(JsonDocument doc, DateTime fallback)
    {
        if (doc.RootElement.TryGetProperty("timestampUtc", out var t)
            && DateTime.TryParse(t.GetString(), out var parsed))
            return parsed.ToUniversalTime();
        return fallback;
    }

    private static string? ReadContentHash(JsonDocument doc) =>
        doc.RootElement.TryGetProperty("contentHash", out var h) ? h.GetString() : null;
}