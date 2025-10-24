namespace affinity_daemon;

public enum LogLevel
{
    Silent = 0,
    Error = 1,
    Warning = 2,
    Info = 3,
    Debug = 4
}

public static class Logger
{
    public static LogLevel CurrentLevel { get; set; } = LogLevel.Info;

    public static void Debug(string message)
    {
        if (CurrentLevel >= LogLevel.Debug)
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine($"[DEBUG] {message}");
            Console.ResetColor();
        }
    }

    public static void Info(string message)
    {
        if (CurrentLevel >= LogLevel.Info)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"[INFO] {message}");
            Console.ResetColor();
        }
    }

    public static void Warning(string message)
    {
        if (CurrentLevel >= LogLevel.Warning)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"[WARN] {message}");
            Console.ResetColor();
        }
    }

    public static void Error(string message)
    {
        if (CurrentLevel >= LogLevel.Error)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[ERROR] {message}");
            Console.ResetColor();
        }
    }

    public static void Success(string message)
    {
        if (CurrentLevel >= LogLevel.Info)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[SUCCESS] {message}");
            Console.ResetColor();
        }
    }
}
