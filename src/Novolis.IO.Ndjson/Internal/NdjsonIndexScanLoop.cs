namespace Novolis.IO.Ndjson;

internal static class NdjsonIndexScanLoop
{
    public static bool TryScanBuffer(
        ReadOnlySpan<byte> buffer,
        ref long position,
        NdjsonIndexState state,
        long requiredRecordCount,
        int indexInterval,
        long startOffset)
    {
        for (var index = 0; index < buffer.Length; index++)
        {
            position++;

            if (buffer[index] != (byte)'\n')
                continue;

            state.RecordCount++;
            state.LastCompleteRecordOffset = position;
            state.IndexedLength = position;

            if (state.RecordCount % indexInterval == 0)
                NdjsonFileIndexerAddEntry.Add(state, state.RecordCount, position);

            if (state.RecordCount >= requiredRecordCount)
                return true;
        }

        state.LastScanBytes = position - startOffset;
        return false;
    }
}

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