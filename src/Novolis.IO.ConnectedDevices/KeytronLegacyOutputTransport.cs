using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Novolis.IO.ConnectedDevices;

/// <summary>
/// Sends factory-firmware output reports the same way keyboardtool does:
/// <c>HidD_SetOutputReport</c> when the vendor profile says SetReport.
/// </summary>
internal sealed class KeytronLegacyOutputTransport : IDisposable
{
    private readonly SafeFileHandle? _handle;
    private bool _disposed;

    public KeytronLegacyOutputTransport(string devicePath)
    {
        if (!OperatingSystem.IsWindows() || string.IsNullOrWhiteSpace(devicePath))
        {
            return;
        }

        var handle = CreateFile(
            devicePath,
            GenericRead | GenericWrite,
            FileShareRead | FileShareWrite,
            IntPtr.Zero,
            OpenExisting,
            0,
            IntPtr.Zero);
        if (!handle.IsInvalid)
        {
            _handle = handle;
        }
        else
        {
            handle.Dispose();
        }
    }

    public bool TrySetOutputReport(byte[] report)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_handle is null || _handle.IsInvalid || _handle.IsClosed)
        {
            return false;
        }

        return HidD_SetOutputReport(_handle, report, report.Length);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _handle?.Dispose();
    }

    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareRead = 0x00000001;
    private const uint FileShareWrite = 0x00000002;
    private const uint OpenExisting = 3;

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool HidD_SetOutputReport(
        SafeFileHandle hidDeviceObject,
        byte[] reportBuffer,
        int reportBufferLength);
}
