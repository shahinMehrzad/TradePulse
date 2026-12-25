using System.Security.Claims;
using System.Text.Encodings.Web;
using Application.Bots;
using Domain.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace WebApi.Authentication;

/// <summary>
/// Signs a bot in by the key in <c>X-Api-Key</c>. Its own scheme and policy: a key opens the bot endpoints and nothing else (the other
/// policies look only at access tokens), and an access token does not open the bot endpoints. A revoked key stops working at once.
/// </summary>
public sealed class BotKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IBotRepository repository)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "BotKey";
    public const string Policy = "Bot";
    public const string Header = "X-Api-Key";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var key = Request.Headers[Header].ToString();
        if (!key.StartsWith(BotApiKeys.Prefix, StringComparison.Ordinal) || key.Length > 128)
            return AuthenticateResult.NoResult();

        var found = await repository.FindActiveApiKey(BotApiKeys.Hash(key), Context.RequestAborted);
        if (found is null)
            return AuthenticateResult.Fail("Unknown key.");

        // The name is what the audit log shows for what the bot changes.
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, $"bot:{found.Name}")], SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }
}
