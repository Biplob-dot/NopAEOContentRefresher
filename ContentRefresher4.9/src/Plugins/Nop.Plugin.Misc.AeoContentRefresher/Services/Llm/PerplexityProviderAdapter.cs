using System.Net.Http.Headers;

using System.Text;

using System.Text.Json;



namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;



public class PerplexityProviderAdapter

{

    private readonly HttpClient _httpClient;



    public PerplexityProviderAdapter(IHttpClientFactory httpClientFactory)

    {

        _httpClient = httpClientFactory.CreateClient(AeoContentRefresherDefaults.LlmHttpClientName);

    }



    public async Task<LlmCompletionResult> CompleteAsync(string apiKey, string model, string systemPrompt, string userPrompt,

        CancellationToken cancellationToken)

    {

        var body = new

        {

            model,

            temperature = 0.2,

            response_format = new { type = "json_object" },

            messages = new[]

            {

                new { role = "system", content = systemPrompt },

                new { role = "user", content = userPrompt }

            }

        };



        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.perplexity.ai/chat/completions");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");



        using var response = await _httpClient.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        return LlmHttpResponseReader.FromOpenAiStyleChatCompletion(json, systemPrompt, userPrompt);

    }

}


