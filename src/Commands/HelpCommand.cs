using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the HELP command.</summary>
[HandlerGroup]
public sealed class HelpCommand
{
    private readonly PlayerRepository _players;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public HelpCommand(PlayerRepository players, IdleRpgConfig config, IChannelMessenger messenger)
    {
        _players = players;
        _config = config;
        _messenger = messenger;
    }

    /// <summary>Executes the HELP command.</summary>
    [OnCommand("help", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var player = _players.FindByNick(nick);

        if (!(player?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, $"For information on IRPG bot commands, see {_config.HelpUrl}", ct);
        }
        else
        {
            await _messenger.SendToUser(nick, $"Help URL is {_config.HelpUrl}", ct);
            await _messenger.SendToUser(nick, $"Admin commands URL is {_config.AdminCommUrl}", ct);
        }
    }
}
