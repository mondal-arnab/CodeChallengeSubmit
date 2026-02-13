using Axpo;
using System.Text;
using Services = ServiceLayer.Util;
using Logger = ServiceLayer.LogManager;
using Microsoft.Extensions.Configuration;

namespace ConsoleInterface
{
    internal class Program
    {
        //private static string _outputFolder = Directory.GetCurrentDirectory();
        //private static int _intervalSeconds = 300; // 5 minutes

        static async Task Main(string[] args)
        {
            string outputFolder = string.Empty;
            int intervalSeconds = default;
            //Console.WriteLine("Hello, World!");
            try
            {
                var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddCommandLine(args)
                .Build();


                // Initialize the static logger (Console = Microsoft, File = Serilog)
                Logger.Initialize("C:\\temp\\logs\\");

                outputFolder = configuration["OutputFolder"];
                int.TryParse(configuration["IntervalSeconds"], out int _intervalSeconds);

                // Parse command line arguments
                if (args.Length > 0)
                    outputFolder = args[0];
                if (args.Length > 1 && int.TryParse(args[1], out int interval))
                    intervalSeconds = interval;

                Console.WriteLine($"PowerPositionReporter started.");
                Console.WriteLine($"Output folder: {outputFolder}");
                Console.WriteLine($"Interval: {intervalSeconds} seconds");
                Console.WriteLine("Press Ctrl+C to stop.\n");

                // Handle Ctrl+C gracefully
                using var cts = new CancellationTokenSource();
                Console.CancelKeyPress += (sender, e) =>
                {
                    Console.WriteLine("\nShutdown requested...");
                    e.Cancel = true;
                    cts.Cancel();
                };

                // Run first extraction immediately
                await Services.RunExtractionAsync(outputFolder, cts.Token);

                // Then loop at the configured interval
                while (!cts.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(_intervalSeconds), cts.Token);
                    }
                    catch { }
                    var isInvokeOk = false; // By default is not ok 
                    do//has to run atleast once and repeat if not received
                    {
                        try
                        {
                            await Services.RunExtractionAsync(outputFolder, cts.Token);
                            Logger.LogDebug("Posted");
                            isInvokeOk = true;
                        }
                        catch
                        {
                            Logger.LogInfo("Retrying on error");
                            isInvokeOk = false;
                        }
                    } while (!isInvokeOk && !cts.IsCancellationRequested);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception encountered - {ex.Message}");
            }
            Console.WriteLine("Application stopped.");

        }

        //private static async Task GenerateFile(CancellationToken cancellationToken)
        //{
        //    ServiceLayer.RunExtractionAsync()
        //}

        //private static async Task RunExtractionAsync(CancellationToken cancellationToken)
        //{
        //    try
        //    {
        //        // 1. Get current local time (Europe/London)
        //        var localNow = Services.GetLondonLocalTime();
        //        Console.WriteLine($"[{localNow:yyyy-MM-dd HH:mm:ss}] Starting extraction...");

        //        // 2. Determine the trade date (today + offset)
        //        DateTime tradeDate = localNow.Date.AddDays(0); // offset 0 = today, can be changed

        //        // 3. Fetch trades using the provided DLL
        //        var service = new PowerService();
        //        var trades = await service.GetTradesAsync(tradeDate);

        //        // 4. Aggregate volumes per period (period 1 = 23:00, ... period 24 = 22:00)
        //        double[] volumes = new double[24];
        //        foreach (var trade in trades)
        //        {
        //            foreach (var period in trade.Periods)
        //            {
        //                if (period.Period >= 1 && period.Period <= 24)
        //                    volumes[period.Period - 1] += period.Volume;
        //            }
        //        }

        //        // 5. Build the CSV content
        //        var lines = new List<string> { "Local Time,Volume" };
        //        for (int i = 0; i < 24; i++)
        //        {
        //            int period = i + 1;
        //            int hour = (period + 22) % 24; // maps period 1 → 23, 2 → 0, ..., 24 → 22
        //            string localTime = $"{hour:D2}:00";
        //            lines.Add($"{localTime},{volumes[i]}");
        //        }

        //        // 6. Create CSV file with local timestamp in filename
        //        string fileName = $"PowerPosition_{localNow:yyyyMMdd}_{localNow:HHmm}.csv";
        //        string filePath = Path.Combine(_outputFolder, fileName);

        //        // Ensure directory exists
        //        Directory.CreateDirectory(_outputFolder);
        //        await File.WriteAllLinesAsync(filePath, lines, cancellationToken);

        //        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] CSV written: {filePath}");
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"[ERROR] {ex.Message}");
        //    }
        //}

        //private static DateTime GetLondonLocalTime()
        //{
        //    try
        //    {
        //        // Linux/OSX: "Europe/London"
        //        var londonZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
        //        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, londonZone);
        //    }
        //    catch (TimeZoneNotFoundException)
        //    {
        //        // Windows fallback
        //        var londonZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
        //        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, londonZone);
        //    }
        //}
    }
}
