using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the HOG (Hand of God) command.</summary>
[HandlerGroup]
public sealed class HogCommand
{
    private readonly PlayerRepository _players;
    private readonly EventEngine _events;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public HogCommand(PlayerRepository players, EventEngine events, IChannelMessenger messenger)
    {
        _players = players;
        _events = events;
        _messenger = messenger;
    }

    /// <summary>Executes the HOG command.</summary>
    [OnCommand("hog", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to HOG.", ct);
            return;
        }

        await _messenger.SendToChannel($"{nick} has summoned the Hand of God.", ct);
        await _events.HandOfGod(ct);
    }
}
