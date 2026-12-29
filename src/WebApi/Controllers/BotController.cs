using Application.Commands.Bots;
using Application.Dtos.Bots;
using Application.Interfaces;
using Application.Queries.Bots;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Authentication;

namespace WebApi.Controllers;

/// <summary>What the program that runs a trading bot uses, signed in with its key (<c>X-Api-Key</c>). It calls; nothing calls it.</summary>
[Route("api/bot/{botName}")]
[ApiController]
[Authorize(Policy = BotKeyAuthenticationHandler.Policy)]
public class BotController(ICommandDispatcher dispatcher) : BaseController
{
    public record ParametersRequest(IReadOnlyList<BotParameter> Parameters);

    public record StatusRequest(
        Guid UserId, string Symbol, BotStateEnum State, string? Detail, bool? IsLiveAccount, decimal? Balance, string? AppliedVersion,
        bool IsLive = false);

    /// <summary>The bot says which parameters it has. The first time, this is what makes it appear in the panel.</summary>
    [HttpPut("parameters")]
    public async Task<IActionResult> Publish(string botName, ParametersRequest request, CancellationToken cancellationToken)
    {
        await dispatcher.SendAsync<PublishBotParametersCommand, int>(new PublishBotParametersCommand(botName, request.Parameters ?? []), cancellationToken);
        return NoContent();
    }

    /// <summary>What should be running: one entry per user, symbol and demo or live with an account number.</summary>
    [HttpGet("assignments")]
    public async Task<IActionResult> Assignments(string botName, CancellationToken cancellationToken)
        => Ok(await dispatcher.SendAsync<GetBotAssignmentsQuery, IReadOnlyList<BotAssignment>>(new GetBotAssignmentsQuery(botName), cancellationToken));

    [HttpPut("status")]
    public async Task<IActionResult> Report(string botName, StatusRequest r, CancellationToken cancellationToken)
    {
        await dispatcher.SendAsync<ReportBotStatusCommand, bool>(
            new ReportBotStatusCommand(botName, r.UserId, r.Symbol, r.IsLive, r.State, r.Detail, r.IsLiveAccount, r.Balance, r.AppliedVersion), cancellationToken);
        return NoContent();
    }
}
