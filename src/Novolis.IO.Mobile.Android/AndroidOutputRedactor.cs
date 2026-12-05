using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Novolis.IO.Mobile.Android;

/// <summary>Redacts common credentials from Android evidence text.</summary>
public static partial class AndroidOutputRedactor
{
    /// <summary>Redacts bearer, key, secret, password, and token assignments.</summary>
    public static string Redact(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return text ?? "";
        return SecretAssignmentRegex().Replace(text, "$1[REDACTED]");
    }

    /// <summary>
    /// Creates a device report suitable for sharing by removing transport and
    /// hardware identifiers while preserving diagnostic facts.
    /// </summary>
    public static AndroidDeviceInfo RedactDeviceInfo(AndroidDeviceInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        return new AndroidDeviceInfo
        {
            Serial = RedactIdentifier(info.Serial),
            State = info.State,
            Model = info.Model,
            Manufacturer = info.Manufacturer,
            Brand = info.Brand,
            ProductName = info.ProductName,
            Device = info.Device,
            Board = info.Board,
            Hardware = info.Hardware,
            AndroidVersion = info.AndroidVersion,
            SdkVersion = info.SdkVersion,
            FirstApiLevel = info.FirstApiLevel,
            SecurityPatch = info.SecurityPatch,
            BuildDisplay = info.BuildDisplay,
            BuildId = info.BuildId,
            BuildType = info.BuildType,
            BuildTags = info.BuildTags,
            Fingerprint = RedactOptionalIdentifier(info.Fingerprint),
            Bootloader = info.Bootloader,
            Baseband = info.Baseband,
            HardwareSerial = RedactOptionalIdentifier(info.HardwareSerial),
            AndroidId = RedactOptionalIdentifier(info.AndroidId),
            Abi = info.Abi,
            AbiList = info.AbiList,
            CpuCoreCount = info.CpuCoreCount,
            CpuHardware = info.CpuHardware,
            Timezone = info.Timezone,
            UptimeSeconds = info.UptimeSeconds,
            Battery = info.Battery,
            Memory = info.Memory,
            Display = info.Display,
            Storage = info.Storage
                .Select(storage => storage with { MountedOn = RedactIdentifier(storage.MountedOn) })
                .ToArray(),
            RawExtras = RedactDeviceIdentifiers(Redact(info.RawExtras)),
        };
    }

    /// <summary>
    /// Creates a shareable inventory while removing transport and hardware
    /// identifiers from its device snapshot.
    /// </summary>
    public static AndroidDeviceInventory RedactInventory(AndroidDeviceInventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        return inventory with
        {
            Device = RedactDeviceInfo(inventory.Device),
        };
    }

    private static string RedactIdentifier(string value) =>
        string.IsNullOrWhiteSpace(value) ? value : "[REDACTED]";

    private static string? RedactOptionalIdentifier(string? value) =>
        string.IsNullOrWhiteSpace(value) ? value : "[REDACTED]";

    private static string? RedactDeviceIdentifiers(string? value) =>
        string.IsNullOrEmpty(value)
            ? value
            : DeviceIdentifierRegex().Replace(value, "$1[REDACTED]$3");

    [GeneratedRegex(
        @"(?i)(\b(?:uniqueId|mPhysicalDisplayId|mDisplayToken)\s*[=:]\s*['""]?)([^,'""}\s]+)(['""]?)",
        RegexOptions.CultureInvariant)]
    private static partial Regex DeviceIdentifierRegex();

    [GeneratedRegex(
        @"(?i)(\b(?:authorization|access[_-]?token|refresh[_-]?token|client[_-]?secret|api[_-]?key|password|secret|token)\b\s*[:=]\s*(?:bearer\s+)?)([^\s,;""']+)",
        RegexOptions.CultureInvariant)]
    private static partial Regex SecretAssignmentRegex();
}
