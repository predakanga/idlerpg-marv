namespace Marv.Plugins.IdleRpg.Models;

/// <summary>Describes the result of a 1v1 combat (collision or challenge).</summary>
public readonly record struct CombatOutcome(
    string Attacker,
    string Defender,
    bool AttackerWon,
    long AttackerRoll,
    long DefenderRoll,
    int AttackerSum,
    int DefenderSum,
    long TimeChange,
    CriticalStrike? Crit,
    ItemSteal? Steal);

/// <summary>A critical strike dealt to the loser.</summary>
public readonly record struct CriticalStrike(
    string Target,
    long Penalty);

/// <summary>An item stolen by the winner from the loser.</summary>
public readonly record struct ItemSteal(
    ItemSlot Slot,
    ItemLevel WinnerGets,
    ItemLevel LoserGets);

/// <summary>Describes the result of a 3v3 team battle.</summary>
public readonly record struct TeamBattleOutcome(
    List<Player> Team1,
    List<Player> Team2,
    bool Team1Won,
    long TimeChange,
    long Team1Roll,
    long Team2Roll,
    int Team1Sum,
    int Team2Sum,
    int MapX,
    int MapY);
