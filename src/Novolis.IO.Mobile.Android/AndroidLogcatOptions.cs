using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Novolis.IO.Mobile.Android;

/// <summary>Options for finite logcat capture.</summary>
public sealed class AndroidLogcatOptions
{
    /// <summary>Target serial.</summary>
    public string? Serial { get; init; }

    /// <summary>Only retain lines containing this package text.</summary>
    public string? PackageName { get; init; }

    /// <summary>Optional adb logcat time selector such as <c>-t 200</c>.</summary>
    public int? LastLines { get; init; } = 500;

    /// <summary>Whether to clear the log buffer before capture.</summary>
    public bool ClearBeforeCapture { get; init; }

    /// <summary>Finite operation timeout.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
}
