using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Novolis.IO.Mobile.Android;

/// <summary>Screenshot capture output.</summary>
public sealed record AndroidScreenshotCapture(
    bool Ok,
    string Path,
    AdbBinaryProcessResult Process,
    AndroidFailure? Failure = null);
