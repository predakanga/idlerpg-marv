using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Handles player movement on the map, including quest-directed movement
/// and collision detection for fights.
/// </summary>
public sealed class MovementEngine
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly CombatEngine _combat;
    private readonly EventEngine _events;
    private readonly IBot _bot;

    /// <summary>Creates a new movement engine.</summary>
    public MovementEngine(GameState state, IdleRpgConfig config, CombatEngine combat, EventEngine events, IBot bot)
    {
        _state = state;
        _config = config;
        _combat = combat;
        _events = events;
        _bot = bot;
    }

    private Task ChanMsg(string text, CancellationToken ct) =>
        (_state.SilentMode & 1) != 0
            ? Task.CompletedTask
            : _bot.SendMessageAsync(_config.BotChan, text, ct);

    private Task LoggedChanMsg(string text, CancellationToken ct)
    {
        _state.ModLog.Append(text);
        return ChanMsg(text, ct);
    }

    /// <summary>
    /// Moves all online players, handles quest movement, and triggers
    /// collision fights. Called once per tick, runs self_clock iterations.
    /// </summary>
    public async Task MovePlayers(CancellationToken ct)
    {
        if (_state.LastTime <= 1) return;

        var onlineCount = _state.Players.Values.Count(p => p.Online);
        if (onlineCount == 0) return;

        for (var i = 0; i < _config.SelfClock; i++)
        {
            var positions = new Dictionary<string, (string User, bool Battled)>();

            if (_state.Quest.State is QuestState.MovementStage1 or QuestState.MovementStage2)
            {
                await MoveWithQuest(onlineCount, positions, ct);
            }
            else
            {
                await MoveAllPlayers(onlineCount, positions, ct);
            }
        }
    }

    private async Task MoveAllPlayers(int onlineCount, Dictionary<string, (string User, bool Battled)> positions, CancellationToken ct)
    {
        foreach (var (name, player) in _state.Players)
        {
            if (!player.Online) continue;

            MovePlayer(player);

            var posKey = $"{player.X}:{player.Y}";
            if (positions.TryGetValue(posKey, out var existing) && !existing.Battled)
            {
                await CheckAdminBow(name, existing.User, ct);

                if (_state.Rng.Next(onlineCount) < 1)
                {
                    positions[posKey] = (existing.User, true);
                    await _combat.CollisionFight(name, existing.User, ct);
                }
            }
            else
            {
                positions[posKey] = (name, false);
            }

            await PickUpItems(name, player, ct);
        }
    }

    private async Task MoveWithQuest(int onlineCount, Dictionary<string, (string User, bool Battled)> positions, CancellationToken ct)
    {
        var quest = _state.Quest;
        var questers = new HashSet<string>(quest.Questers);

        // Check if all questers reached the current target
        var allReached = true;
        var target = quest.State == QuestState.MovementStage1 ? quest.P1 : quest.P2;
        foreach (var q in quest.Questers)
        {
            if (!_state.Players.TryGetValue(q, out var qp)) continue;
            if (qp.X != target[0] || qp.Y != target[1])
            {
                allReached = false;
                break;
            }
        }

        if (quest.State == QuestState.MovementStage1 && allReached)
        {
            quest.State = QuestState.MovementStage2;
            allReached = false;
        }
        else if (quest.State == QuestState.MovementStage2 && allReached)
        {
            var qNames = quest.Questers;
            await LoggedChanMsg($"{qNames[0]}, {qNames[1]}, {qNames[2]}, and {qNames[3]} have completed their journey! 25% of their burden is eliminated.", ct);

            foreach (var q in qNames)
            {
                if (_state.Players.TryGetValue(q, out var qp))
                    qp.Next = (long)(qp.Next * 0.75);
            }

            quest.Clear(_state.Clock.Now + 21600);
            return;
        }

        // Move non-questers normally
        foreach (var (name, player) in _state.Players)
        {
            if (!player.Online || questers.Contains(name)) continue;

            MovePlayer(player);

            var posKey = $"{player.X}:{player.Y}";
            if (positions.TryGetValue(posKey, out var existing) && !existing.Battled)
            {
                await CheckAdminBow(name, existing.User, ct);

                if (_state.Rng.Next(onlineCount) < 1)
                {
                    positions[posKey] = (existing.User, true);
                    await _combat.CollisionFight(name, existing.User, ct);
                }
            }
            else
            {
                positions[posKey] = (name, false);
            }

            await PickUpItems(name, player, ct);
        }

        // Move questers toward target
        target = quest.State == QuestState.MovementStage1 ? quest.P1 : quest.P2;
        foreach (var q in quest.Questers)
        {
            if (!_state.Players.TryGetValue(q, out var qp)) continue;

            if (_state.Rng.Next(100) < 1)
            {
                if (qp.X != target[0])
                    qp.X += qp.X < target[0] ? 1 : -1;
                if (qp.Y != target[1])
                    qp.Y += qp.Y < target[1] ? 1 : -1;
            }

            await PickUpItems(q, qp, ct);
        }
    }

    private async Task PickUpItems(string name, Player player, CancellationToken ct)
    {
        var posKey = $"{player.X}:{player.Y}";
        if (!_state.MapItems.TryGetValue(posKey, out var items)) return;

        for (var i = items.Count - 1; i >= 0; i--)
        {
            var mapItem = items[i];
            if (mapItem.Level.Level > player.Items[mapItem.Type].Level)
            {
                await _events.ExchangeItem(player, mapItem.Type, mapItem.Level, ct);
                items.RemoveAt(i);
            }
        }

        if (items.Count == 0)
            _state.MapItems.Remove(posKey);
    }

    private void MovePlayer(Player player)
    {
        player.X += _state.Rng.Next(3) - 1;
        player.Y += _state.Rng.Next(3) - 1;

        if (player.X > _config.MapX) player.X = 0;
        if (player.Y > _config.MapY) player.Y = 0;
        if (player.X < 0) player.X = _config.MapX;
        if (player.Y < 0) player.Y = _config.MapY;
    }

    private async Task CheckAdminBow(string player, string other, CancellationToken ct)
    {
        if (_state.Players.TryGetValue(other, out var otherP) &&
            otherP.IsAdmin &&
            _state.Players.TryGetValue(player, out var playerP) &&
            !playerP.IsAdmin &&
            _state.Rng.Next(100) < 1)
        {
            await ChanMsg($"{player} encounters {other} and bows humbly.", ct);
        }
    }
}
