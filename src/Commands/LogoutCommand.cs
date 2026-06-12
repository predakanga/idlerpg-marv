using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the LOGOUT command.</summary>
public sealed class LogoutCommand
{
    private readonly GameState _state;
    private readonly QuestEngine _quest;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public LogoutCommand(GameState state, QuestEngine quest, PenaltyCalculator penaltyCalc, IChannelMessenger messenger)
    {
        _state = state;
        _quest = quest;
        _penaltyCalc = penaltyCalc;
        _messenger = messenger;
    }

    /// <summary>Executes the LOGOUT command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var player = _state.Players.FindByNick(nick);

        if (player is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        await _quest.QuestPenCheck(player.Name, ct);
        var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Logout, player.Level);
        player.PenLogout += pen;
        player.Next += pen;
        _state.Players.SetOffline(player.Name);
        await _messenger.NoticeUser(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for LOGOUT command.", ct);
    }
}
