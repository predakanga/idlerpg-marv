using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Handles player movement on the map, including quest-directed movement
/// and collision detection for fights.
/// </summary>
public sealed class MovementEngine
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly Random _rng;
    private readonly MapItemManager _mapItems;
    private readonly IdleRpgConfig _config;
    private readonly CombatEngine _combat;
    private readonly EventEngine _events;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new movement engine.</summary>
    public MovementEngine(
        PlayerRepository players,
        IGameClock clock,
        Random rng,
        MapItemManager mapItems,
        IdleRpgConfig config,
        CombatEngine combat,
        EventEngine events,
        IChannelMessenger messenger)
    {
        _players = players;
        _clock = clock;
        _rng = rng;
        _mapItems = mapItems;
        _config = config;
        _combat = combat;
        _events = events;
        _messenger = messenger;
    }

    /// <summary>
    /// Moves all online players, handles quest movement, and triggers
    /// collision fights. Called once per tick, runs self_clock iterations.
    /// </summary>
    public async Task MovePlayers(Quest quest, CancellationToken ct)
    {
        var onlineCount = _players.OnlineCount;
        if (onlineCount == 0) return;

        for (var i = 0; i < _config.SelfClock; i++)
        {
            var positions = new Dictionary<string, (string User, bool Battled)>();

            if (quest.State is QuestState.MovementStage1 or QuestState.MovementStage2)
            {
                await MoveWithQuest(quest, onlineCount, positions, ct);
            }
            else
            {
                await MoveAndProcess(
                    _players.OnlinePlayers.Select(p => (p.Name, p)),
                    positions, onlineCount, ct);
            }
        }
    }

    /// <summary>Returns a new position after one random step with wrapping.</summary>
    internal static (int X, int Y) Step(int x, int y, int mapX, int mapY, Random rng)
    {
        x += rng.Next(3) - 1;
        y += rng.Next(3) - 1;

        if (x > mapX) x = 0;
        if (y > mapY) y = 0;
        if (x < 0) x = mapX;
        if (y < 0) y = mapY;

        return (x, y);
    }

    private async Task MoveAndProcess(
        IEnumerable<(string Name, Player Player)> players,
        Dictionary<string, (string User, bool Battled)> positions,
        int onlineCount,
        CancellationToken ct)
    {
        foreach (var (name, player) in players)
        {
            (player.X, player.Y) = Step(player.X, player.Y, _config.MapX, _config.MapY, _rng);

            var posKey = $"{player.X}:{player.Y}";
            if (positions.TryGetValue(posKey, out var existing) && !existing.Battled)
            {
                await CheckAdminBow(name, existing.User, ct);

                if (_rng.Next(onlineCount) < 1)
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

    private async Task MoveWithQuest(Quest quest, int onlineCount, Dictionary<string, (string User, bool Battled)> positions, CancellationToken ct)
    {
        var questers = new HashSet<string>(quest.Questers);

        var allReached = true;
        var target = quest.State == QuestState.MovementStage1 ? quest.P1 : quest.P2;
        foreach (var q in quest.Questers)
        {
            if (_players[q] is not { } qp) continue;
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
            await _messenger.LogAndSendToChannel($"{qNames[0]}, {qNames[1]}, {qNames[2]}, and {qNames[3]} have completed their journey! 25% of their burden is eliminated.", ct);

            foreach (var q in qNames)
            {
                if (_players[q] is { } qp)
                    qp.Next = (long)(qp.Next * 0.75);
            }

            quest.Clear(_clock.Now + 21600);
            return;
        }

        await MoveAndProcess(
            _players.OnlinePlayers.Where(p => !questers.Contains(p.Name)).Select(p => (p.Name, p)),
            positions, onlineCount, ct);

        target = quest.State == QuestState.MovementStage1 ? quest.P1 : quest.P2;
        foreach (var q in quest.Questers)
        {
            if (_players[q] is not { } qp) continue;

            if (_rng.Next(100) < 1)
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
        var items = _mapItems.GetAt(player.X, player.Y);
        if (items is null) return;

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
            _mapItems.CleanupEmpty(player.X, player.Y);
    }

    private async Task CheckAdminBow(string player, string other, CancellationToken ct)
    {
        if (_players[other] is { IsAdmin: true } &&
            _players[player] is { IsAdmin: false } &&
            _rng.Next(100) < 1)
        {
            await _messenger.SendToChannel($"{player} encounters {other} and bows humbly.", ct);
        }
    }
}
