namespace StudioBench.Contracts;

/// <summary>
/// Local diagnostic logger persisting runtime warnings and errors to <c>app.log</c>.
/// </summary>
public interface IAppLogger
{
    void LogInfo(string message);

    void LogWarning(string message);

    void LogError(string message, Exception? exception = null);
}
