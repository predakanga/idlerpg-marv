using Marv.Core;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the REGISTER command.</summary>
public sealed class RegisterCommand
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly Random _rng;
    private readonly string _botNick;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly PasswordService _passwords;
    private readonly IChannelMessenger _messenger;
    private readonly ChannelTracker _channelTracker;

    private long _lastReg;

    /// <summary>Count of registrations this period.</summary>
    public int Registrations { get; private set; }

    /// <summary>Resets the registration rate limiter (called each tick).</summary>
    public void ResetLastReg() => _lastReg = 0;

    /// <summary>Creates a new instance.</summary>
    public RegisterCommand(PlayerRepository players, IGameClock clock, Random rng, IOptions<MarvConfiguration> marvConfig, IdleRpgConfig config, IBot bot, PasswordService passwords, IChannelMessenger messenger, ChannelTracker channelTracker)
    {
        _players = players;
        _clock = clock;
        _rng = rng;
        _botNick = marvConfig.Value.Nick;
        _config = config;
        _bot = bot;
        _passwords = passwords;
        _messenger = messenger;
        _channelTracker = channelTracker;
    }

    /// <summary>Executes the REGISTER command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var existing = _players.FindByNick(nick);

        if (existing is not null)
        {
            await _messenger.SendToUser(nick, $"Sorry, you are already online as {existing.Name}.", ct);
            return;
        }

        if (ctx.Args.Count < 3)
        {
            await _messenger.SendToUser(nick, "Try: REGISTER <char name> <password> <class>", ct);
            await _messenger.SendToUser(nick, "IE : REGISTER Poseidon MyPassword God of the Sea", ct);
            return;
        }

        var charName = ctx.Args[0];
        var password = ctx.Args[1];
        var charClass = string.Join(" ", ctx.Args.Skip(2));

        if (_config.PauseMode)
        {
            await _messenger.SendToUser(nick, "Sorry, new accounts may not be registered while the bot is in pause mode; please wait a few minutes and try again.", ct);
            return;
        }

        if (_players[charName] is not null ||
            (_config.CaseMatters && _players.ExistsCaseInsensitive(charName)))
        {
            await _messenger.SendToUser(nick, "Sorry, that character name is already in use.", ct);
            return;
        }

        if (string.Equals(charName, _bot.Self.Nick, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(charName, _botNick, StringComparison.OrdinalIgnoreCase))
        {
            await _messenger.SendToUser(nick, "Sorry, that character name cannot be registered.", ct);
            return;
        }

        if (!_channelTracker.IsOnChannel(nick))
        {
            await _messenger.SendToUser(nick, $"Sorry, you're not in {_config.BotChan}.", ct);
            return;
        }

        if (charName.Length is > 16 or < 1)
        {
            await _messenger.SendToUser(nick, "Sorry, character names must be < 17 and > 0 chars long.", ct);
            return;
        }

        if (charName.StartsWith('#'))
        {
            await _messenger.SendToUser(nick, "Sorry, character names may not begin with #.", ct);
            return;
        }

        if (charName.Contains('\x01'))
        {
            await _messenger.SendToUser(nick, "Sorry, character names may not include character \\001.", ct);
            return;
        }

        if (_config.NoCcodes && (InputValidation.HasControlCodes(charName) || InputValidation.HasControlCodes(charClass)))
        {
            await _messenger.SendToUser(nick, "Sorry, neither character names nor classes may include control codes.", ct);
            return;
        }

        if (_config.NoNonp && (InputValidation.HasNonPrintable(charName) || InputValidation.HasNonPrintable(charClass)))
        {
            await _messenger.SendToUser(nick, "Sorry, neither character names nor classes may include non-printable chars.", ct);
            return;
        }

        if (charClass.Length > 30)
        {
            await _messenger.SendToUser(nick, "Sorry, character classes must be < 31 chars long.", ct);
            return;
        }

        var now = _clock.Now;
        if (now == _lastReg)
        {
            await _messenger.SendToUser(nick, "Wait 1 second and try again.", ct);
            return;
        }

        if (_config.VoiceOnLogin)
            await _bot.GiveVoiceAsync(_config.BotChan, nick, ct);

        Registrations++;
        _lastReg = now;

        var player = new Player
        {
            Name = charName,
            Next = _config.RpBase,
            Class = charClass,
            Online = true,
            Nick = nick,
            UserHost = ctx.Sender.Hostmask,
            Created = now,
            LastLogin = now,
            Pass = _passwords.HashPassword(password),
            X = _rng.Next(_config.MapX),
            Y = _rng.Next(_config.MapY),
        };

        _players.Add(player);

        await _messenger.SendToChannel($"Welcome {nick}'s new player {charName}, the {charClass}! Next level in {DurationFormatter.Format(_config.RpBase)}.", ct);
        await _messenger.SendToUser(nick, $"Success! Account {charName} created. You have {_config.RpBase} seconds idleness until you reach level 1. ", ct);
        await _messenger.SendToUser(nick, "NOTE: The point of the game is to see who can idle the longest. As such, talking in the channel, parting, quitting, and changing nicks all penalize you.", ct);
    }
}
