using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Novolis.IO.Mobile.Android;

/// <summary>Result of a diagnostic evidence bundle.</summary>
public sealed record AndroidDiagnosticBundleResult(
    bool Ok,
    string Directory,
    IReadOnlyList<string> Files,
    IReadOnlyList<string> Warnings,
    AndroidFailure? Failure = null);
