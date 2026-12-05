namespace Novolis.IO.Ndjson;

internal static class NdjsonRecordReadLoop
{
    public static void AppendChunk(
        ReadOnlySpan<byte> chunk,
        ref long position,
        ref long recordNumber,
        ref long lineStart,
        long skip,
        int take,
        PooledByteBuffer line,
        List<NdjsonRecord> records,
        Func<long, long, PooledByteBuffer, NdjsonRecord> parseRecord)
    {
        for (var indexOffset = 0; indexOffset < chunk.Length; indexOffset++)
        {
            var value = chunk[indexOffset];
            position++;

            if (value != (byte)'\n')
            {
                line.Append(value);
                continue;
            }

            if (recordNumber >= skip)
            {
                records.Add(parseRecord(recordNumber, lineStart, line));
                if (records.Count > take)
                    return;
            }

            recordNumber++;
            lineStart = position;
            line.Reset();
        }
    }
}