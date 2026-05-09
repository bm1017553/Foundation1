using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace NasaWeatherConsole
{
    public class WeatherRecord
    {
        public string Sol { get; set; } = "N/A";
        public double AvgTemp { get; set; }
        public double AvgWind { get; set; }
        public double Pressure { get; set; }
    }

    class Program
    {
        private const string ApiUrl =
            "https://api.nasa.gov/insight_weather/?api_key=DEMO_KEY&feedtype=json&ver=1.0";

        static async Task Main(string[] args)
        {
            Console.Title = "NASA Mars Weather Viewer";

            List<WeatherRecord> weatherTable = await LoadWeatherData();

            if (weatherTable.Count == 0)
            {
                Console.WriteLine("\nNo weather data available.");
                return;
            }

            // Show existing NASA data first
            DisplayTable(weatherTable);

            // Ask user if they want to add a custom row
            AddCustomRow(weatherTable);

            // Redisplay updated table
            Console.Clear();
            DisplayTable(weatherTable);

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        static async Task<List<WeatherRecord>> LoadWeatherData()
        {
            List<WeatherRecord> records = new();

            using HttpClient client = new HttpClient();

            try
            {
                Console.WriteLine("Connecting to NASA API...\n");

                HttpResponseMessage response = await client.GetAsync(ApiUrl);

                // Handle HTTP errors
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"HTTP ERROR: {(int)response.StatusCode} - {response.ReasonPhrase}");
                    return records;
                }

                string json = await response.Content.ReadAsStringAsync();

                // Handle empty response
                if (string.IsNullOrWhiteSpace(json))
                {
                    Console.WriteLine("ERROR: API returned empty response.");
                    return records;
                }

                using JsonDocument doc = JsonDocument.Parse(json);

                // Validate JSON structure
                if (!doc.RootElement.TryGetProperty("sol_keys", out JsonElement solKeys))
                {
                    Console.WriteLine("ERROR: Missing 'sol_keys' in API response.");
                    return records;
                }

                foreach (JsonElement sol in solKeys.EnumerateArray())
                {
                    string solName = sol.GetString() ?? "Unknown";

                    // Skip invalid sol names
                    if (string.IsNullOrWhiteSpace(solName))
                    {
                        Console.WriteLine("WARNING: Empty sol value detected.");
                        continue;
                    }

                    if (!doc.RootElement.TryGetProperty(solName, out JsonElement solData))
                    {
                        Console.WriteLine($"WARNING: Missing weather data for sol {solName}");
                        continue;
                    }

                    WeatherRecord record = new()
                    {
                        Sol = solName,
                        AvgTemp = GetNestedDouble(solData, "AT", "av"),
                        AvgWind = GetNestedDouble(solData, "HWS", "av"),
                        Pressure = GetNestedDouble(solData, "PRE", "av")
                    };

                    records.Add(record);
                }
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"NETWORK ERROR: {ex.Message}");
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"JSON PARSE ERROR: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                Console.WriteLine("ERROR: Request timed out.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UNEXPECTED ERROR: {ex.Message}");
            }

            return records;
        }

        // Safely gets nested numeric JSON values
        static double GetNestedDouble(JsonElement parent, string property1, string property2)
        {
            try
            {
                if (!parent.TryGetProperty(property1, out JsonElement child))
                {
                    Console.WriteLine($"WARNING: Missing field '{property1}'");
                    return 0;
                }

                if (!child.TryGetProperty(property2, out JsonElement value))
                {
                    Console.WriteLine($"WARNING: Missing field '{property1}.{property2}'");
                    return 0;
                }

                if (value.ValueKind == JsonValueKind.Null)
                {
                    Console.WriteLine($"WARNING: Null value found in '{property1}.{property2}'");
                    return 0;
                }

                return value.GetDouble();
            }
            catch
            {
                Console.WriteLine($"WARNING: Invalid numeric value in '{property1}.{property2}'");
                return 0;
            }
        }

        static void AddCustomRow(List<WeatherRecord> records)
        {
            Console.WriteLine("\nWould you like to add a custom weather row? (Y/N)");
            string? response = Console.ReadLine();

            if (response == null || response.Trim().ToUpper() != "Y")
                return;

            Console.WriteLine("\nEnter custom weather data:");

            string sol = GetRequiredString("Sol Number");

            double temp = GetValidDouble("Average Temperature");
            double wind = GetValidDouble("Average Wind Speed");
            double pressure = GetValidDouble("Pressure");

            WeatherRecord customRecord = new()
            {
                Sol = sol,
                AvgTemp = temp,
                AvgWind = wind,
                Pressure = pressure
            };

            records.Add(customRecord);

            Console.WriteLine("\nCustom row added successfully.");
        }

        static string GetRequiredString(string fieldName)
        {
            while (true)
            {
                Console.Write($"{fieldName}: ");
                string? input = Console.ReadLine();

                if (!string.IsNullOrWhiteSpace(input))
                    return input.Trim();

                Console.WriteLine($"ERROR: {fieldName} cannot be empty.");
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

                Console.WriteLine($"ERROR: Invalid number for {fieldName}.");
            }
        }

        static void DisplayTable(List<WeatherRecord> records)
        {
            Console.WriteLine("================================================================================");
            Console.WriteLine("                         NASA MARS WEATHER REPORT");
            Console.WriteLine("================================================================================");

            Console.WriteLine(
                $"| {"SOL",-10} | {"AVG TEMP (°C)",-18} | {"WIND (m/s)",-15} | {"PRESSURE",-15} |");

            Console.WriteLine(new string('-', 82));

            foreach (var record in records)
            {
                Console.WriteLine(
                    $"| {record.Sol,-10} " +
                    $"| {record.AvgTemp,-18:F2} " +
                    $"| {record.AvgWind,-15:F2} " +
                    $"| {record.Pressure,-15:F2} |");
            }

            Console.WriteLine("================================================================================");
        }
    }
}