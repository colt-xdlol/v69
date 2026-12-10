using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Supercell.Laser.Server;
public static class Logger
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private static readonly object Gate = new();
    private static int initialized;
    public static string LogDirectory => Path.GetFullPath(Environment.GetEnvironmentVariable("BSA_LOG_DIR") ?? "Logs");

    public static void Initialize()
    {
        if (Interlocked.Exchange(ref initialized, 1) != 0)
            return;
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Fatal(args.ExceptionObject as Exception, "Unhandled process exception");
        TaskScheduler.UnobservedTaskException += (_, args) => Error(args.Exception, "Unobserved task exception");
    }

    public static void Info(string message, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => Write("INFO", message, null, member, file, line);
    public static void Warning(string message, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => Write("WARN", message, null, member, file, line);
    public static void Error(Exception exception, string message, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => Write("ERROR", message, exception, member, file, line);
    public static void Fatal(Exception exception, string message, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => Write("FATAL", message, exception, member, file, line);
    private static void Write(string level, string message, Exception exception, string member, string file, int line)
    {
        // Logging failures must never replace the original server exception.
        lock (Gate)
        {
            try
            {
                DateTimeOffset now = DateTimeOffset.UtcNow;
                string entry = $"[{now:yyyy-MM-dd HH:mm:ss.fff 'UTC'}] [{level}] " + $"[thread {Environment.CurrentManagedThreadId}] {Path.GetFileName(file)}:{line} {member}: {message}";
                if (exception != null)
                    entry += Environment.NewLine + exception;
                entry += Environment.NewLine;
                WriteConsole(level, entry);
                try
                {
                    string directory = LogDirectory;
                    Directory.CreateDirectory(directory);
                    string name = "server-" + now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    int part = 0;
                    string path;
                    do
                    {
                        string suffix = part == 0 ? "" : "-" + part.ToString(CultureInfo.InvariantCulture);
                        path = Path.Combine(directory, name + suffix + ".log");
                        part++;
                    }
                    while (File.Exists(path) && new FileInfo(path).Length + Encoding.UTF8.GetByteCount(entry) > MaxFileBytes);
                    using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                    using var writer = new StreamWriter(stream, new UTF8Encoding(false));
                    writer.Write(entry);
                }
                catch (Exception logError)
                {
                    WriteConsole("ERROR", $"[LOGGER] Cannot write log file: {logError.Message}{Environment.NewLine}");
                }
            }
            catch (Exception)
            {
                // stderr may also be unavailable during shutdown or a broken pipe.
            }
        }
    }

    private static void WriteConsole(string level, string entry)
    {
        try
        {
            (level == "INFO" ? Console.Out : Console.Error).Write(entry);
        }
        catch (Exception)
        {
        }
    }
}
