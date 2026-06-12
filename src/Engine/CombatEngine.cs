using Marv.Core;
using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Handles combat: collision fights, challenge opponents, and team battles.
/// </summary>
public sealed class CombatEngine
{
    private readonly PlayerRepository _players;
    private readonly IBot _bot;
    private readonly Random _rng;
    private readonly string _botNick;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new combat engine.</summary>
    public CombatEngine(PlayerRepository players, IBot bot, Random rng, IOptions<MarvConfiguration> marvConfig, IdleRpgConfig config, IChannelMessenger messenger)
    {
        _players = players;
        _bot = bot;
        _rng = rng;
        _botNick = marvConfig.Value.Nick;
        _config = config;
        _messenger = messenger;
    }

    /// <summary>Collision fight: triggered when two players land on the same tile.</summary>
    public async Task CollisionFight(string u, string opp, CancellationToken ct)
    {
        var outcome = ResolveCollisionFight(
            u, opp, _players[u]!, _players[opp]!,
            _botNick, _rng);
        ApplyCombatOutcome(outcome, _players[outcome.Attacker]!,
            outcome.Defender != _botNick ? _players[outcome.Defender] : null);
        await AnnounceCombatOutcome(outcome, "come upon", ct);
    }

    /// <summary>Challenge opponent: triggered on level-up or hourly for level 45+ players.</summary>
    public async Task ChallengeOpp(string u, CancellationToken ct)
    {
        var playerU = _players[u]!;
        if (playerU.Level < 25 && _rng.Next(4) >= 1) return;

        var opps = _players.OnlinePlayers.Where(p => p.Name != u).ToList();
        if (opps.Count == 0) return;

        var oppPlayer = opps[_rng.Next(opps.Count)];
        var opp = oppPlayer.Name;
        var isBotOpp = _rng.Next(opps.Count + 1) < 1;
        if (isBotOpp) opp = _botNick;

        var outcome = ResolveChallengeOpp(
            u, opp, playerU, isBotOpp ? null : _players[opp],
            isBotOpp, _botNick, _players.ToDictionary(), _rng);
        ApplyCombatOutcome(outcome, playerU,
            !isBotOpp ? _players[opp] : null);
        await AnnounceCombatOutcome(outcome, "challenged", ct);
    }

    /// <summary>Team battle: 6 nearest players to a random point, split into two teams of 3.</summary>
    public async Task TeamBattle(CancellationToken ct)
    {
        var outcome = ResolveTeamBattle(
            _players.OnlinePlayers.ToList(),
            _config.MapX, _config.MapY, _rng);
        if (outcome is null) return;
        var tb = outcome.Value;
        ApplyTeamBattleOutcome(tb);
        await AnnounceTeamBattleOutcome(tb, ct);
    }

    /// <summary>Resolves a collision fight without side effects.</summary>
    internal static CombatOutcome ResolveCollisionFight(
        string u, string opp, Player playerU, Player playerOpp,
        string primNick, Random rng)
    {
        var mySum = ItemCalculator.ItemSum(playerU, forBattle: true);
        var oppSum = ItemCalculator.ItemSum(playerOpp, forBattle: true);
        var myRoll = rng.NextInt64(Math.Max(1, mySum));
        var oppRoll = rng.NextInt64(Math.Max(1, oppSum));

        if (myRoll >= oppRoll)
        {
            var gain = Math.Max(7, playerOpp.Level / 4);
            var time = (long)(gain / 100.0 * playerU.Next);

            CriticalStrike? crit = null;
            ItemSteal? steal = null;

            if (rng.Next(35) < 1 && opp != primNick)
            {
                var csGain = (long)((5 + rng.Next(20)) / 100.0 * playerOpp.Next);
                crit = new CriticalStrike(opp, csGain);
            }
            else if (rng.Next(25) < 1 && opp != primNick && playerU.Level > 19)
            {
                var slot = ItemCalculator.RandomSlot(rng);
                if (playerOpp.Items[slot].Level > playerU.Items[slot].Level)
                    steal = new ItemSteal(slot, playerOpp.Items[slot], playerU.Items[slot]);
            }

            return new CombatOutcome(u, opp, true, myRoll, oppRoll, mySum, oppSum, time, crit, steal);
        }
        else
        {
            var gain = opp == primNick ? 10 : Math.Max(7, playerOpp.Level / 7);
            var time = (long)(gain / 100.0 * playerU.Next);
            return new CombatOutcome(u, opp, false, myRoll, oppRoll, mySum, oppSum, time, null, null);
        }
    }

    /// <summary>Resolves a challenge fight without side effects.</summary>
    internal static CombatOutcome ResolveChallengeOpp(
        string u, string opp, Player playerU, Player? playerOpp,
        bool isBotOpp, string primNick,
        IReadOnlyDictionary<string, Player> allPlayers, Random rng)
    {
        var mySum = ItemCalculator.ItemSum(playerU, forBattle: true);
        var oppSum = isBotOpp
            ? ItemCalculator.BotItemSum(allPlayers)
            : ItemCalculator.ItemSum(playerOpp!, forBattle: true);

        var myRoll = rng.NextInt64(Math.Max(1, mySum));
        var oppRoll = rng.NextInt64(Math.Max(1, oppSum));

        if (myRoll >= oppRoll)
        {
            var gain = isBotOpp ? 20 : Math.Max(7, playerOpp!.Level / 4);
            var time = (long)(gain / 100.0 * playerU.Next);

            CriticalStrike? crit = null;
            ItemSteal? steal = null;

            if (!isBotOpp)
            {
                var csFactor = playerU.Alignment switch
                {
                    Alignment.Good => 50,
                    Alignment.Evil => 20,
                    _ => 35,
                };

                if (rng.Next(csFactor) < 1)
                {
                    var csGain = (long)((5 + rng.Next(20)) / 100.0 * playerOpp!.Next);
                    crit = new CriticalStrike(opp, csGain);
                }
                else if (rng.Next(25) < 1 && playerU.Level > 19)
                {
                    var slot = ItemCalculator.RandomSlot(rng);
                    if (playerOpp!.Items[slot].Level > playerU.Items[slot].Level)
                        steal = new ItemSteal(slot, playerOpp.Items[slot], playerU.Items[slot]);
                }
            }

            return new CombatOutcome(u, opp, true, myRoll, oppRoll, mySum, oppSum, time, crit, steal);
        }
        else
        {
            var gain = isBotOpp ? 10 : Math.Max(7, playerOpp!.Level / 7);
            var time = (long)(gain / 100.0 * playerU.Next);
            return new CombatOutcome(u, opp, false, myRoll, oppRoll, mySum, oppSum, time, null, null);
        }
    }

    /// <summary>Resolves a team battle without side effects. Returns null if fewer than 6 online.</summary>
    internal static TeamBattleOutcome? ResolveTeamBattle(
        List<Player> online, int mapX, int mapY, Random rng)
    {
        if (online.Count < 6) return null;

        var x = rng.Next(mapX);
        var y = rng.Next(mapY);

        var withDistance = online.Select(p =>
        {
            var dx = (double)(p.X - x);
            var dy = (double)(p.Y - y);
            return (Player: p, R: Math.Sqrt(dx * dx + dy * dy), Phi: Math.Atan2(dy, dx));
        }).ToList();

        withDistance.Sort((a, b) => a.R.CompareTo(b.R));

        var maxR = withDistance[5].R;
        var candidates = withDistance.Where(w => w.R <= maxR).ToList();

        var selected = new List<(Player Player, double Phi)>();
        for (var i = 0; i < 6; i++)
        {
            var idx = rng.Next(candidates.Count);
            selected.Add((candidates[idx].Player, candidates[idx].Phi));
            candidates.RemoveAt(idx);
        }

        selected.Sort((a, b) => a.Phi.CompareTo(b.Phi));

        var rot = rng.Next(6);
        var rotated = new List<Player>(6);
        for (var i = 0; i < 6; i++)
            rotated.Add(selected[(i + rot) % 6].Player);

        var mySum = ItemCalculator.ItemSum(rotated[0], true)
                  + ItemCalculator.ItemSum(rotated[1], true)
                  + ItemCalculator.ItemSum(rotated[2], true);
        var oppSum = ItemCalculator.ItemSum(rotated[3], true)
                   + ItemCalculator.ItemSum(rotated[4], true)
                   + ItemCalculator.ItemSum(rotated[5], true);

        var gain = Math.Min(rotated[0].Next, Math.Min(rotated[1].Next, rotated[2].Next));
        gain = (long)(gain * 0.20);

        var myRoll = rng.NextInt64(Math.Max(1, mySum));
        var oppRoll = rng.NextInt64(Math.Max(1, oppSum));

        List<Player> team1 = [rotated[0], rotated[1], rotated[2]];
        List<Player> team2 = [rotated[3], rotated[4], rotated[5]];
        return new TeamBattleOutcome(team1, team2, myRoll >= oppRoll, gain, myRoll, oppRoll, mySum, oppSum, x, y);
    }

    /// <summary>Applies combat outcome mutations to player state.</summary>
    internal static void ApplyCombatOutcome(CombatOutcome outcome, Player attacker, Player? defender)
    {
        if (outcome.AttackerWon)
            attacker.Next -= outcome.TimeChange;
        else
            attacker.Next += outcome.TimeChange;

        if (outcome.Crit is { } crit && defender is not null)
            defender.Next += crit.Penalty;

        if (outcome.Steal is { } steal && defender is not null)
        {
            attacker.Items[steal.Slot] = steal.WinnerGets;
            defender.Items[steal.Slot] = steal.LoserGets;
        }
    }

    private async Task AnnounceCombatOutcome(CombatOutcome outcome, string verb, CancellationToken ct)
    {
        var u = outcome.Attacker;
        var opp = outcome.Defender;
        var attacker = _players[u];

        if (outcome.AttackerWon)
        {
            var wonVerb = verb == "come upon" ? "taken them in combat" : "in combat and won";
            await _messenger.LogAndSendToChannel(
                $"{u} [{outcome.AttackerRoll}/{outcome.AttackerSum}] has {verb} {opp} [{outcome.DefenderRoll}/{outcome.DefenderSum}] and {wonVerb}! {DurationFormatter.Format(outcome.TimeChange)} is removed from {u}'s clock.", ct);
        }
        else
        {
            var lostVerb = verb == "come upon" ? "been defeated in combat" : "in combat and lost";
            await _messenger.LogAndSendToChannel(
                $"{u} [{outcome.AttackerRoll}/{outcome.AttackerSum}] has {verb} {opp} [{outcome.DefenderRoll}/{outcome.DefenderSum}] and {lostVerb}! {DurationFormatter.Format(outcome.TimeChange)} is added to {u}'s clock.", ct);
        }

        if (attacker is not null)
            await _messenger.SendToChannel($"{u} reaches next level in {DurationFormatter.Format(attacker.Next)}.", ct);

        if (outcome.Crit is { } crit)
        {
            var defender = _players[crit.Target];
            await _messenger.LogAndSendToChannel(
                $"{u} has dealt {crit.Target} a Critical Strike! {DurationFormatter.Format(crit.Penalty)} is added to {crit.Target}'s clock.", ct);
            if (defender is not null)
                await _messenger.SendToChannel($"{crit.Target} reaches next level in {DurationFormatter.Format(defender.Next)}.", ct);
        }

        if (outcome.Steal is { } steal)
        {
            var typeName = steal.Slot.DisplayName();
            await _messenger.LogAndSendToChannel(
                $"In the fierce battle, {opp} dropped his level {steal.WinnerGets.Level} {typeName}! {u} picks it up, tossing his old level {steal.LoserGets.Level} {typeName} to {opp}.", ct);
        }
    }

    private static void ApplyTeamBattleOutcome(TeamBattleOutcome tb)
    {
        if (tb.Team1Won)
        {
            foreach (var p in tb.Team1)
                p.Next -= tb.TimeChange;
        }
        else
        {
            foreach (var p in tb.Team1)
                p.Next += tb.TimeChange;
        }
    }

    private async Task AnnounceTeamBattleOutcome(TeamBattleOutcome tb, CancellationToken ct)
    {
        var t1 = tb.Team1;
        var t2 = tb.Team2;
        var wonLost = tb.Team1Won ? "won" : "lost";
        var addRemove = tb.Team1Won ? "removed from" : "added to";
        await _messenger.LogAndSendToChannel(
            $"{t1[0].Name}, {t1[1].Name} and {t1[2].Name} [{tb.Team1Roll}/{tb.Team1Sum}] have team battled {t2[0].Name}, {t2[1].Name} and {t2[2].Name} [{tb.Team2Roll}/{tb.Team2Sum}] at [{tb.MapX},{tb.MapY}] and {wonLost}! {DurationFormatter.Format(tb.TimeChange)} is {addRemove} their clocks.", ct);
    }
}
