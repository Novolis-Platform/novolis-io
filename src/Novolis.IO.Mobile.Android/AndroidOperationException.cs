namespace Novolis.IO.Mobile.Android;

/// <summary>Exception carrying a stable Android failure category.</summary>
public sealed class AndroidOperationException : InvalidOperationException
{
    /// <summary>Creates an exception for <paramref name="failure"/>.</summary>
    public AndroidOperationException(AndroidFailure failure)
        : base(failure?.Message, failure?.Exception)
    {
        Failure = failure ?? throw new ArgumentNullException(nameof(failure));
    }

    /// <summary>Structured failure represented by this exception.</summary>
    public AndroidFailure Failure { get; }
}
