/// <summary>
/// Names of the animation events that skill clips fire (OnSkillAnimEvent(name)). Skill code switches on these
/// constants, never on raw strings. Clips store the name as text, so every name a clip uses must be listed here;
/// Tools > Decked-Out > Validate Skill Events checks every clip against All.
/// Shared names (Recovery, Strike, Launch, Tick) are reused by many skills; the rest belong to one skill each.
/// </summary>
public static class SkillEvents
{
    public const string ArmorExplodes = "ArmorExplodes";
    public const string ArmorForms = "ArmorForms";
    public const string ArmorShatters = "ArmorShatters";
    public const string AttackConnects = "AttackConnects";
    public const string BeamFires = "BeamFires";
    public const string BeamOpens = "BeamOpens";
    public const string BeamTick = "BeamTick";
    public const string BladeConnects = "BladeConnects";
    public const string Bloom = "Bloom";
    public const string BoltStrikes = "BoltStrikes";
    public const string BoulderRises = "BoulderRises";
    public const string Brace = "Brace";
    /// <summary>Sent by a projectile SkillObject to its tome each time it bounces off a wall (Echo retargets).</summary>
    public const string Bounce = "Bounce";
    public const string BubbleLaunched = "BubbleLaunched";
    public const string Burst = "Burst";
    public const string ChainsWrap = "ChainsWrap";
    public const string ChargeUp = "ChargeUp";
    public const string CloudForms = "CloudForms";
    public const string CoilPlanted = "CoilPlanted";
    public const string CrystalForms = "CrystalForms";
    public const string CrystalPierces = "CrystalPierces";
    public const string CurseTakesHold = "CurseTakesHold";
    public const string Dash = "Dash";
    public const string DrainTick = "DrainTick";
    public const string EnergyReturned = "EnergyReturned";
    public const string Exhaustion = "Exhaustion";
    public const string Explosion = "Explosion";
    public const string FadeOut = "FadeOut";
    public const string FinishingBlow = "FinishingBlow";
    public const string FissureErupts = "FissureErupts";
    public const string FissureOpens = "FissureOpens";
    public const string FlamesFade = "FlamesFade";
    public const string FlamesIgnite = "FlamesIgnite";
    public const string FlyingTick = "FlyingTick";
    public const string FrostStrikes = "FrostStrikes";
    public const string GlidingTick = "GlidingTick";
    public const string GroundRumbles = "GroundRumbles";
    public const string GustReleased = "GustReleased";
    public const string HealPulse = "HealPulse";
    public const string HealTick = "HealTick";
    public const string Holding = "Holding";
    public const string HoldingCharge = "HoldingCharge";
    public const string IceForms = "IceForms";
    public const string IceMelts = "IceMelts";
    public const string IcicleLaunches = "IcicleLaunches";
    public const string Kick = "Kick";
    public const string KickLands = "KickLands";
    public const string Land = "Land";
    public const string Launch = "Launch";
    public const string LiftOff = "LiftOff";
    public const string LineSplitsOut = "LineSplitsOut";
    public const string LockOn = "LockOn";
    public const string MeteorCalled = "MeteorCalled";
    public const string PhaseBackIn = "PhaseBackIn";
    public const string PhaseOut = "PhaseOut";
    public const string Punch = "Punch";
    public const string RainTick = "RainTick";
    public const string Recoil = "Recoil";
    public const string Recovery = "Recovery";
    public const string Riposte = "Riposte";
    public const string RootsDigIn = "RootsDigIn";
    public const string RootsPullOut = "RootsPullOut";
    public const string SandSpreads = "SandSpreads";
    public const string Shock = "Shock";
    public const string Shockwave = "Shockwave";
    public const string Shot = "Shot";
    public const string SlagWaveReleased = "SlagWaveReleased";
    public const string SphereReleased = "SphereReleased";
    public const string SpiritStrikes = "SpiritStrikes";
    public const string SpiritSummoned = "SpiritSummoned";
    public const string SporesReleased = "SporesReleased";
    public const string Stab = "Stab";
    public const string SteamBlast = "SteamBlast";
    public const string StreamBurstsOut = "StreamBurstsOut";
    public const string StreamReleased = "StreamReleased";
    public const string Strike = "Strike";
    public const string TethersLatch = "TethersLatch";
    public const string Throw = "Throw";
    public const string Tick = "Tick";
    public const string TornadoForms = "TornadoForms";
    public const string Toss = "Toss";
    public const string VinesLatchOn = "VinesLatchOn";
    public const string WallRises = "WallRises";
    public const string WallShatters = "WallShatters";
    public const string WaveRises = "WaveRises";
    public const string WindupDone = "WindupDone";
    public const string Yank = "Yank";
    public const string Zap = "Zap";

    /// <summary>Every name above, for the editor check that validates clip events.</summary>
    public static readonly string[] All =
    {
        ArmorExplodes, ArmorForms, ArmorShatters, AttackConnects, BeamFires, BeamOpens,
        BeamTick, BladeConnects, Bloom, BoltStrikes, Bounce, BoulderRises, Brace,
        BubbleLaunched, Burst, ChainsWrap, ChargeUp, CloudForms, CoilPlanted,
        CrystalForms, CrystalPierces, CurseTakesHold, Dash, DrainTick, EnergyReturned,
        Exhaustion, Explosion, FadeOut, FinishingBlow, FissureErupts, FissureOpens,
        FlamesFade, FlamesIgnite, FlyingTick, FrostStrikes, GlidingTick, GroundRumbles,
        GustReleased, HealPulse, HealTick, Holding, HoldingCharge, IceForms,
        IceMelts, IcicleLaunches, Kick, KickLands, Land, Launch,
        LiftOff, LineSplitsOut, LockOn, MeteorCalled, PhaseBackIn, PhaseOut,
        Punch, RainTick, Recoil, Recovery, Riposte, RootsDigIn,
        RootsPullOut, SandSpreads, Shock, Shockwave, Shot, SlagWaveReleased,
        SphereReleased, SpiritStrikes, SpiritSummoned, SporesReleased, Stab, SteamBlast,
        StreamBurstsOut, StreamReleased, Strike, TethersLatch, Throw, Tick,
        TornadoForms, Toss, VinesLatchOn, WallRises, WallShatters, WaveRises,
        WindupDone, Yank, Zap,
    };
}
