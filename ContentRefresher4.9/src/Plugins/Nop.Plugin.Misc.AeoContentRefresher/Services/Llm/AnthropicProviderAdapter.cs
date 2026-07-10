using System.Net.Http.Headers;

using System.Text;

using System.Text.Json;



namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;



public class AnthropicProviderAdapter

{

    private readonly HttpClient _httpClient;



    public AnthropicProviderAdapter(IHttpClientFactory httpClientFactory)

    {

        _httpClient = httpClientFactory.CreateClient(AeoContentRefresherDefaults.LlmHttpClientName);

    }



    public async Task<LlmCompletionResult> CompleteAsync(string apiKey, string model, string systemPrompt, string userPrompt,

        CancellationToken cancellationToken)

    {

        var body = new

        {

            model,

            max_tokens = 4096,

            temperature = 0.2,

            system = systemPrompt,

            messages = new[] { new { role = "user", content = userPrompt } }

        };



        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");

        request.Headers.Add("x-api-key", apiKey);

        request.Headers.Add("anthropic-version", "2023-06-01");

        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");



        using var response = await _httpClient.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        return LlmHttpResponseReader.FromAnthropicMessages(json, systemPrompt, userPrompt);

    }

}


