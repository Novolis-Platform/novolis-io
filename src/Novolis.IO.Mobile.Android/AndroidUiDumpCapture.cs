using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Novolis.IO.Mobile.Android;

/// <summary>UIAutomator hierarchy capture output.</summary>
public sealed record AndroidUiDumpCapture(
    bool Ok,
    string? Xml,
    string? Path,
    AdbProcessResult Process,
    AndroidFailure? Failure = null);
