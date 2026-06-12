using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the DELOLD command.</summary>
[HandlerGroup]
public sealed class DeloldCommand
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public DeloldCommand(PlayerRepository players, IGameClock clock, IChannelMessenger messenger)
    {
        _players = players;
        _clock = clock;
        _messenger = messenger;
    }

    /// <summary>Executes the DELOLD command.</summary>
    [OnCommand("delold", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to DELOLD.", ct);
            return;
        }

        if (ctx.Args.Count < 1 || !double.TryParse(ctx.Args[0], out var days))
        {
            await _messenger.SendToUser(nick, "Try: DELOLD <# of days>", ct);
            return;
        }

        var now = _clock.Now;
        var cutoff = days * 86400;
        var toRemove = _players.All
            .Where(p => (now - p.LastLogin) > cutoff && !p.Online)
            .Select(p => p.Name)
            .ToList();

        foreach (var key in toRemove)
            _players.Remove(key);

        await _messenger.SendToChannel($"{toRemove.Count} accounts not accessed in the last {ctx.Args[0]} days removed by {ctx.Sender.Hostmask}.", ct);
    }
}
