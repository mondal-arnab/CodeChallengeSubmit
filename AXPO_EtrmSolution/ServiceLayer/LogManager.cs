using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Serilog;

namespace ServiceLayer
{
    public class LogManager
    {
        private static Microsoft.Extensions.Logging.ILogger _logger = null!;
        private static ILoggerFactory _loggerFactory = null!;


        /// <summary>
        /// Call once at startup.
        /// Console = Microsoft.Extensions.Logging.Console
        /// File    = Serilog.Sinks.File (daily rolling, auto cleanup)
        /// </summary>
        public static void Initialize(string? logDirectory = null)
        {
            // ---- 1. Configure SERILOG for FILE ONLY ----
            if (string.IsNullOrEmpty(logDirectory))
                logDirectory = Path.Combine(Directory.GetCurrentDirectory(), "logs");

            Directory.CreateDirectory(logDirectory);
            string logFilePath = Path.Combine(logDirectory, "PowerPositionReporter_.log");

            var serilogLogger = new Serilog.LoggerConfiguration()
                .WriteTo.File(logFilePath,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
                //path: logFilePath,
                //rollingInterval: RollingFileLoggerConfigurationExtensions.RollingFile.Day,      // New file daily
                //outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}",
                //retainedFileCountLimit: 7)                // Auto-delete logs older than 7 days
                .CreateLogger();

            _loggerFactory = LoggerFactory.Create(builder =>
            {
                // Console = Microsoft's built-in console logger (colored, single line)
                builder.AddSimpleConsole(options =>
                {
                    options.IncludeScopes = false;
                    options.SingleLine = true;
                    options.TimestampFormat = "HH:mm:ss ";
                    options.ColorBehavior = LoggerColorBehavior.Enabled;
                });

                // File = Serilog (only writes to file, not to console)
                builder.AddSerilog(serilogLogger, dispose: true);
                builder.SetMinimumLevel(LogLevel.Trace); // Change to Information in production
            });

            _logger = _loggerFactory.CreateLogger("PowerPositionReporter");
        }


        /// <summary>
        /// Call once at application start to configure the logger.
        /// </summary>
        /// 
        public static void Initialize()
        {
            _loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.AddSimpleConsole(options =>
                {
                    options.IncludeScopes = false;
                    options.SingleLine = true;
                    options.TimestampFormat = "HH:mm:ss ";
                });
                builder.SetMinimumLevel(LogLevel.Trace); // Change to Information in production
            });

            _logger = _loggerFactory.CreateLogger("PowerPositionReporter");
        }

        public static void LogInfo(string message)
        {
            _logger?.LogInformation(message);
        }

        public static void LogError(Exception ex, string message)
        {
            _logger?.LogError(ex, message);
        }

        public static void LogDebug(string message)
        {
            _logger?.LogDebug(message);
        }

        public static void Shutdown()
        {
            _loggerFactory?.Dispose();
        }
    }
}
