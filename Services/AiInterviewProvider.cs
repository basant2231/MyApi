using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MyApi.Services;

public record AiRubricEvaluationResult(
    string Provider,
    string ModelName,
    string ModelVersion,
    string PromptTemplateVersion,
    double OverallScore,
    string DiagnosticSummary,
    List<(string DimensionCode, double Score, double MaxScore, string Feedback)> Scores,
    string ImprovementSummary,
    List<(string Type, string Title, string Description)> Recommendations);

public interface IAiInterviewProvider
{
    string ProviderName { get; }
    string ModelName { get; }
    string ModelVersion { get; }
    string PromptTemplateVersion { get; }
    List<(string Dimension, string Question)> GenerateQuestions(string? bookTitle, string mode);
    Task<AiRubricEvaluationResult> EvaluateAsync(
        string? bookTitle,
        List<(string Dimension, string Answer)> answers,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Deterministic offline rubric evaluator used when no external LLM API key is configured.
/// Clearly labeled `model_provider = "local_rubric"` so practice scores are never misrepresented
/// as live LLM output or official jury evaluations.
/// </summary>
public sealed class StructuredLocalAiProvider : IAiInterviewProvider
{
    public string ProviderName => "local_rubric";
    public string ModelName => "nrp-rubric-evaluator";
    public string ModelVersion => "1.0";
    public string PromptTemplateVersion => "v1";

    public List<(string Dimension, string Question)> GenerateQuestions(string? bookTitle, string mode)
    {
        var subject = string.IsNullOrWhiteSpace(bookTitle) ? "your chosen book" : $"\"{bookTitle}\"";
        return
        [
            ("intellectual_grasp", $"What central thesis or conflict drives {subject}, and how does the author develop it?"),
            ("eloquence", $"Summarize the lasting value of {subject} in clear, persuasive Arabic or English prose as if addressing a jury."),
            ("critical_reasoning", $"Which argument or turning point in {subject} do you question or critique, and why?"),
            ("textual_evidence", $"Cite a specific chapter, event, or quote from {subject} that supports your interpretation.")
        ];
    }

    public Task<AiRubricEvaluationResult> EvaluateAsync(
        string? bookTitle,
        List<(string Dimension, string Answer)> answers,
        CancellationToken cancellationToken = default)
    {
        var scores = new List<(string DimensionCode, double Score, double MaxScore, string Feedback)>();
        var dims = new[] { "intellectual_grasp", "eloquence", "critical_reasoning", "textual_evidence" };

        foreach (var dim in dims)
        {
            var answer = answers.FirstOrDefault(a => a.Dimension == dim).Answer ?? string.Empty;
            var words = answer.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
            var score = words switch
            {
                0 => 0.0,
                < 10 => 8.0,
                < 25 => 14.0,
                < 50 => 19.0,
                _ => 22.0
            };
            var feedback = words switch
            {
                0 => "No answer submitted yet for this rubric dimension.",
                < 15 => "Brief response — expand your reasoning with concrete examples.",
                < 40 => "Good foundation — add stronger textual grounding and structure.",
                _ => "Well-developed response demonstrating depth and clarity."
            };
            scores.Add((dim, score, 25.0, feedback));
        }

        var total = Math.Round(scores.Sum(s => s.Score), 1);
        var subject = string.IsNullOrWhiteSpace(bookTitle) ? "this reading" : $"\"{bookTitle}\"";
        var recs = scores
            .Where(s => s.Score < 20.0)
            .Select(s => ("exercise", $"Strengthen {s.DimensionCode.Replace('_', ' ')}",
                $"Practice a 60-second structured oral response on {subject} focused on {s.DimensionCode.Replace('_', ' ')}."))
            .ToList();

        if (recs.Count == 0)
            recs.Add(("presentation_tip", "Full-Mock Oral Timing", $"Rehearse all 4 dimensions for {subject} within a 5-minute jury timer."));

        return Task.FromResult(new AiRubricEvaluationResult(
            ProviderName, ModelName, ModelVersion, PromptTemplateVersion,
            total,
            $"Local practice rubric score: {total}/100 across 4 NRP dimensions (configure Ai:Endpoint, Ai:ApiKey, and Ai:Model for live LLM feedback). Isolated from official jury evaluations.",
            scores,
            $"Focus on dimensions scoring below 20/25 before your next mock interview on {subject}.",
            recs));
    }
}

/// <summary>
/// Configurable OpenAI-compatible Chat Completions provider (works with Gemini OpenAI-compat,
/// OpenAI, Groq, Azure OpenAI, or local vLLM/Ollama). Activated automatically when `Ai:Endpoint`,
/// `Ai:ApiKey`, and `Ai:Model` are configured via `dotnet user-secrets` or environment variables.
/// Falls back cleanly to `StructuredLocalAiProvider` if the remote call fails.
/// </summary>
public sealed class OpenAiCompatibleAiProvider : IAiInterviewProvider
{
    private readonly HttpClient _http;
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly StructuredLocalAiProvider _fallback = new();
    private readonly ILogger<OpenAiCompatibleAiProvider> _logger;

    public OpenAiCompatibleAiProvider(
        HttpClient http,
        IConfiguration config,
        ILogger<OpenAiCompatibleAiProvider> logger)
    {
        _http = http;
        _endpoint = config["Ai:Endpoint"]!.TrimEnd('/');
        _apiKey = config["Ai:ApiKey"]!;
        _model = config["Ai:Model"] ?? "gpt-4o-mini";
        ProviderName = config["Ai:Provider"] ?? "openai_compatible";
        _logger = logger;
    }

    public string ProviderName { get; }
    public string ModelName => _model;
    public string ModelVersion => "live";
    public string PromptTemplateVersion => "v1";

    public List<(string Dimension, string Question)> GenerateQuestions(string? bookTitle, string mode)
        => _fallback.GenerateQuestions(bookTitle, mode);

    public async Task<AiRubricEvaluationResult> EvaluateAsync(
        string? bookTitle,
        List<(string Dimension, string Answer)> answers,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var prompt = BuildPrompt(bookTitle, answers);
            var payload = new
            {
                model = _model,
                temperature = 0.2,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = "You are a strict Arabic/English National Reading Project practice evaluator. Return valid JSON only." },
                    new { role = "user", content = prompt }
                }
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{_endpoint}/chat/completions")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            using var resp = await _http.SendAsync(req, cancellationToken);
            resp.EnsureSuccessStatusCode();
            var raw = await resp.Content.ReadAsStringAsync(cancellationToken);

            using var doc = JsonDocument.Parse(raw);
            var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            if (string.IsNullOrWhiteSpace(content))
                throw new InvalidOperationException("Empty LLM completion response.");

            using var evalDoc = JsonDocument.Parse(content);
            var root = evalDoc.RootElement;
            var scores = new List<(string DimensionCode, double Score, double MaxScore, string Feedback)>();
            foreach (var item in root.GetProperty("scores").EnumerateArray())
            {
                var dim = item.GetProperty("dimension").GetString() ?? "intellectual_grasp";
                var score = Math.Clamp(item.GetProperty("score").GetDouble(), 0, 25);
                var feedback = item.GetProperty("feedback").GetString() ?? string.Empty;
                scores.Add((dim, score, 25.0, feedback));
            }
            if (scores.Count == 0)
                throw new InvalidOperationException("LLM JSON omitted rubric scores.");

            var recs = new List<(string Type, string Title, string Description)>();
            if (root.TryGetProperty("recommendations", out var recsEl))
            {
                foreach (var r in recsEl.EnumerateArray())
                {
                    recs.Add((
                        r.TryGetProperty("type", out var t) ? t.GetString() ?? "exercise" : "exercise",
                        r.GetProperty("title").GetString() ?? "Practice Recommendation",
                        r.GetProperty("description").GetString() ?? string.Empty));
                }
            }

            var total = Math.Round(scores.Sum(s => s.Score), 1);
            var summary = root.TryGetProperty("diagnosticSummary", out var ds) ? ds.GetString() ?? string.Empty : string.Empty;
            var improvement = root.TryGetProperty("improvementSummary", out var imp) ? imp.GetString() ?? string.Empty : string.Empty;

            return new AiRubricEvaluationResult(
                ProviderName, _model, ModelVersion, PromptTemplateVersion,
                total, summary, scores, improvement, recs);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Remote AI evaluation failed; falling back to local rubric evaluator.");
            return await _fallback.EvaluateAsync(bookTitle, answers, cancellationToken);
        }
    }

    private static string BuildPrompt(string? bookTitle, List<(string Dimension, string Answer)> answers)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Evaluate these 4 NRP practice answers for the book: {bookTitle ?? "General Reading"}.");
        sb.AppendLine("Score each dimension 0..25 using EXACT codes: intellectual_grasp, eloquence, critical_reasoning, textual_evidence.");
        sb.AppendLine("Respond with JSON matching: {\"diagnosticSummary\":\"...\",\"improvementSummary\":\"...\",\"scores\":[{\"dimension\":\"...\",\"score\":0,\"feedback\":\"...\"}],\"recommendations\":[{\"type\":\"exercise\",\"title\":\"...\",\"description\":\"...\"}]}");
        foreach (var (dim, ans) in answers)
            sb.AppendLine($"- {dim}: {ans}");
        return sb.ToString();
    }
}
