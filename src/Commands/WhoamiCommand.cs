using Marv.Plugins.IdleRpg.Engine;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the WHOAMI command.</summary>
[HandlerGroup]
public sealed class WhoamiCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public WhoamiCommand(PlayerRepository players, IChannelMessenger messenger)
    {
        _players = players;
        _messenger = messenger;
    }

    /// <summary>Executes the WHOAMI command.</summary>
    [OnCommand("whoami", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var player = _players.FindByNick(nick);

        if (player is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        await _messenger.SendToUser(nick, $"You are {player.Name}, the level {player.Level} {player.Class}. Next level in {DurationFormatter.Format(player.Next)}", ct);
    }
}
