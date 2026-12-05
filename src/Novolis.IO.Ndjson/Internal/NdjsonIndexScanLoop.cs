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

            if (RegisterNewline(state, position, requiredRecordCount, indexInterval))
                return true;
        }

        state.LastScanBytes = position - startOffset;
        return false;
    }

    private static bool RegisterNewline(
        NdjsonIndexState state,
        long position,
        long requiredRecordCount,
        int indexInterval)
    {
        state.RecordCount++;
        state.LastCompleteRecordOffset = position;
        state.IndexedLength = position;

        if (state.RecordCount % indexInterval == 0)
            NdjsonFileIndexerAddEntry.Add(state, state.RecordCount, position);

        return state.RecordCount >= requiredRecordCount;
    }
}