using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Novolis.IO.Mobile.Android;

/// <summary>Finite logcat capture output.</summary>
public sealed record AndroidLogcatCapture(
    bool Ok,
    string Text,
    AdbProcessResult Process,
    AndroidFailure? Failure = null);
