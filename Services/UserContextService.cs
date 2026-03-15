using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace WichtelApp.Services;

public class UserContextService
{
    private readonly AuthenticationStateProvider _authProvider;

    public UserContextService(AuthenticationStateProvider authProvider)
    {
        _authProvider = authProvider;
    }

    public async Task<string?> GetUserIdAsync()
    {
        var authState = await _authProvider.GetAuthenticationStateAsync();

        return authState.User
            .FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    public async Task<bool> IsAdminAsync()
    {
        var authState = await _authProvider.GetAuthenticationStateAsync();

        return authState.User.IsInRole("Admin");
    }
}