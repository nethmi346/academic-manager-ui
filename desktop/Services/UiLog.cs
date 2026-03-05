namespace AcademicManager.Desktop.Services;

public static class UiLog
{
    private static readonly object Sync = new();

    public static void Error(string source, string message)
    {
        WriteLine(source, message, includeExceptionChannel: true);
    }

    public static void Error(string source, string message, Exception ex)
    {
        WriteLine(source, message, includeExceptionChannel: true);

        lock (Sync)
        {
            Console.Error.WriteLine(ex.ToString());
        }
    }

    private static void WriteLine(string source, string message, bool includeExceptionChannel)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [UI] [{source}] {message}";

        lock (Sync)
        {
            if (includeExceptionChannel)
            {
                Console.Error.WriteLine(line);
            }
            else
            {
                Console.WriteLine(line);
            }
        }
    }
}
