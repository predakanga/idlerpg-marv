using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the LOGIN command.</summary>
[HandlerGroup]
public sealed class LoginCommand
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly PasswordService _passwords;
    private readonly IChannelMessenger _messenger;
    private readonly ChannelTracker _channelTracker;

    /// <summary>Creates a new instance.</summary>
    public LoginCommand(PlayerRepository players, IGameClock clock, IdleRpgConfig config, IBot bot, PasswordService passwords, IChannelMessenger messenger, ChannelTracker channelTracker)
    {
        _players = players;
        _clock = clock;
        _config = config;
        _bot = bot;
        _passwords = passwords;
        _messenger = messenger;
        _channelTracker = channelTracker;
    }

    /// <summary>Executes the LOGIN command.</summary>
    [OnCommand("login", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var existing = _players.FindByNick(nick);

        if (existing is not null)
        {
            await _messenger.NoticeUser(nick, $"Sorry, you are already online as {existing.Name}.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.NoticeUser(nick, "Try: LOGIN <username> <password>", ct);
            return;
        }

        var charName = ctx.Args[0];
        var password = ctx.Args[1];

        if (_players[charName] is not { } player)
        {
            await _messenger.NoticeUser(nick, "Sorry, no such account name. Note that account names are case sensitive.", ct);
            return;
        }

        if (!_channelTracker.IsOnChannel(nick))
        {
            await _messenger.NoticeUser(nick, $"Sorry, you're not in {_config.BotChan}.", ct);
            return;
        }

        if (!_passwords.VerifyPassword(password, player.Pass))
        {
            await _messenger.NoticeUser(nick, "Wrong password.", ct);
            return;
        }

        if (_config.VoiceOnLogin)
            await _bot.GiveVoiceAsync(_config.BotChan, nick, ct);

        _players.SetOnline(charName, nick, ctx.Sender.Hostmask);
        player.LastLogin = _clock.Now;

        await _messenger.SendToChannel($"{charName}, the level {player.Level} {player.Class}, is now online from nickname {nick}. Next level in {DurationFormatter.Format(player.Next)}.", ct);
        await _messenger.NoticeUser(nick, $"Logon successful. Next level in {DurationFormatter.Format(player.Next)}.", ct);
    }
}
