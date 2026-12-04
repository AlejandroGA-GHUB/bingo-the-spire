using System.Text.Json.Serialization;

namespace BingoTheSpire.Core.Events;

/// <summary>
/// Something that happened in the run, translated out of game types by the game adapter.
/// Detectors and the recorder only ever see these. Game enums arrive as their names
/// (e.g. "Elite", "Debuff"), never as numbers, because the numbers change between branches.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "t")]
[JsonDerivedType(typeof(RunAttached), nameof(RunAttached))]
[JsonDerivedType(typeof(RunEnded), nameof(RunEnded))]
[JsonDerivedType(typeof(GameSaved), nameof(GameSaved))]
[JsonDerivedType(typeof(ClaimResolved), nameof(ClaimResolved))]
[JsonDerivedType(typeof(ActEntered), nameof(ActEntered))]
[JsonDerivedType(typeof(RoomEntered), nameof(RoomEntered))]
[JsonDerivedType(typeof(CombatStarting), nameof(CombatStarting))]
[JsonDerivedType(typeof(CombatWon), nameof(CombatWon))]
[JsonDerivedType(typeof(CombatEnded), nameof(CombatEnded))]
[JsonDerivedType(typeof(SideTurnStarted), nameof(SideTurnStarted))]
[JsonDerivedType(typeof(SideTurnEnded), nameof(SideTurnEnded))]
[JsonDerivedType(typeof(PlayerTurnStarted), nameof(PlayerTurnStarted))]
[JsonDerivedType(typeof(CardPlayed), nameof(CardPlayed))]
[JsonDerivedType(typeof(CardDrawn), nameof(CardDrawn))]
[JsonDerivedType(typeof(CardDiscarded), nameof(CardDiscarded))]
[JsonDerivedType(typeof(CardExhausted), nameof(CardExhausted))]
[JsonDerivedType(typeof(CardGenerated), nameof(CardGenerated))]
[JsonDerivedType(typeof(EnergySpent), nameof(EnergySpent))]
[JsonDerivedType(typeof(Shuffled), nameof(Shuffled))]
[JsonDerivedType(typeof(BlockGained), nameof(BlockGained))]
[JsonDerivedType(typeof(DamageDealt), nameof(DamageDealt))]
[JsonDerivedType(typeof(DoomKilled), nameof(DoomKilled))]
[JsonDerivedType(typeof(DamageTaken), nameof(DamageTaken))]
[JsonDerivedType(typeof(HpChanged), nameof(HpChanged))]
[JsonDerivedType(typeof(PowerChanged), nameof(PowerChanged))]
[JsonDerivedType(typeof(OrbChanneled), nameof(OrbChanneled))]
[JsonDerivedType(typeof(OrbEvoked), nameof(OrbEvoked))]
[JsonDerivedType(typeof(PotionProcured), nameof(PotionProcured))]
[JsonDerivedType(typeof(PotionUsed), nameof(PotionUsed))]
[JsonDerivedType(typeof(PotionDiscarded), nameof(PotionDiscarded))]
[JsonDerivedType(typeof(ItemPurchased), nameof(ItemPurchased))]
[JsonDerivedType(typeof(GoldGained), nameof(GoldGained))]
[JsonDerivedType(typeof(RestHealed), nameof(RestHealed))]
[JsonDerivedType(typeof(RestSmithed), nameof(RestSmithed))]
[JsonDerivedType(typeof(RewardTaken), nameof(RewardTaken))]
[JsonDerivedType(typeof(Summoned), nameof(Summoned))]
public abstract record GameEvent
{
    /// <summary>Order of the event within the run, assigned when published.</summary>
    public long Seq { get; init; }

    /// <summary>Milliseconds since the run was attached, assigned when published.</summary>
    public long Ms { get; init; }

    /// <summary>Where in the run it happened, if known.</summary>
    public RunPosition? At { get; init; }

    /// <summary>
    /// The moment it happened, the same on every player's game in co-op: the game action it ran in,
    /// or the end of a fight. Null when there's no such shared moment. Two Lockout claims for one
    /// square from the same moment are a tie, and both players get the square (spec 4.3.2).
    /// </summary>
    public string? Moment { get; init; }
}

/// <param name="Act">0-based act index.</param>
/// <param name="ActFloor">Floor within the act.</param>
/// <param name="Floor">Floor counted across the whole run.</param>
/// <param name="Round">Combat round, only while a combat is running.</param>
public sealed record RunPosition(int Act, int ActFloor, int Floor, int? Round);

/// <summary>Who caused or received something. Players are told apart by <c>PlayerId</c>.</summary>
public static class CreatureKind
{
    public const string Player = "player";
    public const string Pet = "pet";
    public const string Enemy = "enemy";
    public const string Ally = "ally";
    public const string None = "none";
}

/// <param name="MaxHp">The player's Max HP when the mod attached, or 0 if unknown (older journals).</param>
public sealed record PlayerInfo(ulong PlayerId, string CharacterId, int MaxHp = 0);

// ---- Run and map -------------------------------------------------------------------------

/// <summary>The mod started following a run: a new run, or one loaded with Continue.</summary>
/// <param name="StartTime">
/// When the run was first started (the game's own value, kept across Continue), or 0 if unknown.
/// Seed and start time together tell runs apart, so a Continue finds its saved bingo progress.
/// </param>
public sealed record RunAttached(
    string Seed, string GameMode, bool IsCustom, int Ascension,
    IReadOnlyList<PlayerInfo> Players, ulong? LocalPlayerId, long StartTime = 0) : GameEvent;

/// <summary>The run is over: won, lost, or abandoned (abandoning counts as a loss).</summary>
public sealed record RunEnded(bool Victory, bool Abandoned) : GameEvent;

/// <summary>
/// The game saved the run (or, for a co-op client, reached the point where the host saves it).
/// Continue resumes from here, so it's the checkpoint bingo progress is restored to.
/// </summary>
public sealed record GameSaved : GameEvent;

public sealed record ActEntered(int ActIndex, string ActId) : GameEvent;

/// <param name="RoomType">"Monster", "Elite", "Boss", "Treasure", "Shop", "Event", "RestSite", …</param>
/// <param name="MapPoint">
/// The kind of map point the room is on: "Unknown" (a ? room), "Ancient" (the event that opens each
/// act), "Monster", "Shop", … Null if unknown (older journals).
/// </param>
public sealed record RoomEntered(string RoomType, string? RoomId, string? MapPoint = null) : GameEvent;

// ---- Combat flow -------------------------------------------------------------------------

public sealed record CombatStarting : GameEvent;

public sealed record CombatWon(string RoomType, string? EncounterId) : GameEvent;

public sealed record CombatEnded(string RoomType, string? EncounterId) : GameEvent;

/// <param name="Side">"Player" or "Enemy".</param>
public sealed record SideTurnStarted(string Side) : GameEvent;

public sealed record SideTurnEnded(string Side) : GameEvent;

public sealed record PlayerTurnStarted(ulong PlayerId) : GameEvent;

// ---- Cards -------------------------------------------------------------------------------

/// <param name="CardType">"Attack", "Skill", "Power", "Status", "Curse", …</param>
/// <param name="TargetKind">A <see cref="CreatureKind"/> value.</param>
/// <param name="CardName">The card's name as shown in game, if known.</param>
public sealed record CardPlayed(
    ulong PlayerId, string CardId, string CardType, int EnergySpent, int StarsSpent,
    bool IsAutoPlay, string TargetKind, string? CardName = null) : GameEvent;

public sealed record CardDrawn(ulong PlayerId, string CardId, bool FromHandDraw) : GameEvent;

public sealed record CardDiscarded(ulong PlayerId, string CardId) : GameEvent;

public sealed record CardExhausted(ulong PlayerId, string CardId, bool ByEthereal) : GameEvent;

public sealed record CardGenerated(ulong? PlayerId, string CardId) : GameEvent;

public sealed record EnergySpent(ulong PlayerId, string CardId, int Amount) : GameEvent;

public sealed record Shuffled(ulong PlayerId) : GameEvent;

// ---- Damage, Block, HP -------------------------------------------------------------------

// Player ids on creatures: a pet reports its owner, with kind "pet", so goals can count or skip pets.
// Creatures in a combat have a CombatId that is unique within that combat, so two enemies of the
// same kind (e.g. four Phantasmal Gardeners) can be told apart. Ids restart in every combat.

/// <param name="PlayerId">The player who gained Block, or whose pet did (see <c>CreatureKind</c>).</param>
/// <param name="Total">The creature's Block right after the gain, kept Block included. Missing in older journals.</param>
public sealed record BlockGained(ulong? PlayerId, string CreatureKind, uint? CombatId, int Amount, string? CardId, int? Total = null) : GameEvent;

/// <param name="DealerKind">A <see cref="CreatureKind"/> value; "none" for damage with no dealer, such as Poison.</param>
/// <param name="Overkill">Damage beyond what was needed to kill. 0 on an exact kill.</param>
/// <param name="TargetName">The target's name as shown in game, if known.</param>
/// <remarks>A card's effects (damage, Block, powers) arrive before its <see cref="CardPlayed"/>.</remarks>
public sealed record DamageDealt(
    ulong? DealerPlayerId, string DealerKind, string TargetKind, ulong? TargetPlayerId, string? TargetId, uint? TargetCombatId,
    int Unblocked, int Blocked, int Overkill, bool TargetDied, string? CardId, string? TargetName = null) : GameEvent;

/// <summary>An enemy killed by Doom (which kills outright, without dealing damage).</summary>
/// <param name="HpBefore">The enemy's HP just before Doom killed it.</param>
/// <param name="Doom">Doom on the enemy. Equal to <paramref name="HpBefore"/> on an exact kill.</param>
public sealed record DoomKilled(string? TargetId, uint? TargetCombatId, int HpBefore, int Doom, string? TargetName = null) : GameEvent;

public sealed record DamageTaken(ulong PlayerId, int Unblocked, int Blocked, string DealerKind) : GameEvent;

public sealed record HpChanged(ulong PlayerId, int Delta, int CurrentHp, int MaxHp) : GameEvent;

/// <param name="PowerType">"Buff", "Debuff" or "None".</param>
/// <param name="Delta">Change in amount (negative when reduced).</param>
/// <param name="PowerName">The power's name as shown in game, if known.</param>
/// <param name="OwnerName">The owner's name as shown in game, if known.</param>
public sealed record PowerChanged(
    string PowerId, string PowerType, int Delta, int Amount,
    string OwnerKind, ulong? OwnerPlayerId, string? OwnerId, uint? OwnerCombatId, ulong? ApplierPlayerId, string? CardId,
    string? PowerName = null, string? OwnerName = null) : GameEvent;

/// <summary>A player summoned their pet, or made it bigger (Necrobinder's Osty, or a modded pet).</summary>
/// <param name="Amount">Max HP the summon added.</param>
/// <param name="PetMaxHp">The pet's Max HP right after the summon: its size.</param>
public sealed record Summoned(ulong PlayerId, int Amount, int PetMaxHp) : GameEvent;

public sealed record OrbChanneled(ulong PlayerId, string OrbId) : GameEvent;

public sealed record OrbEvoked(ulong PlayerId, string OrbId) : GameEvent;

// ---- Items and economy -------------------------------------------------------------------

public sealed record PotionProcured(ulong PlayerId, string PotionId) : GameEvent;

public sealed record PotionUsed(ulong PlayerId, string PotionId) : GameEvent;

public sealed record PotionDiscarded(ulong PlayerId, string PotionId) : GameEvent;

/// <param name="ItemKind">Kind of shop entry (card, relic, potion, removal, …).</param>
public sealed record ItemPurchased(ulong PlayerId, string ItemKind, int Gold) : GameEvent;

/// <param name="Gold">Gold total now: after a gain, or as checked when entering a room (the game can't report losses).</param>
public sealed record GoldGained(ulong PlayerId, int Gold) : GameEvent;

public sealed record RestHealed(ulong PlayerId) : GameEvent;

public sealed record RestSmithed(ulong PlayerId) : GameEvent;

public sealed record RewardTaken(ulong PlayerId, string RewardKind) : GameEvent;

// ---- Bingo -------------------------------------------------------------------------------

/// <summary>
/// The authority's decision on a claim (the solo game, or the co-op host). Not a game event: it's
/// kept in the same stream so the journal replays results along with the events behind them.
/// </summary>
/// <param name="Order">The authority's numbering. Everyone applies results in this order.</param>
/// <param name="Accepted">False when the square was already taken (Lockout and Team).</param>
public sealed record ClaimResolved(long Order, int Square, string GoalId, ulong PlayerId, bool Accepted, string Evidence) : GameEvent;
