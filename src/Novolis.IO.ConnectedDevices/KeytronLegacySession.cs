using System.IO;
using HidSharp;
using HidSharp.Reports;
using HidSharp.Reports.Input;

namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// Reads and writes the known factory-firmware protocol used by the exact
/// FeiMa F_K16 4×4 pad (`6D7D:DCFC`).
/// </summary>
/// <remarks>
/// This is deliberately separate from the WebHub/v105 session. Factory firmware
/// uses report ID 2 with 31 data bytes and stores three-byte actions. Writes
/// replace the action table in flash; callers should read, back up, and verify
/// before applying a map. Firmware-update and reset commands are not exposed.
/// </remarks>
public sealed class KeytronLegacySession : IDisposable
{
    private const int DataLength = 31;
    private const int DefaultActionCount = 25;
    private const int DefaultLedCount = 16;
    private const byte ReadVersionCommand = 0x01;
    private const byte ReadKeyMapCommand = 0x02;
    private const byte ReadLedEffectCommand = 0x03;
    private const byte ReadLedMapCommand = 0x04;
    private const byte ReadMacroCommand = 0x05;
    private const byte ReadLightingCommand = 0x0A;
    private const byte WriteLightingCommand = 0x0B;
    private const byte WriteKeyMapCommand = 0x82;
    private const byte WriteLedEffectCommand = 0x83;
    private const byte WriteLedMapCommand = 0x84;
    private const byte WriteMacroCommand = 0x85;

    private readonly HidStream _stream;
    private readonly HidDeviceInputReceiver _receiver;
    private readonly KeytronLegacyOutputTransport _outputTransport;
    private readonly byte[] _inputBuffer;
    private readonly int _inputReportId;
    private readonly int _outputReportId;
    private readonly bool _reportsUseId;
    private readonly int _outputReportLength;
    private bool _disposed;

    internal KeytronLegacySession(ConnectedHidDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        if (!new WebHubMacroPad(device).SupportsLegacyFrames)
        {
            throw new NotSupportedException(
                "This interface does not expose the 32-byte factory-firmware report shape.");
        }

        var descriptor = device.GetNativeReportDescriptor();
        var inputReport = descriptor.InputReports.FirstOrDefault()
            ?? throw new InvalidDataException("The Keytron interface has no input report.");
        var outputReport = descriptor.OutputReports.FirstOrDefault()
            ?? throw new InvalidDataException("The Keytron interface has no output report.");

        _reportsUseId = descriptor.ReportsUseID;
        _inputReportId = inputReport.ReportID;
        _outputReportId = outputReport.ReportID;
        _outputReportLength = outputReport.Length;
        if (!_reportsUseId
            || _inputReportId != 2
            || _outputReportId != 2
            || inputReport.Length < DataLength + 1
            || _outputReportLength < DataLength + 1)
        {
            throw new NotSupportedException(
                "The factory Keytron protocol requires report ID 2 and 32-byte reports.");
        }

        _inputBuffer = new byte[Math.Max(1, descriptor.MaxInputReportLength)];
        _stream = device.OpenNativeStream();
        _outputTransport = new KeytronLegacyOutputTransport(device.Descriptor.DevicePath);
        try
        {
            _receiver = descriptor.CreateHidDeviceInputReceiver();
            _receiver.Start(_stream);
        }
        catch
        {
            _outputTransport.Dispose();
            _stream.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Reads the factory firmware's raw version response.
    /// </summary>
    public KeytronLegacyDeviceInfo ReadDeviceInfo(TimeSpan? timeout = null)
    {
        var response = SendAndReceive(
            [ReadVersionCommand],
            timeout ?? TimeSpan.FromSeconds(2));
        return new KeytronLegacyDeviceInfo(
            [ (byte)_inputReportId, .. response ]);
    }

    /// <summary>
    /// Reads the factory lighting-effect record. Command 0x03 returns a
    /// complete 10-byte record; the older 0x0A read is kept as a fallback.
    /// </summary>
    public KeytronLegacyLightingResponse ReadLighting(TimeSpan? timeout = null)
    {
        var wait = timeout ?? TimeSpan.FromSeconds(2);
        try
        {
            var response = SendAndReceive(
                [ReadLedEffectCommand, 0x00, 0x00],
                wait);
            var lighting = new KeytronLegacyLightingResponse(
                [ (byte)_inputReportId, .. response ]);
            if (lighting.TryGetLedEffect(out _))
            {
                return lighting;
            }
        }
        catch (TimeoutException)
        {
        }

        var fallback = SendAndReceive(
            [ReadLightingCommand],
            wait);
        return new KeytronLegacyLightingResponse(
            [ (byte)_inputReportId, .. fallback ]);
    }

    /// <summary>
    /// Reads the current lighting-effect selector with command 0x03 0xFF.
    /// </summary>
    public KeytronLegacyLightingResponse ReadCurrentLedEffect(TimeSpan? timeout = null)
    {
        var response = SendAndReceive(
            [ReadLedEffectCommand, 0xFF, 0x00],
            timeout ?? TimeSpan.FromSeconds(2));
        return new KeytronLegacyLightingResponse(
            [ (byte)_inputReportId, .. response ]);
    }

    /// <summary>
    /// Writes mode, brightness, speed, custom-color, and HSV settings.
    /// </summary>
    /// <remarks>
    /// The device echoes the accepted settings in its response. Callers should
    /// retain that response and use <see cref="KeytronLegacyLightingResponse.TryGetSettings"/>
    /// for verification.
    /// </remarks>
    public KeytronLegacyLightingResponse WriteLighting(
        KeytronLegacyLightingSettings settings,
        TimeSpan? timeout = null)
    {
        var wait = timeout ?? TimeSpan.FromSeconds(2);
        var effect = new KeytronLegacyLedEffect(
            0,
            settings.Mode,
            ClampLightingLevel(settings.Brightness, KeytronLegacyLedEffect.MaxBrightness),
            ClampLightingLevel(settings.Speed, KeytronLegacyLedEffect.MaxSpeed),
            settings.Custom ? KeytronLegacyLedEffect.CustomColorFlag : (byte)0x00,
            settings.Hue,
            settings.Saturation,
            settings.Value);
        try
        {
            return WriteLedEffect(effect, wait);
        }
        catch (Exception exception) when (
            exception is TimeoutException or InvalidDataException)
        {
            var command = new byte[15];
            command[0] = WriteLightingCommand;
            command[1] = 0x0B;
            (settings with
            {
                Brightness = ClampLightingLevel(settings.Brightness, KeytronLegacyLedEffect.MaxBrightness),
                Speed = ClampLightingLevel(settings.Speed, KeytronLegacyLedEffect.MaxSpeed),
            }).ToCommandSettings().CopyTo(command, 2);
            var response = SendAndReceive(command, wait);
            return new KeytronLegacyLightingResponse(
                [ (byte)_inputReportId, .. response ]);
        }
    }

    /// <summary>
    /// Writes a 10-byte lighting-effect record with vendor command 0x83.
    /// </summary>
    public KeytronLegacyLightingResponse WriteLedEffect(
        KeytronLegacyLedEffect effect,
        TimeSpan? timeout = null)
    {
        effect = effect with
        {
            Brightness = ClampLightingLevel(effect.Brightness, KeytronLegacyLedEffect.MaxBrightness),
            Speed = ClampLightingLevel(effect.Speed, KeytronLegacyLedEffect.MaxSpeed),
        };
        var command = new byte[13];
        command[0] = WriteLedEffectCommand;
        command[1] = effect.Layer;
        command[2] = 0x0A;
        effect.ToRecordBytes().CopyTo(command, 3);
        var wait = timeout ?? TimeSpan.FromSeconds(2);
        var response = SendAndReceive(command, wait);
        if (response.Length < 4
            || response[0] != WriteLedEffectCommand
            || response[3] != 0x01)
        {
            throw new InvalidDataException(
                $"Unexpected factory-firmware lighting acknowledgement: " +
                $"{Convert.ToHexString(response)}");
        }

        SelectCurrentLedEffect(effect.Layer == 0xFF ? (byte)0 : effect.Layer, wait);
        return new KeytronLegacyLightingResponse(
            [ (byte)_inputReportId, .. response ]);
    }

    /// <summary>
    /// Selects the active lighting layer with vendor command 0x83 0xFF.
    /// keyboardtool sends this after writing effect records.
    /// </summary>
    public void SelectCurrentLedEffect(byte layer = 0, TimeSpan? timeout = null)
    {
        var wait = timeout ?? TimeSpan.FromSeconds(2);
        var response = SendAndReceive(
            [WriteLedEffectCommand, 0xFF, 0x01, layer],
            wait);
        if (response.Length < 4
            || response[0] != WriteLedEffectCommand
            || response[3] != 0x01)
        {
            throw new InvalidDataException(
                $"Unexpected factory-firmware effect-select acknowledgement: " +
                $"{Convert.ToHexString(response)}");
        }
    }

    /// <summary>
    /// Reads the 16 per-key RGB colors.
    /// </summary>
    public IReadOnlyList<KeytronLegacyLedColor> ReadLedMap(
        int ledCount = DefaultLedCount,
        TimeSpan? timeout = null)
    {
        if (ledCount is < 1 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(ledCount));
        }

        var requiredLength = checked(ledCount * 3);
        var raw = ReadMapBytes(
            [
                ReadLedMapCommand,
                0x00,
                0x04,
                0x00,
                0x00,
                (byte)(requiredLength >> 8),
                (byte)requiredLength,
            ],
            requiredLength,
            timeout ?? TimeSpan.FromSeconds(2));

        var colors = new KeytronLegacyLedColor[ledCount];
        for (var index = 0; index < ledCount; index++)
        {
            colors[index] = KeytronLegacyLedColor.FromBytes(raw.AsSpan(index * 3, 3));
        }

        return colors;
    }

    /// <summary>
    /// Writes the per-key RGB map and waits for every acknowledgement.
    /// </summary>
    public void WriteLedMap(
        IReadOnlyList<KeytronLegacyLedColor> colors,
        TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(colors);
        if (colors.Count is < 1 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(colors));
        }

        var raw = new byte[checked(colors.Count * 3)];
        for (var index = 0; index < colors.Count; index++)
        {
            colors[index].ToByteArray().CopyTo(raw, index * 3);
        }

        WriteChunkedTable(
            WriteLedMapCommand,
            0x00,
            0x0000,
            raw,
            timeout ?? TimeSpan.FromSeconds(2));
    }

    /// <summary>
    /// Reads the factory macro index and unit tables.
    /// </summary>
    public KeytronLegacyMacroTable ReadMacros(TimeSpan? timeout = null)
    {
        var wait = timeout ?? TimeSpan.FromSeconds(4);
        var indexBytes = ReadMapBytes(
            [ReadMacroCommand, 0x00, 0x04, 0x00, 0x00, 0x00, 0x80],
            128,
            wait);
        var unitBytes = ReadMapBytes(
            [
                ReadMacroCommand,
                0x01,
                0x04,
                0x00,
                0x00,
                (byte)(KeytronLegacyMacroTable.UnitStorageBytes >> 8),
                (byte)(KeytronLegacyMacroTable.UnitStorageBytes & 0xFF),
            ],
            KeytronLegacyMacroTable.UnitStorageBytes,
            wait);

        var macros = new List<KeytronLegacyMacro>(KeytronLegacyMacroTable.IndexSlotCount);
        for (var slot = 0; slot < KeytronLegacyMacroTable.IndexSlotCount; slot++)
        {
            macros.Add(DecodeMacroSlot(slot, indexBytes, unitBytes));
        }

        return new KeytronLegacyMacroTable(macros);
    }

    private static KeytronLegacyMacro DecodeMacroSlot(
        int slot,
        byte[] indexBytes,
        byte[] unitBytes)
    {
        var offset = slot * 4;
        var start = (ushort)(indexBytes[offset] | indexBytes[offset + 1] << 8);
        var length = (ushort)(indexBytes[offset + 2] | indexBytes[offset + 3] << 8);
        var events = new List<KeytronLegacyMacroEvent>(length);
        for (var unit = 0; unit < length; unit++)
        {
            var unitOffset = (start + unit) * 4;
            if (unitOffset + 4 > unitBytes.Length)
            {
                break;
            }

            events.Add(KeytronLegacyMacroEvent.FromBytes(unitBytes.AsSpan(unitOffset, 4)));
        }

        return new KeytronLegacyMacro(slot, start, events);
    }

    /// <summary>
    /// Writes the macro unit table and then the index table.
    /// </summary>
    public void WriteMacros(
        KeytronLegacyMacroTable table,
        TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(table);
        var wait = timeout ?? TimeSpan.FromSeconds(4);
        var units = table.ToUnitBytes();
        if (units.Length > 0)
        {
            WriteChunkedTable(WriteMacroCommand, 0x01, 0x0000, units, wait);
        }

        WriteChunkedTable(
            WriteMacroCommand,
            0x00,
            0x0000,
            table.ToIndexBytes(),
            wait);
    }

    /// <summary>
    /// Reads the 16 key and nine knob action slots.
    /// </summary>
    public IReadOnlyList<KeytronLegacyAction> ReadActions(
        int actionCount = DefaultActionCount,
        TimeSpan? timeout = null)
    {
        if (actionCount is < 1 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(actionCount));
        }

        var requiredLength = checked(actionCount * 3);
        var request =
            new byte[]
            {
                ReadKeyMapCommand,
                0x00,
                0x04,
                0x00,
                0x00,
                (byte)(requiredLength >> 8),
                (byte)requiredLength,
            };
        var raw = ReadMapBytes(
            request,
            requiredLength,
            timeout ?? TimeSpan.FromSeconds(2));

        var actions = new KeytronLegacyAction[actionCount];
        for (var index = 0; index < actionCount; index++)
        {
            actions[index] = KeytronLegacyAction.FromBytes(
                raw.AsSpan(index * 3, 3));
        }

        return actions;
    }

    /// <summary>
    /// Replaces the selected action in flash and leaves verification to the caller.
    /// </summary>
    public void WriteAction(
        int actionIndex,
        KeytronLegacyAction action,
        TimeSpan? timeout = null)
    {
        if (actionIndex is < 0 or >= DefaultActionCount)
        {
            throw new ArgumentOutOfRangeException(nameof(actionIndex));
        }

        var actions = ReadActions(DefaultActionCount, timeout);
        var copy = actions.ToArray();
        copy[actionIndex] = action;
        WriteActions(copy, timeout);
    }

    /// <summary>
    /// Writes a complete factory-firmware action table using the documented
    /// length-prefixed stream and waits for every acknowledgement.
    /// </summary>
    public void WriteActions(
        IReadOnlyList<KeytronLegacyAction> actions,
        TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Count is < 1 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(actions));
        }

        var raw = new byte[checked(actions.Count * 3)];
        for (var index = 0; index < actions.Count; index++)
        {
            actions[index].ToByteArray().CopyTo(raw, index * 3);
        }

        WriteChunkedTable(
            WriteKeyMapCommand,
            0x00,
            0x0000,
            raw,
            timeout ?? TimeSpan.FromSeconds(2));
    }

    /// <summary>
    /// Stops receiving reports and closes the configuration interface.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _outputTransport.Dispose();
        _stream.Dispose();
        GC.SuppressFinalize(this);
    }

    private byte[] ReadMapBytes(
        byte[] request,
        int requiredLength,
        TimeSpan timeout)
    {
        ThrowIfDisposed();
        Drain();
        Send(request);

        var bytes = new List<byte>(requiredLength);
        var deadline = DateTime.UtcNow + timeout;
        var first = true;
        while (bytes.Count < requiredLength)
        {
            var response = Receive(deadline);
            if (first && IsPaddedEcho(response, request))
            {
                first = false;
                continue;
            }

            first = false;
            bytes.AddRange(response);
        }

        return bytes.Take(requiredLength).ToArray();
    }

    private byte[] SendAndReceive(byte[] payload, TimeSpan timeout)
    {
        ThrowIfDisposed();
        Drain();
        Send(payload);
        return Receive(DateTime.UtcNow + timeout);
    }

    private void WriteChunkedTable(
        byte command,
        byte subtype,
        ushort address,
        byte[] raw,
        TimeSpan timeout)
    {
        var header =
            new byte[]
            {
                command,
                subtype,
                0x04,
                (byte)(address >> 8),
                (byte)address,
                (byte)(raw.Length >> 8),
                (byte)raw.Length,
            };
        SendAndRequireAck(header, command, timeout);

        for (var offset = 0; offset < raw.Length; offset += DataLength)
        {
            var count = Math.Min(DataLength, raw.Length - offset);
            var chunk = new byte[DataLength];
            raw.AsSpan(offset, count).CopyTo(chunk);
            SendAndRequireAck(chunk, command, timeout);
        }
    }

    private void SendAndRequireAck(byte[] payload, byte command, TimeSpan timeout)
    {
        var response = SendAndReceive(payload, timeout);
        if (response.Length < 4
            || response[0] != command
            || response[1] != 0x00
            || response[2] != 0x01
            || response[3] != 0x01)
        {
            throw new InvalidDataException(
                $"Unexpected factory-firmware write acknowledgement: " +
                $"{Convert.ToHexString(response)}");
        }
    }

    private byte[] Receive(DateTime deadline)
    {
        while (true)
        {
            var remaining = deadline - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero || !_receiver.WaitHandle.WaitOne(remaining))
            {
                throw new TimeoutException(
                    "The factory-firmware Keytron did not return a response.");
            }

            while (_receiver.TryRead(_inputBuffer, 0, out var report))
            {
                if (report.ReportID != _inputReportId)
                {
                    continue;
                }

                var length = Math.Clamp(report.Length, 0, _inputBuffer.Length);
                var payloadOffset = _reportsUseId ? 1 : 0;
                if (length <= payloadOffset)
                {
                    continue;
                }

                return _inputBuffer
                    .AsSpan(payloadOffset, length - payloadOffset)
                    .ToArray();
            }
        }
    }

    private void Send(byte[] payload)
    {
        ThrowIfDisposed();
        if (payload.Length > DataLength)
        {
            throw new ArgumentException(
                $"The factory-firmware payload cannot exceed {DataLength} bytes.",
                nameof(payload));
        }

        var report = new byte[_outputReportLength];
        report[0] = (byte)_outputReportId;
        payload.CopyTo(report, 1);
        if (!_outputTransport.TrySetOutputReport(report))
        {
            _stream.Write(report);
        }
    }

    private void Drain()
    {
        while (_receiver.TryRead(_inputBuffer, 0, out _))
        {
        }
    }

    private static byte ClampLightingLevel(byte value, byte maximum) =>
        value > maximum ? maximum : value;

    private static bool IsPaddedEcho(
        ReadOnlySpan<byte> response,
        ReadOnlySpan<byte> request)
    {
        if (response.Length < DataLength || request.Length > DataLength)
        {
            return false;
        }

        for (var index = 0; index < DataLength; index++)
        {
            var expected = index < request.Length ? request[index] : (byte)0;
            if (response[index] != expected)
            {
                return false;
            }
        }

        return true;
    }

    private void ThrowIfDisposed() =>
        ObjectDisposedException.ThrowIf(_disposed, this);
}
