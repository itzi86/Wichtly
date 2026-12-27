using System.Net.Http.Headers;
using System.Net.Mail;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

namespace WichtelApp.Services;

public sealed class InvitationEmailService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    IHttpClientFactory clients,
    ILogger<InvitationEmailService> logger)
{
    public async Task<(bool Success, string Message)> SendAsync(
        int groupId, string userId, string recipient, string currentBaseUri)
    {
        recipient = recipient.Trim();
        if (recipient.Contains('\r') || recipient.Contains('\n') ||
            !MailAddress.TryCreate(recipient, out var address) ||
            !string.Equals(address.Address, recipient, StringComparison.OrdinalIgnoreCase))
            return (false, "Bitte gib eine gültige E-Mail-Adresse ein.");

        await using var db = await dbFactory.CreateDbContextAsync();
        var group = await db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.GroupId == groupId);
        if (group is null || group.CreatedByUserId != userId)
            return (false, "Nur die Gruppenleitung kann Einladungen versenden.");

        var sender = configuration["InvitationEmail:Sender"] ?? "wichtly067@gmail.com";
        var clientId = configuration["InvitationEmail:ClientId"];
        var clientSecret = configuration["InvitationEmail:ClientSecret"];
        var refreshToken = configuration["InvitationEmail:RefreshToken"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret) ||
            string.IsNullOrWhiteSpace(refreshToken) || sender.Contains('\r') || sender.Contains('\n') ||
            !MailAddress.TryCreate(sender, out var senderAddress) || senderAddress.Address != sender)
            return (false, "Der Gmail-Versand ist noch nicht eingerichtet.");

        var baseUrl = configuration["InvitationEmail:PublicBaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
            baseUrl = environment.IsDevelopment() ? currentBaseUri : "https://wichtly.onrender.com/";
        if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var root) ||
            (root.Scheme != Uri.UriSchemeHttps && !(environment.IsDevelopment() && root.IsLoopback)))
            return (false, "Die öffentliche Adresse für Einladungen ist nicht korrekt eingerichtet.");

        var link = new Uri(root, "join/" + Uri.EscapeDataString(group.InviteCode)).AbsoluteUri;
        var body = $"Hallo!\n\nDu bist zur Wichtelrunde „{group.Name}“ eingeladen. " +
                   $"Öffne diesen Link und melde dich an oder registriere dich:\n\n{link}\n\nViel Freude beim Wichteln!\nWichtly";
        var mime = $"From: Wichtly <{senderAddress.Address}>\r\n" +
                   $"To: {address.Address}\r\n" +
                   "Subject: Einladung zur Wichtelrunde\r\n" +
                   "MIME-Version: 1.0\r\nContent-Type: text/plain; charset=utf-8\r\n" +
                   "Content-Transfer-Encoding: base64\r\n\r\n" +
                   Convert.ToBase64String(Encoding.UTF8.GetBytes(body), Base64FormattingOptions.InsertLineBreaks);
        var raw = Convert.ToBase64String(Encoding.UTF8.GetBytes(mime))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        try
        {
            var http = clients.CreateClient("Gmail");
            using var tokenResponse = await http.PostAsync("https://oauth2.googleapis.com/token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = clientId,
                    ["client_secret"] = clientSecret,
                    ["refresh_token"] = refreshToken,
                    ["grant_type"] = "refresh_token"
                }));
            if (!tokenResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Gmail token request failed with status {Status}.", tokenResponse.StatusCode);
                return (false, "Die Google-Freigabe konnte nicht erneuert werden.");
            }
            using var tokenJson = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());
            if (!tokenJson.RootElement.TryGetProperty("access_token", out var token) ||
                string.IsNullOrWhiteSpace(token.GetString()))
                return (false, "Google hat keinen Zugriffstoken zurückgegeben.");

            using var request = new HttpRequestMessage(HttpMethod.Post,
                "https://gmail.googleapis.com/gmail/v1/users/me/messages/send");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.GetString());
            request.Content = JsonContent.Create(new { raw });
            using var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Gmail send failed with status {Status}.", response.StatusCode);
                return (false, "Die Einladung konnte über Gmail nicht verschickt werden.");
            }
            return (true, "Die Einladung wurde per E-Mail verschickt.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning("Gmail request failed ({ErrorType}).", ex.GetType().Name);
            return (false, "Gmail ist gerade nicht erreichbar. Bitte versuche es später erneut.");
        }
    }
}
