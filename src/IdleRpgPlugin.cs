using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Commands;
using Marv.Plugins.IdleRpg.Commands.Admin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Events;
using Marv.Plugins.IdleRpg.Handlers;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Marv.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg;

/// <summary>
/// IdleRPG game plugin for Marv. Players level up by idling in an IRC channel;
/// talking, changing nicks, parting, and quitting all incur time penalties.
/// </summary>
public class IdleRpgPlugin : MarvPlugin
{
    private readonly IdleRpgConfig _config;
    private readonly IOptionsMonitor<IdleRpgConfig> _configMonitor;

    // Player commands
    private readonly RegisterCommand _registerCommand;
    private readonly LoginCommand _loginCommand;
    private readonly LogoutCommand _logoutCommand;
    private readonly WhoamiCommand _whoamiCommand;
    private readonly NewpassCommand _newpassCommand;
    private readonly AlignCommand _alignCommand;
    private readonly RemovemeCommand _removemeCommand;
    private readonly QuestCommand _questCommand;
    private readonly StatusCommand _statusCommand;
    private readonly HelpCommand _helpCommand;
    private readonly InfoCommand _infoCommand;

    // Admin commands
    private readonly DelCommand _delCommand;
    private readonly DeloldCommand _deloldCommand;
    private readonly MkadminCommand _mkadminCommand;
    private readonly DeladminCommand _deladminCommand;
    private readonly HogCommand _hogCommand;
    private readonly ChpassCommand _chpassCommand;
    private readonly ChuserCommand _chuserCommand;
    private readonly ChclassCommand _chclassCommand;
    private readonly PushCommand _pushCommand;
    private readonly PauseCommand _pauseCommand;
    private readonly SilentCommand _silentCommand;
    private readonly BackupCommand _backupCommand;
    private readonly ReloaddbCommand _reloaddbCommand;
    private readonly DieCommand _dieCommand;
    private readonly RestartCommand _restartCommand;
    private readonly JumpCommand _jumpCommand;
    private readonly ClearqCommand _clearqCommand;
    private readonly RehashCommand _rehashCommand;
    private readonly IrcCommand _ircCommand;
    private readonly TopicCommand _topicCommand;
    private readonly MoveCommand _moveCommand;
    private readonly PitCommand _pitCommand;
    private readonly FightCommand _fightCommand;
    private readonly TeleportCommand _teleportCommand;

    // Event handlers
    private readonly JoinHandler _joinHandler;
    private readonly QuitHandler _quitHandler;
    private readonly PartHandler _partHandler;
    private readonly KickHandler _kickHandler;
    private readonly NickChangeHandler _nickChangeHandler;
    private readonly MessagePenaltyHandler _messagePenalty;

    private readonly GameClock _gameClock;

    /// <summary>
    /// Creates a new <see cref="IdleRpgPlugin"/> instance.
    /// </summary>
    public IdleRpgPlugin(
        IBot bot,
        IPluginActivator activator,
        ILoggerFactory loggerFactory,
        IOptionsMonitor<IdleRpgConfig> configMonitor,
        IOptions<MarvConfiguration> marvConfig)
        : base(bot, activator, loggerFactory)
    {
        _configMonitor = configMonitor;
        _config = configMonitor.CurrentValue;
        var botNick = marvConfig.Value.Nick;

        var clock = new SystemGameClock();
        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);
        var penaltyCalc = new PenaltyCalculator(levelCalc, _config.RpBase, _config.LimitPen);
        var rng = new Random();

        var playerStore = new TsvPlayerStore(_config.DbFile);
        var itemStore = new TsvItemStore(_config.ItemDbFile);

        var players = File.Exists(_config.DbFile) ? playerStore.Load() : [];
        var repo = new PlayerRepository(players);

        var mapItems = new MapItemManager(
            File.Exists(_config.ItemDbFile) ? itemStore.Load(clock.Now) : null);

        var passwords = new PasswordService();
        var modLog = new ModifierLog(_config.ModsFile);
        var messenger = new ChannelMessenger(bot, _config, modLog);
        var channelTracker = new ChannelTracker();
        var netsplitTracker = new NetsplitTracker();
        var eventTexts = EventTextLoader.Load(_config.EventsFile);

        // Engines
        var questEngine = new QuestEngine(repo, clock, levelCalc, rng, _config, messenger, eventTexts.Quests);
        var eventEngine = new EventEngine(repo, clock, rng, mapItems, _config, messenger, eventTexts.Calamities, eventTexts.Godsends);
        var combatEngine = new CombatEngine(repo, bot, rng, botNick, _config, messenger);
        var movementEngine = new MovementEngine(repo, clock, rng, mapItems, _config, combatEngine, eventEngine, messenger);

        // Game clock (owns tick bookkeeping)
        _gameClock = new GameClock(repo, clock, levelCalc, rng, mapItems, _config, bot, botNick, messenger, channelTracker, playerStore, eventEngine, combatEngine, movementEngine, questEngine);

        // Player commands
        _registerCommand = new RegisterCommand(repo, clock, rng, botNick, _config, bot, passwords, messenger, channelTracker);
        _loginCommand = new LoginCommand(repo, clock, _config, bot, passwords, messenger, channelTracker);
        _logoutCommand = new LogoutCommand(repo, questEngine, penaltyCalc, messenger);
        _whoamiCommand = new WhoamiCommand(repo, messenger);
        _newpassCommand = new NewpassCommand(repo, passwords, messenger);
        _alignCommand = new AlignCommand(repo, messenger);
        _removemeCommand = new RemovemeCommand(repo, messenger);
        _questCommand = new QuestCommand(questEngine, clock, _config, messenger);
        _statusCommand = new StatusCommand(repo, _config, messenger);
        _helpCommand = new HelpCommand(repo, _config, messenger);
        _infoCommand = new InfoCommand(repo, _registerCommand, _config, bot, messenger);

        // Wire tick callback to reset registration rate limiter
        _gameClock.OnTickStarted = _registerCommand.ResetLastReg;

        // Admin commands
        _delCommand = new DelCommand(repo, messenger);
        _deloldCommand = new DeloldCommand(repo, clock, messenger);
        _mkadminCommand = new MkadminCommand(repo, _config, messenger);
        _deladminCommand = new DeladminCommand(repo, _config, messenger);
        _hogCommand = new HogCommand(repo, eventEngine, messenger);
        _chpassCommand = new ChpassCommand(repo, passwords, messenger);
        _chuserCommand = new ChuserCommand(repo, messenger);
        _chclassCommand = new ChclassCommand(repo, messenger);
        _pushCommand = new PushCommand(repo, messenger);
        _pauseCommand = new PauseCommand(repo, _config, messenger);
        _silentCommand = new SilentCommand(repo, _config, messenger);
        _backupCommand = new BackupCommand(repo, clock, _config, messenger);
        _reloaddbCommand = new ReloaddbCommand(repo, _config, playerStore, messenger);
        _dieCommand = new DieCommand(repo, bot, playerStore, messenger);
        _restartCommand = new RestartCommand(repo, bot, playerStore, messenger);
        _jumpCommand = new JumpCommand(repo, bot, playerStore, messenger);
        _clearqCommand = new ClearqCommand(repo, bot, messenger);
        _rehashCommand = new RehashCommand(repo, messenger, () => _config.CopyFrom(_configMonitor.CurrentValue));
        _ircCommand = new IrcCommand(repo, bot, messenger);
        _topicCommand = new TopicCommand(repo, _config, bot, messenger);
        _moveCommand = new MoveCommand(repo, messenger);
        _pitCommand = new PitCommand(repo, combatEngine, messenger);
        _fightCommand = new FightCommand(repo, messenger);
        _teleportCommand = new TeleportCommand(repo, messenger);

        // Event handlers
        _joinHandler = new JoinHandler(repo, clock, _config, bot, messenger, channelTracker, netsplitTracker, _gameClock);
        _quitHandler = new QuitHandler(repo, clock, _config, bot, botNick, questEngine, penaltyCalc, channelTracker, netsplitTracker);
        _partHandler = new PartHandler(repo, questEngine, penaltyCalc, bot, channelTracker);
        _kickHandler = new KickHandler(repo, questEngine, penaltyCalc, bot, channelTracker);
        _nickChangeHandler = new NickChangeHandler(repo, bot, botNick, questEngine, penaltyCalc, channelTracker);
        _messagePenalty = new MessagePenaltyHandler(repo, clock, _config, bot, penaltyCalc, channelTracker);

        // Snapshot players that were online in the previous session for WHO-based
        // auto-login on reconnect, then clear their online flags.
        netsplitTracker.SnapshotOnlinePlayers(repo);
    }

    // --- Player commands ---

    /// <summary>Handles the REGISTER command (DM only, no prefix).</summary>
    [OnCommand("register", Prefix = "", DirectOnly = true)]
    public Task OnRegister(CommandContext ctx, CancellationToken ct) =>
        _registerCommand.Execute(ctx, ct);

    /// <summary>Handles the LOGIN command (DM only, no prefix).</summary>
    [OnCommand("login", Prefix = "", DirectOnly = true)]
    public Task OnLogin(CommandContext ctx, CancellationToken ct) =>
        _loginCommand.Execute(ctx, ct);

    /// <summary>Handles the LOGOUT command (DM only, no prefix).</summary>
    [OnCommand("logout", Prefix = "", DirectOnly = true)]
    public Task OnLogout(CommandContext ctx, CancellationToken ct) =>
        _logoutCommand.Execute(ctx, ct);

    /// <summary>Handles the WHOAMI command (DM only, no prefix).</summary>
    [OnCommand("whoami", Prefix = "", DirectOnly = true)]
    public Task OnWhoami(CommandContext ctx, CancellationToken ct) =>
        _whoamiCommand.Execute(ctx, ct);

    /// <summary>Handles the NEWPASS command (DM only, no prefix).</summary>
    [OnCommand("newpass", Prefix = "", DirectOnly = true)]
    public Task OnNewpass(CommandContext ctx, CancellationToken ct) =>
        _newpassCommand.Execute(ctx, ct);

    /// <summary>Handles the ALIGN command (DM only, no prefix).</summary>
    [OnCommand("align", Prefix = "", DirectOnly = true)]
    public Task OnAlign(CommandContext ctx, CancellationToken ct) =>
        _alignCommand.Execute(ctx, ct);

    /// <summary>Handles the REMOVEME command (DM only, no prefix).</summary>
    [OnCommand("removeme", Prefix = "", DirectOnly = true)]
    public Task OnRemoveme(CommandContext ctx, CancellationToken ct) =>
        _removemeCommand.Execute(ctx, ct);

    /// <summary>Handles the QUEST command (DM only, no prefix).</summary>
    [OnCommand("quest", Prefix = "", DirectOnly = true)]
    public Task OnQuest(CommandContext ctx, CancellationToken ct) =>
        _questCommand.Execute(ctx, ct);

    /// <summary>Handles the STATUS command (DM only, no prefix).</summary>
    [OnCommand("status", Prefix = "", DirectOnly = true)]
    public Task OnStatus(CommandContext ctx, CancellationToken ct) =>
        _statusCommand.Execute(ctx, ct);

    /// <summary>Handles the HELP command (DM only, no prefix).</summary>
    [OnCommand("help", Prefix = "", DirectOnly = true)]
    public Task OnHelp(CommandContext ctx, CancellationToken ct) =>
        _helpCommand.Execute(ctx, ct);

    /// <summary>Handles the INFO command (DM only, no prefix).</summary>
    [OnCommand("info", Prefix = "", DirectOnly = true)]
    public Task OnInfo(CommandContext ctx, CancellationToken ct) =>
        _infoCommand.Execute(ctx, ct);

    // --- Admin commands ---

    /// <summary>Handles the DEL command (admin, DM only).</summary>
    [OnCommand("del", Prefix = "", DirectOnly = true)]
    public Task OnDel(CommandContext ctx, CancellationToken ct) =>
        _delCommand.Execute(ctx, ct);

    /// <summary>Handles the DELOLD command (admin, DM only).</summary>
    [OnCommand("delold", Prefix = "", DirectOnly = true)]
    public Task OnDelold(CommandContext ctx, CancellationToken ct) =>
        _deloldCommand.Execute(ctx, ct);

    /// <summary>Handles the MKADMIN command (admin, DM only).</summary>
    [OnCommand("mkadmin", Prefix = "", DirectOnly = true)]
    public Task OnMkadmin(CommandContext ctx, CancellationToken ct) =>
        _mkadminCommand.Execute(ctx, ct);

    /// <summary>Handles the DELADMIN command (admin, DM only).</summary>
    [OnCommand("deladmin", Prefix = "", DirectOnly = true)]
    public Task OnDeladmin(CommandContext ctx, CancellationToken ct) =>
        _deladminCommand.Execute(ctx, ct);

    /// <summary>Handles the HOG command (admin, DM only).</summary>
    [OnCommand("hog", Prefix = "", DirectOnly = true)]
    public Task OnHog(CommandContext ctx, CancellationToken ct) =>
        _hogCommand.Execute(ctx, ct);

    /// <summary>Handles the CHPASS command (admin, DM only).</summary>
    [OnCommand("chpass", Prefix = "", DirectOnly = true)]
    public Task OnChpass(CommandContext ctx, CancellationToken ct) =>
        _chpassCommand.Execute(ctx, ct);

    /// <summary>Handles the CHUSER command (admin, DM only).</summary>
    [OnCommand("chuser", Prefix = "", DirectOnly = true)]
    public Task OnChuser(CommandContext ctx, CancellationToken ct) =>
        _chuserCommand.Execute(ctx, ct);

    /// <summary>Handles the CHCLASS command (admin, DM only).</summary>
    [OnCommand("chclass", Prefix = "", DirectOnly = true)]
    public Task OnChclass(CommandContext ctx, CancellationToken ct) =>
        _chclassCommand.Execute(ctx, ct);

    /// <summary>Handles the PUSH command (admin, DM only).</summary>
    [OnCommand("push", Prefix = "", DirectOnly = true)]
    public Task OnPush(CommandContext ctx, CancellationToken ct) =>
        _pushCommand.Execute(ctx, ct);

    /// <summary>Handles the PAUSE command (admin, DM only).</summary>
    [OnCommand("pause", Prefix = "", DirectOnly = true)]
    public Task OnPause(CommandContext ctx, CancellationToken ct) =>
        _pauseCommand.Execute(ctx, ct);

    /// <summary>Handles the SILENT command (admin, DM only).</summary>
    [OnCommand("silent", Prefix = "", DirectOnly = true)]
    public Task OnSilent(CommandContext ctx, CancellationToken ct) =>
        _silentCommand.Execute(ctx, ct);

    /// <summary>Handles the BACKUP command (admin, DM only).</summary>
    [OnCommand("backup", Prefix = "", DirectOnly = true)]
    public Task OnBackup(CommandContext ctx, CancellationToken ct) =>
        _backupCommand.Execute(ctx, ct);

    /// <summary>Handles the RELOADDB command (admin, DM only).</summary>
    [OnCommand("reloaddb", Prefix = "", DirectOnly = true)]
    public Task OnReloaddb(CommandContext ctx, CancellationToken ct) =>
        _reloaddbCommand.Execute(ctx, ct);

    /// <summary>Handles the DIE command (admin, DM only).</summary>
    [OnCommand("die", Prefix = "", DirectOnly = true)]
    public Task OnDie(CommandContext ctx, CancellationToken ct) =>
        _dieCommand.Execute(ctx, ct);

    /// <summary>Handles the RESTART command (admin, DM only).</summary>
    [OnCommand("restart", Prefix = "", DirectOnly = true)]
    public Task OnRestart(CommandContext ctx, CancellationToken ct) =>
        _restartCommand.Execute(ctx, ct);

    /// <summary>Handles the JUMP command (admin, DM only).</summary>
    [OnCommand("jump", Prefix = "", DirectOnly = true)]
    public Task OnJump(CommandContext ctx, CancellationToken ct) =>
        _jumpCommand.Execute(ctx, ct);

    /// <summary>Handles the CLEARQ command (admin, DM only).</summary>
    [OnCommand("clearq", Prefix = "", DirectOnly = true)]
    public Task OnClearq(CommandContext ctx, CancellationToken ct) =>
        _clearqCommand.Execute(ctx, ct);

    /// <summary>Handles the REHASH command (admin, DM only).</summary>
    [OnCommand("rehash", Prefix = "", DirectOnly = true)]
    public Task OnRehash(CommandContext ctx, CancellationToken ct) =>
        _rehashCommand.Execute(ctx, ct);

    /// <summary>Handles the IRC command (admin, DM only).</summary>
    [OnCommand("irc", Prefix = "", DirectOnly = true)]
    public Task OnIrc(CommandContext ctx, CancellationToken ct) =>
        _ircCommand.Execute(ctx, ct);

    /// <summary>Handles the TOPIC command (admin, DM only).</summary>
    [OnCommand("topic", Prefix = "", DirectOnly = true)]
    public Task OnTopic(CommandContext ctx, CancellationToken ct) =>
        _topicCommand.Execute(ctx, ct);

    /// <summary>Handles the MOVE command (admin, DM only).</summary>
    [OnCommand("move", Prefix = "", DirectOnly = true)]
    public Task OnMove(CommandContext ctx, CancellationToken ct) =>
        _moveCommand.Execute(ctx, ct);

    /// <summary>Handles the PIT command (admin, DM only).</summary>
    [OnCommand("pit", Prefix = "", DirectOnly = true)]
    public Task OnPit(CommandContext ctx, CancellationToken ct) =>
        _pitCommand.Execute(ctx, ct);

    /// <summary>Handles the FIGHT command (stub, DM only).</summary>
    [OnCommand("fight", Prefix = "", DirectOnly = true)]
    public Task OnFight(CommandContext ctx, CancellationToken ct) =>
        _fightCommand.Execute(ctx, ct);

    /// <summary>Handles the TELEPORT command (stub, DM only).</summary>
    [OnCommand("teleport", Prefix = "", DirectOnly = true)]
    public Task OnTeleport(CommandContext ctx, CancellationToken ct) =>
        _teleportCommand.Execute(ctx, ct);

    // --- Channel events ---

    /// <summary>Handles a user joining the game channel.</summary>
    [OnEvent]
    public Task OnUserJoined(UserJoinedEvent evt, CancellationToken ct) =>
        _joinHandler.Handle(evt, ct);

    /// <summary>Handles a user quitting IRC.</summary>
    [OnEvent]
    public Task OnUserQuit(UserQuitEvent evt, CancellationToken ct) =>
        _quitHandler.Handle(evt, ct);

    /// <summary>Handles a user parting the game channel.</summary>
    [OnEvent]
    public Task OnUserParted(UserPartedEvent evt, CancellationToken ct) =>
        _partHandler.Handle(evt, ct);

    /// <summary>Handles a nick change.</summary>
    [OnEvent]
    public Task OnNickChanged(NickChangedEvent evt, CancellationToken ct) =>
        _nickChangeHandler.Handle(evt, ct);

    /// <summary>Handles a user being kicked from the channel.</summary>
    [OnEvent]
    public Task OnUserKicked(UserKickedEvent evt, CancellationToken ct) =>
        _kickHandler.Handle(evt, ct);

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
        _quitHandler.CheckSplits();
        await _gameClock.Tick(ct);
    }
}
