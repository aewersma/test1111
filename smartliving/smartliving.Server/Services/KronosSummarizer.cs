using System.Net.Http.Json;
using System.Text.Json;
using smartliving.Models; // Added this line

// KronosSummarizer: communicates with KronosLabs to generate summaries of calculated area scores
public class KronosSummarizer
{
    private readonly HttpClient _http;
    private readonly IConfiguration _cfg;

    public KronosSummarizer(HttpClient http, IConfiguration cfg)
    {
        _http = http;
        _cfg = cfg;
    }

    // Load GEOIDs to names of places from CSV
    private Dictionary<string, string> LoadGeoMappings()
    {
        var path = Path.Combine(Directory.GetCurrentDirectory(), "geo.csv");
        var lines = File.ReadAllLines(path).Skip(1);
        return lines.Select(line => line.Split(','))
                   .ToDictionary(
                       parts => parts[0], // geoid
                       parts => $"{parts[1]}, {parts[2]}, {parts[5]}" // place_name, city, state_abbv
                   );
    }

    // Summarize ranked areas using KronosLabs AI API
    public async Task<string> SummarizeAsync(IEnumerable<RankedArea> items, Weights w, CancellationToken ct = default)
    {
        var geoMappings = LoadGeoMappings();
        
        // Selecting top 10 items for summary context with place names
        var top = items.Take(10).Select(i => new
        {
            i.Geoid,
            location = geoMappings.GetValueOrDefault(i.Geoid, "Unknown Location"),
            score = Math.Round(i.Score, 3),
            i.Reasons
        });

        var prompt = $@"
            You are interpreting the results of a livability ranking for a user. 
            Use the weights and top results to generate a concise summary and suggestion for where the user may want to live.
            Each result includes the location name in the format 'neighborhood/area, city, state'.

            Weights (importance out of 100):
            - Safety: {w.Safety}
            - Walkability: {w.Walk}
            - Environment: {w.Environment}
            - Demographics: {w.Demographics}

            Top Ranked Locations:
            {JsonSerializer.Serialize(top, new JsonSerializerOptions { WriteIndented = true })}

            Provide a natural summary focused on the actual locations (using their full names) and their key benefits.
            Do not mention specific scores or numbers in your summary, just focus on plain language descriptions of the areas and their strengths.";

        var req = new
        {
            prompt,
            temperature = 0.3,
            is_stream = false,
            tool = false,
        };

        var path = $"/api/chat/hyperion";
        // Troubleshooting non JSON response from Kronos
        using var resp = await _http.PostAsJsonAsync(path, req, ct);
        var status = (int)resp.StatusCode;

        var mediaType = resp.Content.Headers.ContentType?.MediaType ?? "";

        if (!resp.IsSuccessStatusCode)
        {
            var text = await resp.Content.ReadAsStringAsync(ct);
            var preview = text.Length > 400 ? text.Substring(0, 400) + "…" : text;
            return $"Summary unavailable (HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}). " +
                   $"Response was {mediaType}. Body preview: {preview}";
        }

        if (!mediaType.Contains("json", StringComparison.OrdinalIgnoreCase))
        {
            var text = await resp.Content.ReadAsStringAsync(ct);
            return text.Length > 600 ? text.Substring(0, 600) + "…" : text;
        }

        // Parsing JSON response
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);

        if (json.TryGetProperty("choices", out var choices) &&
            choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("message", out var msg) &&
            msg.TryGetProperty("content", out var content) &&
            content.ValueKind == JsonValueKind.String)
        {
            return content.GetString() ?? "Summary unavailable.";
        }


        if (json.TryGetProperty("output", out var output) && output.ValueKind == JsonValueKind.String)
            return output.GetString()!;
        if (json.TryGetProperty("content", out var content2) && content2.ValueKind == JsonValueKind.String)
            return content2.GetString()!;

        return json.ToString();
    }
}