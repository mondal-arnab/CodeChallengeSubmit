using Axpo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServiceLayer
{
    public class Util
    {
        public static DateTime GetLondonLocalTime()
        {
            try
            {
                var londonZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, londonZone);
            }
            catch (TimeZoneNotFoundException)
            {
                var londonZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, londonZone);
            }
        }


        public static async Task RunExtractionAsync(string _outputFolder, CancellationToken cancellationToken)
        {
            try
            {
                var localNow = GetLondonLocalTime();
                Console.WriteLine($"[{localNow:yyyy-MM-dd HH:mm:ss}] Starting extraction...");

                DateTime tradeDate = localNow.Date.AddDays(0);

                var service = new PowerService();
                var trades = await service.GetTradesAsync(tradeDate);

                double[] volumes = new double[24];
                foreach (var trade in trades)
                {
                    foreach (var period in trade.Periods)
                    {
                        if (period.Period >= 1 && period.Period <= 24)
                            volumes[period.Period - 1] += period.Volume;
                    }
                }

                //Build the CSV content
                var lines = new List<string> { "Local Time,Volume" };
                for (int i = 0; i < 24; i++)
                {
                    int period = i + 1;
                    int hour = (period + 22) % 24; 
                    string localTime = $"{hour:D2}:00";
                    lines.Add($"{localTime},{volumes[i]}");
                }

                //lines.ForEach(x => Console.WriteLine(x));

                string fileName = $"PowerPosition_{localNow:yyyyMMdd}_{localNow:HHmm}.csv";
                string filePath = Path.Combine(_outputFolder, fileName);

                // Ensure directory exists
                Directory.CreateDirectory(_outputFolder);
                await File.WriteAllLinesAsync(filePath, lines, cancellationToken);

                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] CSV written: {filePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {ex.Message}");
                throw;
            }
        }
    }
}
