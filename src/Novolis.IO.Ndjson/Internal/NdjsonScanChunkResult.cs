namespace Novolis.IO.Ndjson;

internal enum NdjsonScanChunkResult
{
    Scanned,
    FinishedEarly,
    EndOfStream,
}