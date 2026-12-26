using System.Net.Http.Json;
namespace DigitalQueue.ConsoleClient;

public sealed class DigitalQueueApiClient(HttpClient http, CancellationToken ct)
{
    public void Logout() => http.DefaultRequestHeaders.Authorization = null;
    public async Task<string> Login(Credentials credentials)
    {
        var session = await Send<Session>("POST", "auth/login", credentials);
        http.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        return session.Role;
    }
    public async Task<Availability> Check(long id, DateOnly date) => await Send<Availability>("GET", $"services/{id}/availability?date={date:yyyy-MM-dd}");
    public async Task Show(string path, string method = "GET", object? body = null)
    {
        var data = await Send<JsonElement>(method, path, body);
        Console.WriteLine(JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }
    private async Task<T> Send<T>(string method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (body != null)
            request.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
            var message = error.TryGetProperty("title", out var title) ? title.GetString() : response.ReasonPhrase;
            if (error.TryGetProperty("errors", out var details))
                message += " " + details;
            throw new HttpRequestException(message, null, response.StatusCode);
        }
        return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException();
    }
}
