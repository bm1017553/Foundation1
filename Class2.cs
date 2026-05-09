using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

class Program
{
    // NASA InSight Weather API endpoint
    private const string ApiUrl =
        "https://api.nasa.gov/insight_weather/?api_key=DEMO_KEY&feedtype=json&ver=1.0";

    static async Task Main(string[] args)
    {
        using HttpClient client = new HttpClient();

        try
        {
            // Send GET request
            HttpResponseMessage response = await client.GetAsync(ApiUrl);

            // Throw exception if request failed
            response.EnsureSuccessStatusCode();

            // Read response body as string
            string json = await response.Content.ReadAsStringAsync();

            // Print raw JSON
            Console.WriteLine("Raw JSON Response:");
            Console.WriteLine(json);

            // Optional: Parse JSON
            using JsonDocument doc = JsonDocument.Parse(json);

            Console.WriteLine("\nParsed Data:");

            // Example: Read sol keys if available
            if (doc.RootElement.TryGetProperty("sol_keys", out JsonElement solKeys))
            {
                foreach (JsonElement sol in solKeys.EnumerateArray())
                {
                    string solName = sol.GetString();

                    if (doc.RootElement.TryGetProperty(solName, out JsonElement solData))
                    {
                        Console.WriteLine($"\nSol: {solName}");

                        // Example: Average temperature
                        if (solData.TryGetProperty("AT", out JsonElement at) &&
                            at.TryGetProperty("av", out JsonElement avgTemp))
                        {
                            Console.WriteLine($"Average Temp: {avgTemp} °C");
                        }

                        // Example: Wind speed
                        if (solData.TryGetProperty("HWS", out JsonElement hws) &&
                            hws.TryGetProperty("av", out JsonElement avgWind))
                        {
                            Console.WriteLine($"Average Wind Speed: {avgWind} m/s");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}