using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Wichtly.Mobile;

internal sealed class WichtlyApiClient : IDisposable
{
    private readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(30)
    };
    private Uri? root;
    private string? token;

    public async Task LoginAsync(string address, string email, string password)
    {
        if (!Uri.TryCreate(address.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var uri) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException("Bitte eine gültige API-Adresse eingeben.");
        var allowed = uri.Scheme == "https";
#if DEBUG
        allowed |= uri.Scheme == "http" && (uri.IsLoopback || uri.Host == "10.0.2.2");
#endif
        if (!allowed) throw new InvalidOperationException("Bitte eine HTTPS-Adresse verwenden.");
        Logout();
        root = uri;
        using var response = await http.PostAsJsonAsync(new Uri(root, "auth/login"), new { email, password });
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Anmeldung fehlgeschlagen (HTTP {(int)response.StatusCode}).");
        token = (await response.Content.ReadFromJsonAsync<LoginResponse>())?.AccessToken
            ?? throw new InvalidOperationException("Die API hat kein Zugriffstoken geliefert.");
    }

    public async Task<T> GetAsync<T>(string path) =>
        (await SendAsync<T>(HttpMethod.Get, path, null))!;

    public async Task<T?> PostAsync<T>(string path, object body) =>
        await SendAsync<T>(HttpMethod.Post, path, body);

    public async Task PutAsync(string path, object body) =>
        await SendAsync<object>(HttpMethod.Put, path, body);

    public async Task DeleteAsync(string path) => await SendAsync<object>(HttpMethod.Delete, path, null);

    private async Task<T?> SendAsync<T>(HttpMethod method, string path, object? body)
    {
        if (root is null || token is null) throw new InvalidOperationException("Bitte erneut anmelden.");
        using var request = new HttpRequestMessage(method, new Uri(root, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            Logout();
            throw new InvalidOperationException("Sitzung abgelaufen. Bitte erneut anmelden.");
        }
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Anfrage fehlgeschlagen (HTTP {(int)response.StatusCode}).");
        return response.StatusCode == HttpStatusCode.NoContent
            ? default : await response.Content.ReadFromJsonAsync<T>();
    }

    public void Logout() => token = null;
    public void Dispose() => http.Dispose();
    private record LoginResponse(string AccessToken);
}

internal record MobileGroup(int Id, string Name, DateOnly? EndDate, decimal? Budget, int MemberCount, bool IsLeader, bool ChatEnabled);
internal record MobileProfile(string Id, string? Email, string? FirstName, string? LastName,
    string? Street, string? PostalCode, string? City, string? Country);
internal record MobileWish(int Id, string Title, string? Link, decimal? Price);
internal record MobileDraw(int GroupId, string GroupName);
internal record MobileDrawDetail(int GroupId, string GroupName, string ReceiverName,
    string? Street, string? PostalCode, string? City, string? Country, List<MobileWish> Wishes, bool ChatEnabled);
internal record MobileChat(Guid Id, int GroupId, string GroupName, DateOnly? RoundDate,
    bool IsGiver, bool CanSend, bool HasUnread);
internal record MobileChatLine(long Id, string Body, DateTime SentAtUtc, bool IsMine);
internal record MobileChatPage(MobileChat Thread, List<MobileChatLine> Messages, bool HasEarlier);
