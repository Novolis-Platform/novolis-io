namespace Novolis.IO.Mobile.Android;

/// <summary>One <c>df -h</c> mount row.</summary>
/// <param name="Filesystem">Block device / fs.</param>
/// <param name="Size">Size token.</param>
/// <param name="Used">Used token.</param>
/// <param name="Avail">Available token.</param>
/// <param name="UsePercent">Use% token.</param>
/// <param name="MountedOn">Mount path.</param>
public sealed record AndroidStorageMount(
    string Filesystem,
    string Size,
    string Used,
    string Avail,
    string UsePercent,
    string MountedOn);
