using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DoAnLapTrinhWeb.Services
{
    internal sealed class GeminiService
    {
        private const string Endpoint = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";
        private const int MaxToolRounds = 4;
        private const int MaxToolCalls = 10;
        internal static readonly GeminiService Default = new GeminiService(new HttpClient());
        private readonly HttpClient client;

        internal GeminiService(HttpClient client) => this.client = client;

        internal async Task<string> ReplyAsync(string apiKey, string instruction, JArray history, JArray tools,
            Func<string, JObject, JObject> runTool)
        {
            var contents = (JArray)history.DeepClone();
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45)))
            {
                try
                {
                    var callCount = 0;
                    for (var round = 0; round <= MaxToolRounds; round++)
                    {
                        var atLimit = round == MaxToolRounds || callCount >= MaxToolCalls;
                        var payload = new JObject
                        {
                            ["system_instruction"] = new JObject { ["parts"] = new JArray(new JObject { ["text"] = instruction }) },
                            ["contents"] = contents.DeepClone(),
                            ["tools"] = tools.DeepClone(),
                            ["tool_config"] = new JObject
                            {
                                ["function_calling_config"] = new JObject { ["mode"] = atLimit ? "NONE" : "AUTO" }
                            }
                        };

                        var model = await GenerateAsync(apiKey, payload, timeout.Token);
                        if (!(model?["parts"] is JArray parts)) return null;
                        var calls = parts.Select(part => part["functionCall"]).OfType<JObject>().ToList();
                        if (calls.Count == 0)
                        {
                            var text = string.Join("\n", parts.Where(part => (bool?)part["thought"] != true)
                                .Select(part => (string)part["text"]).Where(part => !string.IsNullOrWhiteSpace(part)));
                            return string.IsNullOrWhiteSpace(text) ? null : text;
                        }
                        if (atLimit || callCount + calls.Count > MaxToolCalls) return null;

                        callCount += calls.Count;
                        var responses = new JArray();
                        foreach (var call in calls)
                        {
                            timeout.Token.ThrowIfCancellationRequested();
                            var name = (string)call["name"];
                            if (string.IsNullOrWhiteSpace(name)) return null;
                            var result = runTool(name, call["args"] as JObject ?? new JObject());
                            var response = new JObject { ["name"] = name, ["response"] = result };
                            if (call["id"]?.Type == JTokenType.String) response["id"] = call["id"].DeepClone();
                            responses.Add(new JObject { ["functionResponse"] = response });
                        }

                        // Replay all model parts verbatim, including Gemini's thought signatures.
                        contents.Add(model.DeepClone());
                        contents.Add(new JObject { ["role"] = "user", ["parts"] = responses });
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException || ex is JsonException)
                {
                    Trace.TraceWarning("Gemini chat could not be completed ({0}).", ex.GetType().Name);
                }
            }
            return null;
        }

        private async Task<JObject> GenerateAsync(string apiKey, JObject payload, CancellationToken cancellationToken)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Post, Endpoint))
            {
                request.Headers.Add("x-goog-api-key", apiKey);
                request.Content = new StringContent(payload.ToString(Formatting.None), Encoding.UTF8, "application/json");
                using (var response = await client.SendAsync(request, cancellationToken))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        Trace.TraceWarning("Gemini chat returned HTTP {0}.", (int)response.StatusCode);
                        return null;
                    }
                    var json = JObject.Parse(await response.Content.ReadAsStringAsync());
                    return (json["candidates"] as JArray)?.FirstOrDefault()?["content"] as JObject;
                }
            }
        }
    }
}
