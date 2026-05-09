using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace NasaWeatherConsole
{
    public class WeatherRecord
    {
        public string Sol { get; set; } = "N/A";

        // NASA first/last UTC dates
        public DateTime FirstUTC { get; set; }

        public double AvgTemp { get; set; }
        public double AvgWind { get; set; }
        public double Pressure { get; set; }
    }

    class Program
    {
        private const string ApiUrl =
            "https://api.nasa.gov/insight_weather/?api_key=DEMO_KEY&feedtype=json&ver=1.0";

        private static readonly string InteractionLogFile =
            Path.Combine(Environment.CurrentDirectory, "interaction_log.txt");

        private static readonly string ErrorLogFile =
            Path.Combine(Environment.CurrentDirectory, "error_log.txt");

        static async Task Main(string[] args)
        {
            LogInteraction("Application started.");

            Console.Title = "NASA Mars Weather Viewer";

            List<WeatherRecord> weatherTable = await LoadWeatherData();

            if (weatherTable.Count == 0)
            {
                Console.WriteLine("\nNo weather data available.");
                LogError("No weather records loaded.");
                return;
            }

            // Display original table
            DisplayTable(weatherTable);

            // Ask user about filtering
            weatherTable = FilterMenu(weatherTable);

            // Show filtered results
            Console.Clear();
            Console.WriteLine("FILTERED RESULTS:\n");
            DisplayTable(weatherTable);

            // Ask user if they want to add custom row
            AddCustomRow(weatherTable);

            // Final display
            Console.Clear();
            Console.WriteLine("FINAL WEATHER TABLE:\n");
            DisplayTable(weatherTable);

            Console.WriteLine("\nLogs saved locally:");
            Console.WriteLine($"- {InteractionLogFile}");
            Console.WriteLine($"- {ErrorLogFile}");

            LogInteraction("Application closed.");

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        static async Task<List<WeatherRecord>> LoadWeatherData()
        {
            List<WeatherRecord> records = new();

            using HttpClient client = new HttpClient();

            try
            {
                LogInteraction("Connecting to NASA API.");

                HttpResponseMessage response = await client.GetAsync(ApiUrl);

                if (!response.IsSuccessStatusCode)
                {
                    string msg = $"HTTP ERROR: {(int)response.StatusCode} - {response.ReasonPhrase}";
                    Console.WriteLine(msg);
                    LogError(msg);
                    return records;
                }

                string json = await response.Content.ReadAsStringAsync();

                if (string.IsNullOrWhiteSpace(json))
                {
                    string msg = "API returned empty response.";
                    Console.WriteLine(msg);
                    LogError(msg);
                    return records;
                }

                using JsonDocument doc = JsonDocument.Parse(json);

                if (!doc.RootElement.TryGetProperty("sol_keys", out JsonElement solKeys))
                {
                    string msg = "Missing 'sol_keys' in API response.";
                    Console.WriteLine(msg);
                    LogError(msg);
                    return records;
                }

                foreach (JsonElement sol in solKeys.EnumerateArray())
                {
                    string solName = sol.GetString() ?? "Unknown";

                    if (!doc.RootElement.TryGetProperty(solName, out JsonElement solData))
                    {
                        LogError($"Missing weather data for sol {solName}");
                        continue;
                    }

                    WeatherRecord record = new()
                    {
                        Sol = solName,
                        AvgTemp = GetNestedDouble(solData, "AT", "av"),
                        AvgWind = GetNestedDouble(solData, "HWS", "av"),
                        Pressure = GetNestedDouble(solData, "PRE", "av"),
                        FirstUTC = GetDate(solData, "First_UTC")
                    };

                    records.Add(record);
                }

                LogInteraction($"Loaded {records.Count} weather records.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex.Message}");
                LogError(ex.ToString());
            }

            return records;
        }

        static double GetNestedDouble(JsonElement parent, string property1, string property2)
        {
            try
            {
                if (!parent.TryGetProperty(property1, out JsonElement child))
                {
                    LogError($"Missing field '{property1}'");
                    return 0;
                }

                if (!child.TryGetProperty(property2, out JsonElement value))
                {
                    LogError($"Missing field '{property1}.{property2}'");
                    return 0;
                }

                if (value.ValueKind == JsonValueKind.Null)
                {
                    LogError($"Null value in '{property1}.{property2}'");
                    return 0;
                }

                return value.GetDouble();
            }
            catch (Exception ex)
            {
                LogError($"Invalid numeric value in '{property1}.{property2}': {ex.Message}");
                return 0;
            }
        }

        static DateTime GetDate(JsonElement parent, string propertyName)
        {
            try
            {
                if (parent.TryGetProperty(propertyName, out JsonElement value))
                {
                    return DateTime.Parse(value.GetString() ?? "");
                }
            }
            catch (Exception ex)
            {
                LogError($"Date parsing error: {ex.Message}");
            }

            return DateTime.MinValue;
        }

        static List<WeatherRecord> FilterMenu(List<WeatherRecord> records)
        {
            Console.WriteLine("\nWould you like to filter the weather table?");
            Console.WriteLine("1 - Date Range");
            Console.WriteLine("2 - Temperature");
            Console.WriteLine("3 - Wind Speed");
            Console.WriteLine("4 - No Filter");

            Console.Write("\nSelect option: ");

            string? option = Console.ReadLine();

            LogInteraction($"User selected filter option: {option}");

            switch (option)
            {
                case "1":
                    return FilterByDate(records);

                case "2":
                    return FilterByTemperature(records);

                case "3":
                    return FilterByWind(records);

                default:
                    LogInteraction("No filter applied.");
                    return records;
            }
        }

        static List<WeatherRecord> FilterByDate(List<WeatherRecord> records)
        {
            Console.Write("\nEnter start date (yyyy-MM-dd): ");
            string? startInput = Console.ReadLine();

            Console.Write("Enter end date (yyyy-MM-dd): ");
            string? endInput = Console.ReadLine();

            if (!DateTime.TryParse(startInput, out DateTime startDate) ||
                !DateTime.TryParse(endInput, out DateTime endDate))
            {
                Console.WriteLine("Invalid date input.");
                LogError("Invalid date filter input.");
                return records;
            }

            LogInteraction($"Date filter applied: {startDate:d} to {endDate:d}");

            return records
                .Where(r => r.FirstUTC >= startDate && r.FirstUTC <= endDate)
                .ToList();
        }

        static List<WeatherRecord> FilterByTemperature(List<WeatherRecord> records)
        {
            double min = GetValidDouble("Minimum Temperature");
            double max = GetValidDouble("Maximum Temperature");

            LogInteraction($"Temperature filter applied: {min} to {max}");

            return records
                .Where(r => r.AvgTemp >= min && r.AvgTemp <= max)
                .ToList();
        }

        static List<WeatherRecord> FilterByWind(List<WeatherRecord> records)
        {
            double min = GetValidDouble("Minimum Wind Speed");
            double max = GetValidDouble("Maximum Wind Speed");

            LogInteraction($"Wind filter applied: {min} to {max}");

            return records
                .Where(r => r.AvgWind >= min && r.AvgWind <= max)
                .ToList();
        }

        static void AddCustomRow(List<WeatherRecord> records)
        {
            Console.WriteLine("\nWould you like to add a custom weather row? (Y/N)");

            string? response = Console.ReadLine();

            LogInteraction($"Add custom row response: {response}");

            if (response?.Trim().ToUpper() != "Y")
                return;

            string sol = GetRequiredString("Sol Number");

            double temp = GetValidDouble("Average Temperature");
            double wind = GetValidDouble("Average Wind Speed");
            double pressure = GetValidDouble("Pressure");

            records.Add(new WeatherRecord
            {
                Sol = sol,
                AvgTemp = temp,
                AvgWind = wind,
                Pressure = pressure,
                FirstUTC = DateTime.Now
            });

            LogInteraction("Custom weather row added.");
        }

        static string GetRequiredString(string fieldName)
        {
            while (true)
            {
                Console.Write($"{fieldName}: ");

                string? input = Console.ReadLine();

                if (!string.IsNullOrWhiteSpace(input))
                    return input.Trim();

                string msg = $"{fieldName} cannot be empty.";
                Console.WriteLine(msg);
                LogError(msg);
            }
        }

        static double GetValidDouble(string fieldName)
        {
            while (true)
            {
                Console.Write($"{fieldName}: ");

                string? input = Console.ReadLine();

                if (double.TryParse(input, out double value))
                    return value;

                string msg = $"Invalid number entered for {fieldName}.";
                Console.WriteLine(msg);
                LogError(msg);
            }
        }

        static void DisplayTable(List<WeatherRecord> records)
        {
            Console.WriteLine("==================================================================================================");
            Console.WriteLine("                               NASA MARS WEATHER REPORT");
            Console.WriteLine("==================================================================================================");

            Console.WriteLine(
                $"| {"SOL",-8} | {"DATE",-12} | {"AVG TEMP",-15} | {"WIND",-12} | {"PRESSURE",-12} |");

            Console.WriteLine(new string('-', 98));

            foreach (var record in records)
            {
                Console.WriteLine(
                    $"| {record.Sol,-8} " +
                    $"| {record.FirstUTC:yyyy-MM-dd,-12} " +
                    $"| {record.AvgTemp,-15:F2} " +
                    $"| {record.AvgWind,-12:F2} " +
                    $"| {record.Pressure,-12:F2} |");
            }

            Console.WriteLine("==================================================================================================");
        }

        static void LogInteraction(string message)
        {
            WriteLog(InteractionLogFile, "INFO", message);
        }

        static void LogError(string message)
        {
            WriteLog(ErrorLogFile, "ERROR", message);
        }

        static void WriteLog(string filePath, string type, string message)
        {
            try
            {
                string log =
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{type}] {message}{Environment.NewLine}";

                File.AppendAllText(filePath, log, Encoding.UTF8);
            }
            catch
            {
                // Prevent logging failures from crashing app
            }
        }
    }
}