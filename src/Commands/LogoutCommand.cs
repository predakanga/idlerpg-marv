using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the LOGOUT command.</summary>
[HandlerGroup]
public sealed class LogoutCommand
{
    private readonly PlayerRepository _players;
    private readonly QuestEngine _quest;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public LogoutCommand(PlayerRepository players, QuestEngine quest, PenaltyCalculator penaltyCalc, IChannelMessenger messenger)
    {
        _players = players;
        _quest = quest;
        _penaltyCalc = penaltyCalc;
        _messenger = messenger;
    }

    /// <summary>Executes the LOGOUT command.</summary>
    [OnCommand("logout", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var player = _players.FindByNick(nick);

        if (player is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        await _quest.QuestPenCheck(player.Name, ct);
        var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Logout, player.Level);
        player.PenLogout += pen;
        player.Next += pen;
        _players.SetOffline(player.Name);
        await _messenger.NoticeUser(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for LOGOUT command.", ct);
    }
}
