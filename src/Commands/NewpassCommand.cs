using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the NEWPASS command.</summary>
public sealed class NewpassCommand
{
    private readonly GameState _state;
    private readonly PasswordService _passwords;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public NewpassCommand(GameState state, PasswordService passwords, IChannelMessenger messenger)
    {
        _state = state;
        _passwords = passwords;
        _messenger = messenger;
    }

    /// <summary>Executes the NEWPASS command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var player = _state.Players.FindByNick(nick);

        if (player is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: NEWPASS <new password>", ct);
            return;
        }

        player.Pass = _passwords.HashPassword(ctx.Args[0]);
        await _messenger.SendToUser(nick, "Your password was changed.", ct);
    }
}
