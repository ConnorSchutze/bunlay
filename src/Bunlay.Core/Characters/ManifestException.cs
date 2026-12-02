namespace Bunlay.Core.Characters;

/// <summary>Thrown when a character folder fails validation.</summary>
public sealed class ManifestException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    // The message is 1 line with every problem, so a log stores the
    // whole failure as 1 entry. Display code formats Errors itself.
    public ManifestException(string characterDirectory, IReadOnlyList<string> errors)
        : base(
            $"The character at '{characterDirectory}' is not valid: "
            + string.Join(" ", errors))
    {
        Errors = errors;
    }
}
