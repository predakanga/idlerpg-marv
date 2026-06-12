using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the CHPASS command.</summary>
[HandlerGroup]
public sealed class ChpassCommand
{
    private readonly PlayerRepository _players;
    private readonly PasswordService _passwords;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public ChpassCommand(PlayerRepository players, PasswordService passwords, IChannelMessenger messenger)
    {
        _players = players;
        _passwords = passwords;
        _messenger = messenger;
    }

    /// <summary>Executes the CHPASS command.</summary>
    [OnCommand("chpass", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to CHPASS.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.SendToUser(nick, "Try: CHPASS <char name> <new pass>", ct);
            return;
        }

        if (_players[ctx.Args[0]] is not { } target)
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        target.Pass = _passwords.HashPassword(ctx.Args[1]);
        await _messenger.SendToUser(nick, $"Password for {ctx.Args[0]} changed.", ct);
    }
}
