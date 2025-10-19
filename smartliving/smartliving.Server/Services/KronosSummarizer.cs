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

    public async Task<string> SummarizeAsync(IEnumerable<RankedArea> items, Weights w, CancellationToken ct = default)
    {
        // Selecting top 10 items for summary context
        var top = items.Take(10).Select(i => new
        {
            i.Geoid,
            score = Math.Round(i.Score, 3),
            i.Reasons
        });
        
        var prompt = $@"
            You are summarizing livability rankings for a non-technical user.

            Weights (0–100):
            - Safety: {w.Safety}
            - Walkability: {w.Walk}
            - Environment: {w.Environment}
            - Demographics: {w.Demographics}

            Top results (GEOID, score, reasons):
            {JsonSerializer.Serialize(items.Take(5).Select(i => new { i.Geoid, score = Math.Round(i.Score, 3), i.Reasons }))}

            Return JSON with this exact shape (no extra text):
            {{
            ""bullets"": [""..."",""...""],   // 3–5 helpful bullets, plain language
            ""recommendation"": ""..."",      // 1–2 sentence suggestion
            ""caveats"": [""...""]            // 0–2 short caveats/tradeoffs
            }}
            ";

        var req = new
        {
            prompt,
            temperature = 0.3,
            is_stream = false,
            tool = false,
        };

        var path = $"/api/chat/hermes";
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