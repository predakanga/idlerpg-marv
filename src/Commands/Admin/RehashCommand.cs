using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the REHASH command.</summary>
public sealed class RehashCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;
    private readonly Action? _onRehash;

    /// <summary>Creates a new instance.</summary>
    public RehashCommand(PlayerRepository players, IChannelMessenger messenger, Action? onRehash = null)
    {
        _players = players;
        _messenger = messenger;
        _onRehash = onRehash;
    }

    /// <summary>Executes the REHASH command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to REHASH.", ct);
            return;
        }

        _onRehash?.Invoke();
        await _messenger.SendToUser(nick, "Reread config file.", ct);
    }
}
