using System.Text.Json;
using Application.Commands.Bots;
using Application.Dtos.Bots;
using Application.Interfaces;
using Application.Queries.Bots;
using Microsoft.AspNetCore.Mvc;
using WebApi.Authentication;

namespace WebApi.Controllers.Admin;

/// <summary>
/// The trading bots as the admins set them up. Strategy values are shared by everybody; "my" settings are the caller's own and nobody
/// else's can be changed (the user comes from the access token, never from the request). Everything that can make a bot trade differently
/// needs a fresh code; switching one's own bot off does not.
/// </summary>
public class BotsController(ICommandDispatcher dispatcher) : AdminControllerBase
{
    public record PersonalParametersRequest(IReadOnlyList<string> Names);

    public record StrategyRequest(IReadOnlyDictionary<string, string> Values);

    public record ImportRequest(JsonElement Parameters);

    public record MySettingsRequest(bool Enabled, long? AccountNumber, IReadOnlyDictionary<string, string> Values, decimal? MinBalance = null);

    public record KeyRequest(string Name);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(await dispatcher.SendAsync<GetBotsQuery, IReadOnlyList<BotOverview>>(new GetBotsQuery(CurrentUserId()), cancellationToken));

    [HttpPut("{id:int}/personal-parameters")]
    [RequireElevation]
    public async Task<IActionResult> SetPersonalParameters(int id, PersonalParametersRequest request, CancellationToken cancellationToken)
    {
        await dispatcher.SendAsync<SetBotPersonalParametersCommand, bool>(new SetBotPersonalParametersCommand(id, request.Names ?? []), cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:int}/strategy/{symbol}")]
    [RequireElevation]
    public async Task<IActionResult> SaveStrategy(int id, string symbol, StrategyRequest request, CancellationToken cancellationToken)
    {
        await dispatcher.SendAsync<SaveBotStrategyCommand, bool>(
            new SaveBotStrategyCommand(id, symbol, request.Values ?? new Dictionary<string, string>()), cancellationToken);
        return NoContent();
    }

    /// <summary>The same from the <c>Parameters</c> object of a settings file; answers what was taken and what was left out.</summary>
    [HttpPost("{id:int}/strategy/{symbol}/import")]
    [RequireElevation]
    public async Task<IActionResult> ImportStrategy(int id, string symbol, ImportRequest request, CancellationToken cancellationToken)
        => Ok(await dispatcher.SendAsync<ImportBotStrategyCommand, ImportResult>(new ImportBotStrategyCommand(id, symbol, request.Parameters), cancellationToken));

    [HttpPut("{id:int}/my/{symbol}")]
    [RequireElevation]
    public async Task<IActionResult> SaveMine(
        int id, string symbol, MySettingsRequest request, CancellationToken cancellationToken, [FromQuery] bool live = false)
    {
        await dispatcher.SendAsync<SaveMyBotSettingsCommand, bool>(
            new SaveMyBotSettingsCommand(id, CurrentUserId(), symbol, live, request.Enabled, request.AccountNumber, request.Values ?? new Dictionary<string, string>(),
                request.MinBalance),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/my/{symbol}/off")]
    public async Task<IActionResult> SwitchOffMine(int id, string symbol, CancellationToken cancellationToken, [FromQuery] bool live = false)
    {
        await dispatcher.SendAsync<SwitchOffMyBotCommand, bool>(new SwitchOffMyBotCommand(id, CurrentUserId(), symbol, live), cancellationToken);
        return NoContent();
    }

    [HttpGet("keys")]
    public async Task<IActionResult> Keys(CancellationToken cancellationToken)
        => Ok(await dispatcher.SendAsync<GetBotKeysQuery, IReadOnlyList<BotKeySummary>>(new GetBotKeysQuery(), cancellationToken));

    /// <summary>Makes a key. The answer is the only time it can be read.</summary>
    [HttpPost("keys")]
    [RequireElevation]
    public async Task<IActionResult> CreateKey(KeyRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created,
            await dispatcher.SendAsync<CreateBotKeyCommand, CreatedBotKey>(new CreateBotKeyCommand(request.Name ?? ""), cancellationToken));

    [HttpDelete("keys/{keyId:int}")]
    [RequireElevation]
    public async Task<IActionResult> RevokeKey(int keyId, CancellationToken cancellationToken)
    {
        await dispatcher.SendAsync<RevokeBotKeyCommand, bool>(new RevokeBotKeyCommand(keyId), cancellationToken);
        return NoContent();
    }

    private Guid CurrentUserId() => Guid.TryParse(GetUserId(), out var id) ? id : throw new UnauthorizedAccessException();
}
