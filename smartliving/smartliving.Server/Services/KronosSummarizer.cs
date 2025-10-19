using System.Net.Http.Json;
using System.Text.Json;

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

        // Summarizer pre reconfig
        /*
        var sys = "You write concise, friendly summaries for non-technical users about urban areas based on their scores in various categories. Focus on the most important aspects and keep it engaging.";

        var user = JsonSerializer.Serialize(new
        {
            weights = new
            {
                w.Safety,
                w.Walk,
                w.Environment,
                w.Demographics
            },
            results = top
        });
        
        var req = new
        {
            model = _cfg["hyperion"],
            messages = new[]
            {
                new { role = "system", content = sys },
                new { role = "user", content = $"Summarize the ranked areas:\n{user}" }
            },
            temperature = 0.3,
            max_tokens = 300
        };
        */
        /*
        var prompt = $"Summarize ranked areas for non-technical users.\n" +
                     $"Weights: safety={w.Safety}, walk={w.Walk}, env={w.Environment}, demo={w.Demographics}.\n" +
                     $"Results (top {top.Count()}): {JsonSerializer.Serialize(top)}\n" +
                     $"Write 3-5 clear bullets and one short suggestion.";
        */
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

        //var path = $"/api/chat/{_cfg}";
        var path = $"/api/chat/hermes";
        // Troubleshooting non JSON response from Kronos
        using var resp = await _http.PostAsJsonAsync(path, req, ct);
        var status = (int)resp.StatusCode;

        var mediaType = resp.Content.Headers.ContentType?.MediaType ?? "";

        // If not success, read raw text and return a friendly diagnostic
        if (!resp.IsSuccessStatusCode)
        {
            var text = await resp.Content.ReadAsStringAsync(ct);
            var preview = text.Length > 400 ? text.Substring(0, 400) + "…" : text;
            return $"Summary unavailable (HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}). " +
                   $"Response was {mediaType}. Body preview: {preview}";
        }

        // If content type isn't JSON, just surface the text
        if (!mediaType.Contains("json", StringComparison.OrdinalIgnoreCase))
        {
            var text = await resp.Content.ReadAsStringAsync(ct);
            return text.Length > 600 ? text.Substring(0, 600) + "…" : text;
        }

        // Parse JSON with fallbacks for common schemas
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);

        // OpenAI-style: choices[0].message.content
        if (json.TryGetProperty("choices", out var choices) &&
            choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("message", out var msg) &&
            msg.TryGetProperty("content", out var content) &&
            content.ValueKind == JsonValueKind.String)
        {
            return content.GetString() ?? "Summary unavailable.";
        }

        // Other common shapes
        if (json.TryGetProperty("output", out var output) && output.ValueKind == JsonValueKind.String)
            return output.GetString()!;
        if (json.TryGetProperty("content", out var content2) && content2.ValueKind == JsonValueKind.String)
            return content2.GetString()!;

        // Last resort: return compacted JSON
        return json.ToString();
    }
}


