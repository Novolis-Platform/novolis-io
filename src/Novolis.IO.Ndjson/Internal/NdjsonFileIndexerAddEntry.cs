namespace Novolis.IO.Ndjson;

internal static class NdjsonFileIndexerAddEntry
{
    public static void Add(NdjsonIndexState state, long recordNumber, long byteOffset)
    {
        if (state.Entries.Count > 0
            && state.Entries[^1] is var previous
            && previous.RecordNumber == recordNumber)
        {
            state.Entries[^1] = new NdjsonIndexEntry(recordNumber, byteOffset);
            return;
        }

        state.Entries.Add(new NdjsonIndexEntry(recordNumber, byteOffset));
    }
}