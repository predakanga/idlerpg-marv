using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Handlers;

/// <summary>
/// Handles user-facing commands sent as DMs to the bot:
/// REGISTER, LOGIN, LOGOUT, WHOAMI, NEWPASS, ALIGN, REMOVEME,
/// QUEST, STATUS, HELP, INFO.
/// </summary>
public sealed class PlayerCommandHandlers
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly QuestEngine _quest;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly PasswordService _passwords;
    private readonly IChannelMessenger _messenger;
    private readonly ChannelTracker _channelTracker;

    /// <summary>Creates a new handler instance.</summary>
    public PlayerCommandHandlers(GameState state, IdleRpgConfig config, IBot bot, QuestEngine quest, PenaltyCalculator penaltyCalc, PasswordService passwords, IChannelMessenger messenger, ChannelTracker channelTracker)
    {
        _state = state;
        _config = config;
        _bot = bot;
        _quest = quest;
        _penaltyCalc = penaltyCalc;
        _passwords = passwords;
        _messenger = messenger;
        _channelTracker = channelTracker;
    }

    /// <summary>
    /// Handles the REGISTER command.
    /// Usage: REGISTER &lt;char name&gt; &lt;password&gt; &lt;class&gt;
    /// </summary>
    public async Task HandleRegister(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is not null)
        {
            await _messenger.SendToUser(nick, $"Sorry, you are already online as {username}.", ct);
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

        if (_state.PauseMode)
        {
            await _messenger.SendToUser(nick, "Sorry, new accounts may not be registered while the bot is in pause mode; please wait a few minutes and try again.", ct);
            return;
        }

        if (_state.Players.ContainsKey(charName) ||
            (_config.CaseMatters && _state.Players.Keys.Any(k => string.Equals(k, charName, StringComparison.OrdinalIgnoreCase))))
        {
            await _messenger.SendToUser(nick, "Sorry, that character name is already in use.", ct);
            return;
        }

        if (string.Equals(charName, _bot.Self.Nick, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(charName, _state.PrimNick, StringComparison.OrdinalIgnoreCase))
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

        if (_config.NoCcodes && (HasControlCodes(charName) || HasControlCodes(charClass)))
        {
            await _messenger.SendToUser(nick, "Sorry, neither character names nor classes may include control codes.", ct);
            return;
        }

        if (_config.NoNonp && (HasNonPrintable(charName) || HasNonPrintable(charClass)))
        {
            await _messenger.SendToUser(nick, "Sorry, neither character names nor classes may include non-printable chars.", ct);
            return;
        }

        if (charClass.Length > 30)
        {
            await _messenger.SendToUser(nick, "Sorry, character classes must be < 31 chars long.", ct);
            return;
        }

        var now = _state.Clock.Now;
        if (now == _state.LastReg)
        {
            await _messenger.SendToUser(nick, "Wait 1 second and try again.", ct);
            return;
        }

        if (_config.VoiceOnLogin)
            await _bot.GiveVoiceAsync(_config.BotChan, nick, ct);

        _state.Registrations++;
        _state.LastReg = now;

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
            X = _state.Rng.Next(_config.MapX),
            Y = _state.Rng.Next(_config.MapY),
        };

        _state.Players[charName] = player;

        await _messenger.SendToChannel($"Welcome {nick}'s new player {charName}, the {charClass}! Next level in {DurationFormatter.Format(_config.RpBase)}.", ct);
        await _messenger.SendToUser(nick, $"Success! Account {charName} created. You have {_config.RpBase} seconds idleness until you reach level 1. ", ct);
        await _messenger.SendToUser(nick, "NOTE: The point of the game is to see who can idle the longest. As such, talking in the channel, parting, quitting, and changing nicks all penalize you.", ct);
    }

    /// <summary>
    /// Handles the LOGIN command.
    /// Usage: LOGIN &lt;username&gt; &lt;password&gt;
    /// </summary>
    public async Task HandleLogin(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is not null)
        {
            await _messenger.NoticeUser(nick, $"Sorry, you are already online as {username}.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.NoticeUser(nick, "Try: LOGIN <username> <password>", ct);
            return;
        }

        var charName = ctx.Args[0];
        var password = ctx.Args[1];

        if (!_state.Players.TryGetValue(charName, out var player))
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

        player.Online = true;
        player.Nick = nick;
        player.UserHost = ctx.Sender.Hostmask;
        player.LastLogin = _state.Clock.Now;

        await _messenger.SendToChannel($"{charName}, the level {player.Level} {player.Class}, is now online from nickname {nick}. Next level in {DurationFormatter.Format(player.Next)}.", ct);
        await _messenger.NoticeUser(nick, $"Logon successful. Next level in {DurationFormatter.Format(player.Next)}.", ct);
    }

    /// <summary>Handles the LOGOUT command.</summary>
    public async Task HandleLogout(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        var player = _state.Players[username];
        await _quest.QuestPenCheck(username, ct);
        var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Logout, player.Level);
        player.PenLogout += pen;
        player.Next += pen;
        player.Online = false;
        player.Nick = "";
        await _messenger.NoticeUser(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for LOGOUT command.", ct);
    }

    /// <summary>Handles the WHOAMI command.</summary>
    public async Task HandleWhoami(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        var p = _state.Players[username];
        await _messenger.SendToUser(nick, $"You are {username}, the level {p.Level} {p.Class}. Next level in {DurationFormatter.Format(p.Next)}", ct);
    }

    /// <summary>
    /// Handles the NEWPASS command.
    /// Usage: NEWPASS &lt;new password&gt;
    /// </summary>
    public async Task HandleNewpass(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: NEWPASS <new password>", ct);
            return;
        }

        _state.Players[username].Pass = _passwords.HashPassword(ctx.Args[0]);
        await _messenger.SendToUser(nick, "Your password was changed.", ct);
    }

    /// <summary>
    /// Handles the ALIGN command.
    /// Usage: ALIGN &lt;good|neutral|evil&gt;
    /// </summary>
    public async Task HandleAlign(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        if (ctx.Args.Count < 1 ||
            ctx.Args[0].ToLowerInvariant() is not ("good" or "neutral" or "evil"))
        {
            await _messenger.SendToUser(nick, "Try: ALIGN <good|neutral|evil>", ct);
            return;
        }

        var alignment = AlignmentExtensions.ParseAlignment(ctx.Args[0]);
        _state.Players[username].Alignment = alignment;

        await _messenger.SendToChannel($"{username} has changed alignment to: {alignment.ToDisplayName()}.", ct);
        await _messenger.SendToUser(nick, $"Your alignment was changed to {alignment.ToDisplayName()}.", ct);
    }

    /// <summary>Handles the REMOVEME command.</summary>
    public async Task HandleRemoveme(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        var p = _state.Players[username];
        await _messenger.SendToUser(nick, $"Account {username} removed.", ct);
        await _messenger.SendToChannel($"{ctx.Sender.Hostmask} removed his account, {username}, the {p.Class}.", ct);
        _state.Players.Remove(username);
    }

    /// <summary>Handles the QUEST command (query, not admin).</summary>
    public async Task HandleQuest(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var quest = _state.Quest;

        if (quest.State == QuestState.Inactive)
        {
            await _messenger.SendToUser(nick, "There is no active quest.", ct);
            return;
        }

        var questers = string.Join(", ", quest.Questers.Take(3)) + ", and " + quest.Questers[3];

        if (quest.State == QuestState.TimedActive)
        {
            var remaining = quest.QTime - _state.Clock.Now;
            await _messenger.SendToUser(nick, $"{questers} are on a quest to {quest.Text}. Quest to complete in {DurationFormatter.Format(remaining)}.", ct);
        }
        else
        {
            var msg = $"{questers} are on a quest to {quest.Text}. Participants must first reach [{quest.P1[0]},{quest.P1[1]}], then [{quest.P2[0]},{quest.P2[1]}].";
            if (!string.IsNullOrEmpty(_config.MapUrl))
                msg += $" See {_config.MapUrl} to monitor their journey's progress.";
            await _messenger.SendToUser(nick, msg, ct);
        }
    }

    /// <summary>
    /// Handles the STATUS command (if enabled).
    /// Usage: STATUS [player]
    /// </summary>
    public async Task HandleStatus(CommandContext ctx, CancellationToken ct)
    {
        if (!_config.StatusCmd)
            return;

        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        string target;
        if (ctx.Args.Count > 0 && !string.IsNullOrEmpty(ctx.Args[0]))
        {
            if (!_state.Players.ContainsKey(ctx.Args[0]))
            {
                await _messenger.SendToUser(nick, "No such user.", ct);
                return;
            }
            target = ctx.Args[0];
        }
        else
        {
            target = username;
        }

        var p = _state.Players[target];
        var online = p.Online ? "Online" : "Offline";
        await _messenger.SendToUser(nick, $"{target}: Level {p.Level} {p.Class}; Status: {online}; TTL: {DurationFormatter.Format(p.Next)}; Idled: {DurationFormatter.Format(p.Idled)}; Item sum: {ItemCalculator.ItemSum(p)}", ct);
    }

    /// <summary>Handles the HELP command.</summary>
    public async Task HandleHelp(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, $"For information on IRPG bot commands, see {_config.HelpUrl}", ct);
        }
        else
        {
            await _messenger.SendToUser(nick, $"Help URL is {_config.HelpUrl}", ct);
            await _messenger.SendToUser(nick, $"Admin commands URL is {_config.AdminCommUrl}", ct);
        }
    }

    /// <summary>Handles the INFO command.</summary>
    public async Task HandleInfo(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username) && _config.AllowUserInfo)
        {
            var admins = string.Join(", ",
                _state.Players.Values
                    .Where(p => p.IsAdmin && p.Online)
                    .Select(p => p.Nick));

            await _messenger.SendToUser(nick, $"IRPG bot v3.3 by jotun, http://idlerpg.net/. Admins online: {admins}.", ct);
        }
        else if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access to INFO.", ct);
        }
        else
        {
            var onlineCount = _state.Players.Values.Count(p => p.Online);
            var totalCount = _state.Players.Count;
            var admins = string.Join(", ",
                _state.Players.Values
                    .Where(p => p.IsAdmin && p.Online)
                    .Select(p => p.Nick));

            var stats = _bot.Statistics;
            var queueSize = _bot.OutboundQueueCount;
            var uptime = DurationFormatter.Format((long)stats.Uptime.TotalSeconds);

            await _messenger.SendToUser(nick,
                $"{onlineCount} IRPG users online of {totalCount} total users. " +
                $"{_state.Registrations} accounts created since startup. " +
                $"PAUSE_MODE is {(_state.PauseMode ? 1 : 0)}, SILENT_MODE is {(int)_state.SilentMode}. " +
                $"Admins online: {admins}. " +
                $"Outgoing queue: {queueSize}. " +
                $"Bytes sent/received: {stats.BytesSent}/{stats.BytesReceived}. " +
                $"Uptime: {uptime}.", ct);
        }
    }

    private static bool HasControlCodes(string s) => s.Any(char.IsControl);
    private static bool HasNonPrintable(string s) => s.Any(c => char.IsControl(c) || c > 126);
}
