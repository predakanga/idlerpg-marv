using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the QUEST command (query, not admin).</summary>
[HandlerGroup]
public sealed class QuestCommand
{
    private readonly QuestEngine _questEngine;
    private readonly IGameClock _clock;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public QuestCommand(QuestEngine questEngine, IGameClock clock, IdleRpgConfig config, IChannelMessenger messenger)
    {
        _questEngine = questEngine;
        _clock = clock;
        _config = config;
        _messenger = messenger;
    }

    /// <summary>Executes the QUEST command.</summary>
    [OnCommand("quest", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var quest = _questEngine.Quest;

        if (quest.State == QuestState.Inactive)
        {
            await _messenger.SendToUser(nick, "There is no active quest.", ct);
            return;
        }

        var questers = string.Join(", ", quest.Questers.Take(3)) + ", and " + quest.Questers[3];

        if (quest.State == QuestState.TimedActive)
        {
            var remaining = quest.QTime - _clock.Now;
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
}
