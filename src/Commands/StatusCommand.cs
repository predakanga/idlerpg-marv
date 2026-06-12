using Marv.Plugins.IdleRpg.Engine;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the STATUS command.</summary>
[HandlerGroup]
public sealed class StatusCommand
{
    private readonly PlayerRepository _players;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public StatusCommand(PlayerRepository players, IdleRpgConfig config, IChannelMessenger messenger)
    {
        _players = players;
        _config = config;
        _messenger = messenger;
    }

    /// <summary>Executes the STATUS command.</summary>
    [OnCommand("status", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        if (!_config.StatusCmd)
            return;

        var nick = ctx.Sender.Nick;
        var player = _players.FindByNick(nick);

        if (player is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        Player target;
        if (ctx.Args.Count > 0 && !string.IsNullOrEmpty(ctx.Args[0]))
        {
            if (_players[ctx.Args[0]] is not { } t)
            {
                await _messenger.SendToUser(nick, "No such user.", ct);
                return;
            }
            target = t;
        }
        else
        {
            target = player;
        }

        var online = target.Online ? "Online" : "Offline";
        await _messenger.SendToUser(nick, $"{target.Name}: Level {target.Level} {target.Class}; Status: {online}; TTL: {DurationFormatter.Format(target.Next)}; Idled: {DurationFormatter.Format(target.Idled)}; Item sum: {ItemCalculator.ItemSum(target)}", ct);
    }
}
