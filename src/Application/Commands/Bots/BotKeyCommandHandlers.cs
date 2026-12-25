using Application.Bots;
using Application.Dtos.Bots;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Domain.Services;

namespace Application.Commands.Bots;

public readonly record struct CreateBotKeyCommand(string Name);

public readonly record struct RevokeBotKeyCommand(int Id);

public sealed class CreateBotKeyCommandHandler(IBotRepository repository, AuditTrail audit) : ICommandHandler<CreateBotKeyCommand, CreatedBotKey>
{
    public async Task<CreatedBotKey> HandleAsync(CreateBotKeyCommand request, CancellationToken cancellationToken)
    {
        var key = BotApiKeys.NewKey();
        var id = await repository.AddApiKey(request.Name, BotApiKeys.Hash(key), cancellationToken);

        await audit.RecordAsync(AuditAction.Added, AuditEntityTypes.BotApiKey, id, request.Name.Trim(), null, cancellationToken);
        return new CreatedBotKey(id, key);
    }
}

public sealed class RevokeBotKeyCommandHandler(IBotRepository repository, AuditTrail audit) : ICommandHandler<RevokeBotKeyCommand, bool>
{
    public async Task<bool> HandleAsync(RevokeBotKeyCommand request, CancellationToken cancellationToken)
    {
        await repository.RevokeApiKey(request.Id, cancellationToken);

        var name = (await repository.GetApiKeys(cancellationToken)).Single(k => k.Id == request.Id).Name;
        await audit.RecordAsync(AuditAction.Removed, AuditEntityTypes.BotApiKey, request.Id, name, "revoked", cancellationToken);
        return true;
    }
}
