using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Handlers;
using Marv.Plugins.IdleRpg.Models;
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
    private readonly GameState _state;
    private readonly PlayerCommandHandlers _playerCommands;

    /// <summary>
    /// Creates a new <see cref="IdleRpgPlugin"/> instance.
    /// </summary>
    public IdleRpgPlugin(
        IBot bot,
        IPluginActivator activator,
        ILoggerFactory loggerFactory,
        IOptions<IdleRpgConfig> config)
        : base(bot, activator, loggerFactory)
    {
        _config = config.Value;

        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);
        var penaltyEngine = new PenaltyEngine(levelCalc, _config.RpBase, _config.LimitPen);
        var itemEngine = new ItemEngine(bot.Self.Nick);

        _state = new GameState
        {
            LevelCalc = levelCalc,
            PenaltyEngine = penaltyEngine,
            ItemEngine = itemEngine,
            SilentMode = _config.SilentMode,
            PrimNick = bot.Self.Nick,
        };

        _playerCommands = new PlayerCommandHandlers(_state, _config, bot);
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
}
