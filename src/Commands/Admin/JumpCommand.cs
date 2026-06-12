using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the JUMP command.</summary>
public sealed class JumpCommand
{
    private readonly GameState _state;
    private readonly IBot _bot;
    private readonly IPlayerStore _playerStore;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public JumpCommand(GameState state, IBot bot, IPlayerStore playerStore, IChannelMessenger messenger)
    {
        _state = state;
        _bot = bot;
        _playerStore = playerStore;
        _messenger = messenger;
    }

    /// <summary>Executes the JUMP command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_state.Players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access to JUMP.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: JUMP <server[:port]>", ct);
            return;
        }

        _playerStore.Save(_state.Players.ToDictionary());
        await _bot.SendRawAsync(new IrcMessage("QUIT", [$"JUMP to {ctx.Args[0]} from {ctx.Sender.Hostmask}"]), ct);
    }
}
