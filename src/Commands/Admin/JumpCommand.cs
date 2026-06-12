using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the JUMP command.</summary>
[HandlerGroup]
public sealed class JumpCommand
{
    private readonly PlayerRepository _players;
    private readonly IBot _bot;
    private readonly IPlayerStore _playerStore;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public JumpCommand(PlayerRepository players, IBot bot, IPlayerStore playerStore, IChannelMessenger messenger)
    {
        _players = players;
        _bot = bot;
        _playerStore = playerStore;
        _messenger = messenger;
    }

    /// <summary>Executes the JUMP command.</summary>
    [OnCommand("jump", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access to JUMP.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: JUMP <server[:port]>", ct);
            return;
        }

        _playerStore.Save(_players.ToDictionary());
        await _bot.SendRawAsync(new IrcMessage("QUIT", [$"JUMP to {ctx.Args[0]} from {ctx.Sender.Hostmask}"]), ct);
    }
}
