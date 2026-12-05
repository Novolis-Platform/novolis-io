namespace Novolis.IO.Ndjson;

internal static class NdjsonFileIndexerScan
{
    private static async Task<(NdjsonScanChunkResult Result, long Position)> TryScanNextChunkAsync(
        Stream stream,
        byte[] buffer,
        long position,
        long targetLength,
        NdjsonIndexState state,
        long requiredRecordCount,
        int indexInterval,
        long startOffset,
        CancellationToken cancellationToken)
    {
        var requested = (int)Math.Min(buffer.Length, targetLength - position);
        var read = await stream.ReadAsync(buffer.AsMemory(0, requested), cancellationToken).ConfigureAwait(false);
        if (read == 0)
            return (NdjsonScanChunkResult.EndOfStream, position);

        cancellationToken.ThrowIfCancellationRequested();
        var nextPosition = position;
        var finishedEarly = NdjsonIndexScanLoop.TryScanBuffer(
            buffer.AsSpan(0, read),
            ref nextPosition,
            state,
            requiredRecordCount,
            indexInterval,
            startOffset);
        return finishedEarly
            ? (NdjsonScanChunkResult.FinishedEarly, nextPosition)
            : (NdjsonScanChunkResult.Scanned, nextPosition);
    }
    public static async Task ScanStreamAsync(
        Stream stream,
        NdjsonIndexState state,
        long startOffset,
        long targetLength,
        long requiredRecordCount,
        int indexInterval,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        var position = startOffset;
        while (position < targetLength)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (complete, nextPosition) = await TryScanNextChunkAsync(
                stream,
                buffer,
                position,
                targetLength,
                state,
                requiredRecordCount,
                indexInterval,
                startOffset,
                cancellationToken).ConfigureAwait(false);
            position = nextPosition;
            if (complete == NdjsonScanChunkResult.FinishedEarly)
                return;
            if (complete == NdjsonScanChunkResult.EndOfStream)
                break;
        }

        state.IndexedLength = position;
    }
}