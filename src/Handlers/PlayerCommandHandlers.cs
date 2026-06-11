using System.Text.RegularExpressions;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;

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

    /// <summary>Creates a new handler instance.</summary>
    public PlayerCommandHandlers(GameState state, IdleRpgConfig config, IBot bot, QuestEngine quest)
    {
        _state = state;
        _config = config;
        _bot = bot;
        _quest = quest;
    }

    /// <summary>Sends a PRIVMSG to the user.</summary>
    private Task Privmsg(string nick, string text, CancellationToken ct) =>
        _bot.SendMessageAsync(nick, text, ct);

    /// <summary>Sends a NOTICE to the user.</summary>
    private Task Notice(string nick, string text, CancellationToken ct) =>
        _bot.SendNoticeAsync(nick, text, ct);

    /// <summary>Sends a PRIVMSG to the game channel.</summary>
    private Task ChanMsg(string text, CancellationToken ct) =>
        (_state.SilentMode & 1) != 0
            ? Task.CompletedTask
            : _bot.SendMessageAsync(_config.BotChan, text, ct);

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
            await Privmsg(nick, $"Sorry, you are already online as {username}.", ct);
            return;
        }

        if (ctx.Args.Count < 3)
        {
            await Privmsg(nick, "Try: REGISTER <char name> <password> <class>", ct);
            await Privmsg(nick, "IE : REGISTER Poseidon MyPassword God of the Sea", ct);
            return;
        }

        var charName = ctx.Args[0];
        var password = ctx.Args[1];
        var charClass = string.Join(" ", ctx.Args.Skip(2));

        if (_state.PauseMode)
        {
            await Privmsg(nick, "Sorry, new accounts may not be registered while the bot is in pause mode; please wait a few minutes and try again.", ct);
            return;
        }

        if (_state.Players.ContainsKey(charName) ||
            (_config.CaseMatters && _state.Players.Keys.Any(k => string.Equals(k, charName, StringComparison.OrdinalIgnoreCase))))
        {
            await Privmsg(nick, "Sorry, that character name is already in use.", ct);
            return;
        }

        if (string.Equals(charName, _bot.Self.Nick, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(charName, _state.PrimNick, StringComparison.OrdinalIgnoreCase))
        {
            await Privmsg(nick, "Sorry, that character name cannot be registered.", ct);
            return;
        }

        if (!_state.OnChan.ContainsKey(nick))
        {
            await Privmsg(nick, $"Sorry, you're not in {_config.BotChan}.", ct);
            return;
        }

        if (charName.Length is > 16 or < 1)
        {
            await Privmsg(nick, "Sorry, character names must be < 17 and > 0 chars long.", ct);
            return;
        }

        if (charName.StartsWith('#'))
        {
            await Privmsg(nick, "Sorry, character names may not begin with #.", ct);
            return;
        }

        if (charName.Contains('\x01'))
        {
            await Privmsg(nick, "Sorry, character names may not include character \\001.", ct);
            return;
        }

        if (_config.NoCcodes && (HasControlCodes(charName) || HasControlCodes(charClass)))
        {
            await Privmsg(nick, "Sorry, neither character names nor classes may include control codes.", ct);
            return;
        }

        if (_config.NoNonp && (HasNonPrintable(charName) || HasNonPrintable(charClass)))
        {
            await Privmsg(nick, "Sorry, neither character names nor classes may include non-printable chars.", ct);
            return;
        }

        if (charClass.Length > 30)
        {
            await Privmsg(nick, "Sorry, character classes must be < 31 chars long.", ct);
            return;
        }

        var now = _state.Clock.Now;
        if (now == _state.LastReg)
        {
            await Privmsg(nick, "Wait 1 second and try again.", ct);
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
            Pass = HashPassword(password),
            X = _state.Rng.Next(_config.MapX),
            Y = _state.Rng.Next(_config.MapY),
        };

        _state.Players[charName] = player;

        await ChanMsg($"Welcome {nick}'s new player {charName}, the {charClass}! Next level in {DurationFormatter.Format(_config.RpBase)}.", ct);
        await Privmsg(nick, $"Success! Account {charName} created. You have {_config.RpBase} seconds idleness until you reach level 1. ", ct);
        await Privmsg(nick, "NOTE: The point of the game is to see who can idle the longest. As such, talking in the channel, parting, quitting, and changing nicks all penalize you.", ct);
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
            await Notice(nick, $"Sorry, you are already online as {username}.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await Notice(nick, "Try: LOGIN <username> <password>", ct);
            return;
        }

        var charName = ctx.Args[0];
        var password = ctx.Args[1];

        if (!_state.Players.TryGetValue(charName, out var player))
        {
            await Notice(nick, "Sorry, no such account name. Note that account names are case sensitive.", ct);
            return;
        }

        if (!_state.OnChan.ContainsKey(nick))
        {
            await Notice(nick, $"Sorry, you're not in {_config.BotChan}.", ct);
            return;
        }

        if (!VerifyPassword(password, player.Pass))
        {
            await Notice(nick, "Wrong password.", ct);
            return;
        }

        if (_config.VoiceOnLogin)
            await _bot.GiveVoiceAsync(_config.BotChan, nick, ct);

        player.Online = true;
        player.Nick = nick;
        player.UserHost = ctx.Sender.Hostmask;
        player.LastLogin = _state.Clock.Now;

        await ChanMsg($"{charName}, the level {player.Level} {player.Class}, is now online from nickname {nick}. Next level in {DurationFormatter.Format(player.Next)}.", ct);
        await Notice(nick, $"Logon successful. Next level in {DurationFormatter.Format(player.Next)}.", ct);
    }

    /// <summary>Handles the LOGOUT command.</summary>
    public async Task HandleLogout(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is null)
        {
            await Privmsg(nick, "You are not logged in.", ct);
            return;
        }

        var player = _state.Players[username];
        await _quest.QuestPenCheck(username, ct);
        _state.PenaltyEngine.ApplyPenalty(player, PenaltyType.Logout);
        var pen = _state.PenaltyEngine.CalculatePenalty(PenaltyType.Logout, player.Level);
        await Notice(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for LOGOUT command.", ct);
        player.Online = false;
        player.Nick = "";
    }

    /// <summary>Handles the WHOAMI command.</summary>
    public async Task HandleWhoami(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is null)
        {
            await Privmsg(nick, "You are not logged in.", ct);
            return;
        }

        var p = _state.Players[username];
        await Privmsg(nick, $"You are {username}, the level {p.Level} {p.Class}. Next level in {DurationFormatter.Format(p.Next)}", ct);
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
            await Privmsg(nick, "You are not logged in.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await Privmsg(nick, "Try: NEWPASS <new password>", ct);
            return;
        }

        _state.Players[username].Pass = HashPassword(ctx.Args[0]);
        await Privmsg(nick, "Your password was changed.", ct);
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
            await Privmsg(nick, "You are not logged in.", ct);
            return;
        }

        if (ctx.Args.Count < 1 ||
            ctx.Args[0].ToLowerInvariant() is not ("good" or "neutral" or "evil"))
        {
            await Privmsg(nick, "Try: ALIGN <good|neutral|evil>", ct);
            return;
        }

        var alignment = AlignmentExtensions.ParseAlignment(ctx.Args[0]);
        _state.Players[username].Alignment = alignment;

        await ChanMsg($"{username} has changed alignment to: {alignment.ToDisplayName()}.", ct);
        await Privmsg(nick, $"Your alignment was changed to {alignment.ToDisplayName()}.", ct);
    }

    /// <summary>Handles the REMOVEME command.</summary>
    public async Task HandleRemoveme(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (username is null)
        {
            await Privmsg(nick, "You are not logged in.", ct);
            return;
        }

        var p = _state.Players[username];
        await Privmsg(nick, $"Account {username} removed.", ct);
        await ChanMsg($"{ctx.Sender.Hostmask} removed his account, {username}, the {p.Class}.", ct);
        _state.Players.Remove(username);
    }

    /// <summary>Handles the QUEST command (query, not admin).</summary>
    public async Task HandleQuest(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var quest = _state.Quest;

        if (quest.State == QuestState.Inactive)
        {
            await Privmsg(nick, "There is no active quest.", ct);
            return;
        }

        var questers = string.Join(", ", quest.Questers.Take(3)) + ", and " + quest.Questers[3];

        if (quest.State == QuestState.TimedActive)
        {
            var remaining = quest.QTime - _state.Clock.Now;
            await Privmsg(nick, $"{questers} are on a quest to {quest.Text}. Quest to complete in {DurationFormatter.Format(remaining)}.", ct);
        }
        else
        {
            var msg = $"{questers} are on a quest to {quest.Text}. Participants must first reach [{quest.P1[0]},{quest.P1[1]}], then [{quest.P2[0]},{quest.P2[1]}].";
            if (!string.IsNullOrEmpty(_config.MapUrl))
                msg += $" See {_config.MapUrl} to monitor their journey's progress.";
            await Privmsg(nick, msg, ct);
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
            await Privmsg(nick, "You are not logged in.", ct);
            return;
        }

        string target;
        if (ctx.Args.Count > 0 && !string.IsNullOrEmpty(ctx.Args[0]))
        {
            if (!_state.Players.ContainsKey(ctx.Args[0]))
            {
                await Privmsg(nick, "No such user.", ct);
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
        await Privmsg(nick, $"{target}: Level {p.Level} {p.Class}; Status: {online}; TTL: {DurationFormatter.Format(p.Next)}; Idled: {DurationFormatter.Format(p.Idled)}; Item sum: {_state.ItemEngine.ItemSum(p)}", ct);
    }

    /// <summary>Handles the HELP command.</summary>
    public async Task HandleHelp(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await Privmsg(nick, $"For information on IRPG bot commands, see {_config.HelpUrl}", ct);
        }
        else
        {
            await Privmsg(nick, $"Help URL is {_config.HelpUrl}", ct);
            await Privmsg(nick, $"Admin commands URL is {_config.AdminCommUrl}", ct);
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

            await Privmsg(nick, $"IRPG bot v3.3 by jotun, http://idlerpg.net/. Admins online: {admins}.", ct);
        }
        else if (!_state.HasAccess(username))
        {
            await Privmsg(nick, "You do not have access to INFO.", ct);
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

            await Privmsg(nick,
                $"{onlineCount} IRPG users online of {totalCount} total users. " +
                $"{_state.Registrations} accounts created since startup. " +
                $"PAUSE_MODE is {(_state.PauseMode ? 1 : 0)}, SILENT_MODE is {_state.SilentMode}. " +
                $"Admins online: {admins}. " +
                $"Outgoing queue: {queueSize}. " +
                $"Bytes sent/received: {stats.BytesSent}/{stats.BytesReceived}. " +
                $"Uptime: {uptime}.", ct);
        }
    }

    private static bool HasControlCodes(string s) => s.Any(char.IsControl);
    private static bool HasNonPrintable(string s) => s.Any(c => char.IsControl(c) || c > 126);

    // Password hashing using SHA256 with salt, compatible format for new installs.
    // For importing existing databases with Unix crypt(), a compatibility layer
    // would be needed.
    internal static string HashPassword(string password)
    {
        var salt = GenerateSalt();
        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(salt + password));
        return $"$sha256${salt}${Convert.ToBase64String(hash)}";
    }

    internal static bool VerifyPassword(string password, string stored)
    {
        if (stored.StartsWith("$sha256$"))
        {
            var parts = stored.Split('$');
            if (parts.Length != 4) return false;
            var salt = parts[2];
            var hash = System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(salt + password));
            return parts[3] == Convert.ToBase64String(hash);
        }

        // Unix crypt() compatibility: compare using the stored hash as salt
        return UnixCrypt(password, stored) == stored;
    }

    private static string GenerateSalt()
    {
        const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789/.";
        var rng = new Random();
        return new string([chars[rng.Next(chars.Length)], chars[rng.Next(chars.Length)]]);
    }

    /// <summary>
    /// DES-based Unix crypt() implementation for compatibility with existing
    /// IdleRPG databases. Uses the first two characters of the hash as salt.
    /// </summary>
    internal static string UnixCrypt(string password, string salt)
    {
        return DESCrypt.Crypt(password, salt[..2]);
    }
}
