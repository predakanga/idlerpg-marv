using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Handlers;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg;

/// <summary>
/// IdleRPG game plugin for Marv. Players level up by idling in an IRC channel;
/// talking, changing nicks, parting, and quitting all incur time penalties.
/// </summary>
public class IdleRpgPlugin : MarvPlugin
{
    private readonly IOptionsMonitor<IdleRpgConfig> _configMonitor;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly PlayerCommandHandlers _playerCommands;
    private readonly AdminCommandHandlers _adminCommands;
    private readonly ChannelEventHandlers _channelEvents;
    private readonly MessagePenaltyHandler _messagePenalty;
    private readonly GameClock _gameClock;

    /// <summary>
    /// Creates a new <see cref="IdleRpgPlugin"/> instance.
    /// </summary>
    public IdleRpgPlugin(
        IBot bot,
        IPluginActivator activator,
        ILoggerFactory loggerFactory,
        IOptionsMonitor<IdleRpgConfig> configMonitor)
        : base(bot, activator, loggerFactory)
    {
        _configMonitor = configMonitor;
        _config = configMonitor.CurrentValue;

        var clock = new SystemGameClock();
        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);
        var penaltyCalc = new PenaltyCalculator(levelCalc, _config.RpBase, _config.LimitPen);

        var players = File.Exists(_config.DbFile)
            ? new TsvPlayerStore(_config.DbFile).Load()
            : [];
        var playerRepo = new PlayerRepository(players);

        _state = new GameState
        {
            Clock = clock,
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(_config.ModsFile),
            SilentMode = _config.SilentMode,
            PrimNick = bot.Self.Nick,
            Players = playerRepo,
        };

        var passwords = new PasswordService();
        var messenger = new ChannelMessenger(bot, _config, _state.ModLog, _state);
        var channelTracker = new ChannelTracker();
        var netsplitTracker = new NetsplitTracker();
        var playerStore = new TsvPlayerStore(_config.DbFile);
        var itemStore = new TsvItemStore(_config.ItemDbFile);
        var eventTexts = EventTextLoader.Load(_config.EventsFile);
        var questEngine = new QuestEngine(_state, _config, messenger, eventTexts.Quests);
        var eventEngine = new EventEngine(_state, _config, messenger, eventTexts.Calamities, eventTexts.Godsends);
        var combatEngine = new CombatEngine(_state, _config, messenger);
        var movementEngine = new MovementEngine(_state, _config, combatEngine, eventEngine, messenger);

        _playerCommands = new PlayerCommandHandlers(_state, _config, bot, questEngine, penaltyCalc, passwords, messenger, channelTracker);
        _adminCommands = new AdminCommandHandlers(_state, _config, bot, eventEngine, combatEngine, passwords, messenger, playerStore,
            onRehash: () => _config.CopyFrom(_configMonitor.CurrentValue));

        _channelEvents = new ChannelEventHandlers(_state, _config, bot, questEngine, penaltyCalc, messenger, channelTracker, netsplitTracker);
        _messagePenalty = new MessagePenaltyHandler(_state, _config, bot, penaltyCalc, channelTracker);
        _gameClock = new GameClock(_state, _config, bot, messenger, channelTracker, playerStore, eventEngine, combatEngine, movementEngine, questEngine);

        // Load item database
        if (File.Exists(_config.ItemDbFile))
            _state.MapItems = itemStore.Load(clock.Now);

        // Snapshot players that were online in the previous session for WHO-based
        // auto-login on reconnect, then clear their online flags.
        netsplitTracker.SnapshotOnlinePlayers(playerRepo);

    }

    /// <summary>Handles the REGISTER command (DM only, no prefix).</summary>
    [OnCommand("register", Prefix = "", DirectOnly = true)]
    public Task OnRegister(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleRegister(ctx, ct);

    /// <summary>Handles the LOGIN command (DM only, no prefix).</summary>
    [OnCommand("login", Prefix = "", DirectOnly = true)]
    public Task OnLogin(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleLogin(ctx, ct);

    /// <summary>Handles the LOGOUT command (DM only, no prefix).</summary>
    [OnCommand("logout", Prefix = "", DirectOnly = true)]
    public Task OnLogout(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleLogout(ctx, ct);

    /// <summary>Handles the WHOAMI command (DM only, no prefix).</summary>
    [OnCommand("whoami", Prefix = "", DirectOnly = true)]
    public Task OnWhoami(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleWhoami(ctx, ct);

    /// <summary>Handles the NEWPASS command (DM only, no prefix).</summary>
    [OnCommand("newpass", Prefix = "", DirectOnly = true)]
    public Task OnNewpass(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleNewpass(ctx, ct);

    /// <summary>Handles the ALIGN command (DM only, no prefix).</summary>
    [OnCommand("align", Prefix = "", DirectOnly = true)]
    public Task OnAlign(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleAlign(ctx, ct);

    /// <summary>Handles the REMOVEME command (DM only, no prefix).</summary>
    [OnCommand("removeme", Prefix = "", DirectOnly = true)]
    public Task OnRemoveme(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleRemoveme(ctx, ct);

    /// <summary>Handles the QUEST command (DM only, no prefix).</summary>
    [OnCommand("quest", Prefix = "", DirectOnly = true)]
    public Task OnQuest(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleQuest(ctx, ct);

    /// <summary>Handles the STATUS command (DM only, no prefix).</summary>
    [OnCommand("status", Prefix = "", DirectOnly = true)]
    public Task OnStatus(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleStatus(ctx, ct);

    /// <summary>Handles the HELP command (DM only, no prefix).</summary>
    [OnCommand("help", Prefix = "", DirectOnly = true)]
    public Task OnHelp(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleHelp(ctx, ct);

    /// <summary>Handles the INFO command (DM only, no prefix).</summary>
    [OnCommand("info", Prefix = "", DirectOnly = true)]
    public Task OnInfo(CommandContext ctx, CancellationToken ct) =>
        _playerCommands.HandleInfo(ctx, ct);

    // --- Admin commands ---

    /// <summary>Handles the DEL command (admin, DM only).</summary>
    [OnCommand("del", Prefix = "", DirectOnly = true)]
    public Task OnDel(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleDel(ctx, ct);

    /// <summary>Handles the DELOLD command (admin, DM only).</summary>
    [OnCommand("delold", Prefix = "", DirectOnly = true)]
    public Task OnDelold(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleDelold(ctx, ct);

    /// <summary>Handles the MKADMIN command (admin, DM only).</summary>
    [OnCommand("mkadmin", Prefix = "", DirectOnly = true)]
    public Task OnMkadmin(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleMkadmin(ctx, ct);

    /// <summary>Handles the DELADMIN command (admin, DM only).</summary>
    [OnCommand("deladmin", Prefix = "", DirectOnly = true)]
    public Task OnDeladmin(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleDeladmin(ctx, ct);

    /// <summary>Handles the HOG command (admin, DM only).</summary>
    [OnCommand("hog", Prefix = "", DirectOnly = true)]
    public Task OnHog(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleHog(ctx, ct);

    /// <summary>Handles the CHPASS command (admin, DM only).</summary>
    [OnCommand("chpass", Prefix = "", DirectOnly = true)]
    public Task OnChpass(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleChpass(ctx, ct);

    /// <summary>Handles the CHUSER command (admin, DM only).</summary>
    [OnCommand("chuser", Prefix = "", DirectOnly = true)]
    public Task OnChuser(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleChuser(ctx, ct);

    /// <summary>Handles the CHCLASS command (admin, DM only).</summary>
    [OnCommand("chclass", Prefix = "", DirectOnly = true)]
    public Task OnChclass(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleChclass(ctx, ct);

    /// <summary>Handles the PUSH command (admin, DM only).</summary>
    [OnCommand("push", Prefix = "", DirectOnly = true)]
    public Task OnPush(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandlePush(ctx, ct);

    /// <summary>Handles the PAUSE command (admin, DM only).</summary>
    [OnCommand("pause", Prefix = "", DirectOnly = true)]
    public Task OnPause(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandlePause(ctx, ct);

    /// <summary>Handles the SILENT command (admin, DM only).</summary>
    [OnCommand("silent", Prefix = "", DirectOnly = true)]
    public Task OnSilent(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleSilent(ctx, ct);

    /// <summary>Handles the BACKUP command (admin, DM only).</summary>
    [OnCommand("backup", Prefix = "", DirectOnly = true)]
    public Task OnBackup(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleBackup(ctx, ct);

    /// <summary>Handles the RELOADDB command (admin, DM only).</summary>
    [OnCommand("reloaddb", Prefix = "", DirectOnly = true)]
    public Task OnReloaddb(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleReloaddb(ctx, ct);

    /// <summary>Handles the DIE command (admin, DM only).</summary>
    [OnCommand("die", Prefix = "", DirectOnly = true)]
    public Task OnDie(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleDie(ctx, ct);

    /// <summary>Handles the RESTART command (admin, DM only).</summary>
    [OnCommand("restart", Prefix = "", DirectOnly = true)]
    public Task OnRestart(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleRestart(ctx, ct);

    /// <summary>Handles the JUMP command (admin, DM only).</summary>
    [OnCommand("jump", Prefix = "", DirectOnly = true)]
    public Task OnJump(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleJump(ctx, ct);

    /// <summary>Handles the CLEARQ command (admin, DM only).</summary>
    [OnCommand("clearq", Prefix = "", DirectOnly = true)]
    public Task OnClearq(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleClearq(ctx, ct);

    /// <summary>Handles the REHASH command (admin, DM only).</summary>
    [OnCommand("rehash", Prefix = "", DirectOnly = true)]
    public Task OnRehash(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleRehash(ctx, ct);

    /// <summary>Handles the IRC command (admin, DM only).</summary>
    [OnCommand("irc", Prefix = "", DirectOnly = true)]
    public Task OnIrc(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleIrc(ctx, ct);

    /// <summary>Handles the TOPIC command (admin, DM only).</summary>
    [OnCommand("topic", Prefix = "", DirectOnly = true)]
    public Task OnTopic(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleTopic(ctx, ct);

    /// <summary>Handles the MOVE command (admin, DM only).</summary>
    [OnCommand("move", Prefix = "", DirectOnly = true)]
    public Task OnMove(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleMove(ctx, ct);

    /// <summary>Handles the PIT command (admin, DM only).</summary>
    [OnCommand("pit", Prefix = "", DirectOnly = true)]
    public Task OnPit(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandlePit(ctx, ct);

    /// <summary>Handles the FIGHT command (stub, DM only).</summary>
    [OnCommand("fight", Prefix = "", DirectOnly = true)]
    public Task OnFight(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleFight(ctx, ct);

    /// <summary>Handles the TELEPORT command (stub, DM only).</summary>
    [OnCommand("teleport", Prefix = "", DirectOnly = true)]
    public Task OnTeleport(CommandContext ctx, CancellationToken ct) =>
        _adminCommands.HandleTeleport(ctx, ct);

    // --- Channel events ---

    /// <summary>Handles a user joining the game channel.</summary>
    [OnEvent]
    public Task OnUserJoined(UserJoinedEvent evt, CancellationToken ct) =>
        _channelEvents.HandleJoin(evt, ct);

    /// <summary>Handles a user quitting IRC.</summary>
    [OnEvent]
    public Task OnUserQuit(UserQuitEvent evt, CancellationToken ct) =>
        _channelEvents.HandleQuit(evt, ct);

    /// <summary>Handles a user parting the game channel.</summary>
    [OnEvent]
    public Task OnUserParted(UserPartedEvent evt, CancellationToken ct) =>
        _channelEvents.HandlePart(evt, ct);

    /// <summary>Handles a nick change.</summary>
    [OnEvent]
    public Task OnNickChanged(NickChangedEvent evt, CancellationToken ct) =>
        _channelEvents.HandleNickChange(evt, ct);

    /// <summary>Handles a user being kicked from the channel.</summary>
    [OnEvent]
    public Task OnUserKicked(UserKickedEvent evt, CancellationToken ct) =>
        _channelEvents.HandleKick(evt, ct);

    // --- Message penalty ---

    /// <summary>Penalizes channel messages (PRIVMSG).</summary>
    [OnEvent]
    public Task OnChannelMessage(MessageEvent evt, CancellationToken ct) =>
        _messagePenalty.HandleChannelMessage(evt, ct);

    /// <summary>Penalizes channel notices.</summary>
    [OnEvent]
    public Task OnChannelNotice(NoticeEvent evt, CancellationToken ct) =>
        _messagePenalty.HandleChannelNotice(evt, ct);

    // --- Game tick ---

    /// <summary>Main game loop, equivalent to rpcheck() in the original.</summary>
    [OnInterval(Seconds = 3)]
    public async Task OnGameTick(CancellationToken ct)
    {
        _channelEvents.CheckSplits();
        await _gameClock.Tick(ct);
    }
}
