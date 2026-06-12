using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the DIE command.</summary>
[HandlerGroup]
public sealed class DieCommand
{
    private readonly PlayerRepository _players;
    private readonly IBot _bot;
    private readonly IPlayerStore _playerStore;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public DieCommand(PlayerRepository players, IBot bot, IPlayerStore playerStore, IChannelMessenger messenger)
    {
        _players = players;
        _bot = bot;
        _playerStore = playerStore;
        _messenger = messenger;
    }

    /// <summary>Executes the DIE command.</summary>
    [OnCommand("die", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access to DIE.", ct);
            return;
        }

        _playerStore.Save(_players.ToDictionary());
        await _bot.SendRawAsync(new IrcMessage("QUIT", [$"DIE from {ctx.Sender.Hostmask}"]), ct);
    }
}
