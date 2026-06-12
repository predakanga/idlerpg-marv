using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the TOPIC command.</summary>
[HandlerGroup]
public sealed class TopicCommand
{
    private readonly PlayerRepository _players;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public TopicCommand(PlayerRepository players, IdleRpgConfig config, IBot bot, IChannelMessenger messenger)
    {
        _players = players;
        _config = config;
        _bot = bot;
        _messenger = messenger;
    }

    /// <summary>Executes the TOPIC command.</summary>
    [OnCommand("topic", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access loser.", ct);
            return;
        }

        await _messenger.SendToUser(nick, "Okay.", ct);

        var top = string.Join(" ",
            _players.All
                .OrderByDescending(p => p.Level)
                .ThenBy(p => p.Next)
                .Take(3)
                .Select((p, i) => $"#{i + 1}: {p.Name}, lv. {p.Level} {p.Class};"));

        await _bot.SetTopicAsync(_config.BotChan, $"{ctx.ArgString} {top}", ct);
    }
}
