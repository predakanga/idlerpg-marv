using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the IRC command (raw IRC).</summary>
[HandlerGroup]
public sealed class IrcCommand
{
    private readonly PlayerRepository _players;
    private readonly IBot _bot;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public IrcCommand(PlayerRepository players, IBot bot, IChannelMessenger messenger)
    {
        _players = players;
        _bot = bot;
        _messenger = messenger;
    }

    /// <summary>Executes the IRC command.</summary>
    [OnCommand("irc", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access loser.", ct);
            return;
        }

        await _messenger.SendToUser(nick, "Okay.", ct);
        var parts = ctx.ArgString.Split(' ', 2);
        var cmd = parts[0];
        var parms = parts.Length > 1 ? [parts[1]] : Array.Empty<string>();
        await _bot.SendRawAsync(new IrcMessage(cmd, parms), ct);
    }
}
