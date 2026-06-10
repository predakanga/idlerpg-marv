using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Handles combat: collision fights, challenge opponents, and team battles.
/// </summary>
public sealed class CombatEngine
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;

    /// <summary>Creates a new combat engine.</summary>
    public CombatEngine(GameState state, IdleRpgConfig config, IBot bot)
    {
        _state = state;
        _config = config;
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
    /// Collision fight: triggered when two players land on the same tile.
    /// </summary>
    public async Task CollisionFight(string u, string opp, CancellationToken ct)
    {
        var playerU = _state.Players[u];
        var playerOpp = _state.Players[opp];
        var mySum = _state.ItemEngine.ItemSum(playerU, forBattle: true);
        var oppSum = _state.ItemEngine.ItemSum(playerOpp, forBattle: true);
        var myRoll = _state.Rng.NextInt64(Math.Max(1, mySum));
        var oppRoll = _state.Rng.NextInt64(Math.Max(1, oppSum));

        if (myRoll >= oppRoll)
        {
            var gain = Math.Max(7, playerOpp.Level / 4);
            var time = (long)(gain / 100.0 * playerU.Next);
            await LoggedChanMsg($"{u} [{myRoll}/{mySum}] has come upon {opp} [{oppRoll}/{oppSum}] and taken them in combat! {DurationFormatter.Format(time)} is removed from {u}'s clock.", ct);
            playerU.Next -= time;
            await ChanMsg($"{u} reaches next level in {DurationFormatter.Format(playerU.Next)}.", ct);

            // Critical strike chance
            if (_state.Rng.Next(35) < 1 && opp != _state.PrimNick)
            {
                var csGain = (long)((5 + _state.Rng.Next(20)) / 100.0 * playerOpp.Next);
                await LoggedChanMsg($"{u} has dealt {opp} a Critical Strike! {DurationFormatter.Format(csGain)} is added to {opp}'s clock.", ct);
                playerOpp.Next += csGain;
                await ChanMsg($"{opp} reaches next level in {DurationFormatter.Format(playerOpp.Next)}.", ct);
            }
            // Item steal chance (level 20+)
            else if (_state.Rng.Next(25) < 1 && opp != _state.PrimNick && playerU.Level > 19)
            {
                var slot = ItemEngine.RandomSlot(_state.Rng);
                var typeName = slot.DisplayName();
                if (playerOpp.Items[slot].Level > playerU.Items[slot].Level)
                {
                    await LoggedChanMsg($"In the fierce battle, {opp} dropped his level {playerOpp.Items[slot].Level} {typeName}! {u} picks it up, tossing his old level {playerU.Items[slot].Level} {typeName} to {opp}.", ct);
                    (playerU.Items[slot], playerOpp.Items[slot]) = (playerOpp.Items[slot], playerU.Items[slot]);
                }
            }
        }
        else
        {
            var gain = opp == _state.PrimNick ? 10 : Math.Max(7, playerOpp.Level / 7);
            var time = (long)(gain / 100.0 * playerU.Next);
            await LoggedChanMsg($"{u} [{myRoll}/{mySum}] has come upon {opp} [{oppRoll}/{oppSum}] and been defeated in combat! {DurationFormatter.Format(time)} is added to {u}'s clock.", ct);
            playerU.Next += time;
            await ChanMsg($"{u} reaches next level in {DurationFormatter.Format(playerU.Next)}.", ct);
        }
    }

    /// <summary>
    /// Challenge opponent: triggered on level-up or hourly for level 45+ players.
    /// </summary>
    public async Task ChallengeOpp(string u, CancellationToken ct)
    {
        var playerU = _state.Players[u];
        if (playerU.Level < 25 && _state.Rng.Next(4) >= 1) return;

        var opps = _state.Players.Keys.Where(k => _state.Players[k].Online && k != u).ToList();
        if (opps.Count == 0) return;

        var opp = opps[_state.Rng.Next(opps.Count)];
        var isBotOpp = _state.Rng.Next(opps.Count + 1) < 1;
        if (isBotOpp) opp = _state.PrimNick;

        var mySum = _state.ItemEngine.ItemSum(playerU, forBattle: true);
        var oppSum = isBotOpp
            ? _state.ItemEngine.BotItemSum(_state.Players)
            : _state.ItemEngine.ItemSum(_state.Players[opp], forBattle: true);

        var myRoll = _state.Rng.NextInt64(Math.Max(1, mySum));
        var oppRoll = _state.Rng.NextInt64(Math.Max(1, oppSum));

        if (myRoll >= oppRoll)
        {
            var gain = isBotOpp ? 20 : Math.Max(7, _state.Players[opp].Level / 4);
            var time = (long)(gain / 100.0 * playerU.Next);
            await LoggedChanMsg($"{u} [{myRoll}/{mySum}] has challenged {opp} [{oppRoll}/{oppSum}] in combat and won! {DurationFormatter.Format(time)} is removed from {u}'s clock.", ct);
            playerU.Next -= time;
            await ChanMsg($"{u} reaches next level in {DurationFormatter.Format(playerU.Next)}.", ct);

            if (!isBotOpp)
            {
                var csFactor = playerU.Alignment switch
                {
                    Alignment.Good => 50,
                    Alignment.Evil => 20,
                    _ => 35,
                };

                if (_state.Rng.Next(csFactor) < 1)
                {
                    var csGain = (long)((5 + _state.Rng.Next(20)) / 100.0 * _state.Players[opp].Next);
                    await LoggedChanMsg($"{u} has dealt {opp} a Critical Strike! {DurationFormatter.Format(csGain)} is added to {opp}'s clock.", ct);
                    _state.Players[opp].Next += csGain;
                    await ChanMsg($"{opp} reaches next level in {DurationFormatter.Format(_state.Players[opp].Next)}.", ct);
                }
                else if (_state.Rng.Next(25) < 1 && playerU.Level > 19)
                {
                    var slot = ItemEngine.RandomSlot(_state.Rng);
                    var typeName = slot.DisplayName();
                    if (_state.Players[opp].Items[slot].Level > playerU.Items[slot].Level)
                    {
                        await LoggedChanMsg($"In the fierce battle, {opp} dropped his level {_state.Players[opp].Items[slot].Level} {typeName}! {u} picks it up, tossing his old level {playerU.Items[slot].Level} {typeName} to {opp}.", ct);
                        (playerU.Items[slot], _state.Players[opp].Items[slot]) = (_state.Players[opp].Items[slot], playerU.Items[slot]);
                    }
                }
            }
        }
        else
        {
            var gain = isBotOpp ? 10 : Math.Max(7, _state.Players[opp].Level / 7);
            var time = (long)(gain / 100.0 * playerU.Next);
            await LoggedChanMsg($"{u} [{myRoll}/{mySum}] has challenged {opp} [{oppRoll}/{oppSum}] in combat and lost! {DurationFormatter.Format(time)} is added to {u}'s clock.", ct);
            playerU.Next += time;
            await ChanMsg($"{u} reaches next level in {DurationFormatter.Format(playerU.Next)}.", ct);
        }
    }

    /// <summary>
    /// Team battle: 6 nearest players to a random point, split into two teams of 3.
    /// </summary>
    public async Task TeamBattle(CancellationToken ct)
    {
        var online = _state.Players.Values.Where(p => p.Online).ToList();
        if (online.Count < 6) return;

        var x = _state.Rng.Next(_config.MapX);
        var y = _state.Rng.Next(_config.MapY);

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
            var idx = _state.Rng.Next(candidates.Count);
            selected.Add((candidates[idx].Player, candidates[idx].Phi));
            candidates.RemoveAt(idx);
        }

        selected.Sort((a, b) => a.Phi.CompareTo(b.Phi));

        var rot = _state.Rng.Next(6);
        var rotated = new List<Player>(6);
        for (var i = 0; i < 6; i++)
            rotated.Add(selected[(i + rot) % 6].Player);

        var mySum = _state.ItemEngine.ItemSum(rotated[0], true)
                  + _state.ItemEngine.ItemSum(rotated[1], true)
                  + _state.ItemEngine.ItemSum(rotated[2], true);
        var oppSum = _state.ItemEngine.ItemSum(rotated[3], true)
                   + _state.ItemEngine.ItemSum(rotated[4], true)
                   + _state.ItemEngine.ItemSum(rotated[5], true);

        var gain = Math.Min(rotated[0].Next, Math.Min(rotated[1].Next, rotated[2].Next));
        gain = (long)(gain * 0.20);

        var myRoll = _state.Rng.NextInt64(Math.Max(1, mySum));
        var oppRoll = _state.Rng.NextInt64(Math.Max(1, oppSum));

        if (myRoll >= oppRoll)
        {
            await LoggedChanMsg($"{rotated[0].Name}, {rotated[1].Name} and {rotated[2].Name} [{myRoll}/{mySum}] have team battled {rotated[3].Name}, {rotated[4].Name} and {rotated[5].Name} [{oppRoll}/{oppSum}] at [{x},{y}] and won! {DurationFormatter.Format(gain)} is removed from their clocks.", ct);
            rotated[0].Next -= gain;
            rotated[1].Next -= gain;
            rotated[2].Next -= gain;
        }
        else
        {
            await LoggedChanMsg($"{rotated[0].Name}, {rotated[1].Name} and {rotated[2].Name} [{myRoll}/{mySum}] have team battled {rotated[3].Name}, {rotated[4].Name} and {rotated[5].Name} [{oppRoll}/{oppSum}] at [{x},{y}] and lost! {DurationFormatter.Format(gain)} is added to their clocks.", ct);
            rotated[0].Next += gain;
            rotated[1].Next += gain;
            rotated[2].Next += gain;
        }
    }
}
