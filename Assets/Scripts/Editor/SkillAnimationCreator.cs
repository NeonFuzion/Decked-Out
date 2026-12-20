using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Tools > Decked-Out > Create Skill Animations: creates a placeholder clip for every skill clip in the design doc
/// (ImpaleCast, GlideLoop, ...) with its OnSkillAnimEvent keyframes at windup-based times, and adds each one as a
/// state of the same name on the Player's Animator (base layer). Clips have no visuals yet: add sprite keys to them
/// and move the events to the right frames. Existing clips and states are never overwritten.
/// </summary>
public static class SkillAnimationCreator
{
    const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";
    const string ClipFolder = "Assets/Animations/Player/Skills";

    readonly struct Ev { public readonly float time; public readonly string name; public Ev(float t, string n) { time = t; name = n; } }

    class Clip
    {
        public readonly string skill, name; public readonly bool loop; public readonly float length; public readonly Ev[] events;
        public Clip(string skill, string name, bool loop, float length, Ev[] events) { this.skill = skill; this.name = name; this.loop = loop; this.length = length; this.events = events; }
        /// <summary>Each skill's clips live in a folder named after the skill.</summary>
        public string Path => $"{ClipFolder}/{skill}/{name}.anim";
    }

    static Ev E(float time, string name) => new (time, name);

    static readonly Clip[] Clips =
    {
        new Clip("Impale", "ImpaleCast", false, 1.0f, new Ev[] { E(0.3f, "CrystalForms"), E(0.5f, "CrystalPierces"), E(0.7f, "Kick"), E(0.95f, "Recovery") }),
        new Clip("Icicannon", "IcicannonCast", false, 0.8f, new Ev[] { E(0.5f, "IcicleLaunches"), E(0.75f, "Recovery") }),
        new Clip("Frostbite", "FrostbiteCast", false, 0.45f, new Ev[] { E(0.15f, "FrostStrikes"), E(0.4f, "Recovery") }),
        new Clip("Shrapnel", "ShrapnelCast", false, 1.0f, new Ev[] { E(0.5f, "WallRises"), E(0.7f, "WallShatters"), E(0.95f, "Recovery") }),
        new Clip("Glide", "GlideCast", false, 0.2f, new Ev[] { E(0.15f, "IceForms") }),
        new Clip("Glide", "GlideLoop", true, 0.3f, new Ev[] { E(0.15f, "GlidingTick") }),
        new Clip("Glide", "GlideEnd", false, 0.35f, new Ev[] { E(0.05f, "IceMelts"), E(0.3f, "Recovery") }),
        new Clip("Refract", "RefractCast", false, 0.6f, new Ev[] { E(0.3f, "ArmorForms"), E(0.55f, "Recovery") }),
        new Clip("Quicksand", "QuicksandCast", false, 0.6f, new Ev[] { E(0.3f, "SandSpreads"), E(0.55f, "Recovery") }),
        new Clip("Earthquake", "EarthquakeCast", false, 1.0f, new Ev[] { E(0.5f, "FissureOpens"), E(0.7f, "FissureErupts"), E(0.95f, "Recovery") }),
        new Clip("Fortify", "FortifyCast", false, 0.8f, new Ev[] { E(0.5f, "ArmorForms"), E(0.75f, "Recovery") }),
        new Clip("Catapult", "CatapultCast", false, 0.8f, new Ev[] { E(0.3f, "BoulderRises"), E(0.5f, "Throw"), E(0.75f, "Recovery") }),
        new Clip("Belch", "BelchCast", false, 0.8f, new Ev[] { E(0.3f, "GroundRumbles"), E(0.5f, "StreamBurstsOut"), E(0.75f, "Recovery") }),
        new Clip("Erosion", "ErosionCast", false, 0.45f, new Ev[] { E(0.15f, "StreamReleased"), E(0.4f, "Recovery") }),
        new Clip("Aeroslash", "AeroslashCast", false, 0.45f, new Ev[] { E(0.15f, "BladeConnects"), E(0.4f, "Recovery") }),
        new Clip("Whirlwind", "WhirlwindCast", false, 0.6f, new Ev[] { E(0.3f, "TornadoForms"), E(0.55f, "Recovery") }),
        new Clip("Gale", "GaleCast", false, 0.45f, new Ev[] { E(0.15f, "GustReleased"), E(0.4f, "Recovery") }),
        new Clip("Levitate", "LevitateCast", false, 0.55f, new Ev[] { E(0.5f, "LiftOff") }),
        new Clip("Levitate", "LevitateLoop", true, 0.5f, new Ev[] { E(0.25f, "FlyingTick") }),
        new Clip("Levitate", "LevitateEnd", false, 0.35f, new Ev[] { E(0.05f, "Land"), E(0.3f, "Recovery") }),
        new Clip("Steamjet", "SteamjetCast", false, 0.8f, new Ev[] { E(0.3f, "SteamBlast"), E(0.5f, "Recoil"), E(0.75f, "Recovery") }),
        new Clip("Fireworks", "FireworksCast", false, 1.0f, new Ev[] { E(0.3f, "Explosion"), E(0.42f, "Explosion"), E(0.54f, "Explosion"), E(0.66f, "Explosion"), E(0.78f, "Explosion"), E(0.95f, "Recovery") }),
        new Clip("Eruption", "EruptionCast", false, 1.0f, new Ev[] { E(0.5f, "SlagWaveReleased"), E(0.7f, "Exhaustion"), E(0.95f, "Recovery") }),
        new Clip("Cauterize", "CauterizeCast", false, 0.6f, new Ev[] { E(0.3f, "Stab"), E(0.55f, "Recovery") }),
        new Clip("Bombard", "BombardCast", false, 0.76f, new Ev[] { E(0.3f, "MeteorCalled"), E(0.42f, "MeteorCalled"), E(0.54f, "MeteorCalled"), E(0.71f, "Recovery") }),
        new Clip("Wildfire", "WildfireCast", false, 0.8f, new Ev[] { E(0.5f, "Toss"), E(0.75f, "Recovery") }),
        new Clip("Comet", "CometCast", false, 0.55f, new Ev[] { E(0.5f, "FlamesIgnite") }),
        new Clip("Comet", "CometDash", false, 0.3f, new Ev[] { E(0.05f, "Launch"), E(0.25f, "Strike") }),
        new Clip("Comet", "CometEnd", false, 0.35f, new Ev[] { E(0.05f, "FlamesFade"), E(0.3f, "Recovery") }),
        new Clip("Ionize", "IonizeCast", false, 0.45f, new Ev[] { E(0.15f, "BeamFires"), E(0.4f, "Recovery") }),
        new Clip("Smite", "SmiteCast", false, 0.6f, new Ev[] { E(0.3f, "BoltStrikes"), E(0.55f, "Recovery") }),
        new Clip("Discharge", "DischargeCast", false, 0.6f, new Ev[] { E(0.3f, "Burst"), E(0.55f, "Recovery") }),
        new Clip("TeslaCoil", "TeslaCoilCast", false, 0.6f, new Ev[] { E(0.3f, "CoilPlanted"), E(0.55f, "Recovery") }),
        new Clip("Defibrillate", "DefibrillateCast", false, 0.32f, new Ev[] { E(0.02f, "Shock"), E(0.27f, "Recovery") }),
        new Clip("Reroute", "RerouteCast", false, 0.2f, new Ev[] { E(0.15f, "ChargeUp") }),
        new Clip("Reroute", "RerouteLoop", true, 0.1f, new Ev[] { E(0.05f, "HoldingCharge") }),
        new Clip("Reroute", "RerouteRelease", false, 0.35f, new Ev[] { E(0.05f, "Shockwave"), E(0.3f, "Recovery") }),
        new Clip("Tsunami", "TsunamiCast", false, 0.6f, new Ev[] { E(0.3f, "WaveRises"), E(0.55f, "Recovery") }),
        new Clip("Cleanse", "CleanseCast", false, 0.6f, new Ev[] { E(0.3f, "CloudForms"), E(0.55f, "Recovery") }),
        new Clip("Riptide", "RiptideCast", false, 0.2f, new Ev[] { E(0.15f, "TethersLatch") }),
        new Clip("Riptide", "RiptideHold", true, 0.1f, new Ev[] { E(0.05f, "Holding") }),
        new Clip("Riptide", "RiptidePull", false, 0.35f, new Ev[] { E(0.05f, "Yank"), E(0.3f, "Recovery") }),
        new Clip("Bubble", "BubbleCast", false, 0.6f, new Ev[] { E(0.3f, "BubbleLaunched"), E(0.55f, "Recovery") }),
        new Clip("Acidify", "AcidifyCast", false, 0.6f, new Ev[] { E(0.3f, "Burst"), E(0.55f, "Recovery") }),
        new Clip("Snipe", "SnipeCast", false, 0.32f, new Ev[] { E(0.02f, "Shot"), E(0.27f, "Recovery") }),
        new Clip("Synthesize", "SynthesizeCast", false, 0.6f, new Ev[] { E(0.3f, "SpiritSummoned"), E(0.55f, "Recovery") }),
        new Clip("Infect", "InfectCast", false, 0.6f, new Ev[] { E(0.3f, "SporesReleased"), E(0.55f, "Recovery") }),
        new Clip("Ingrain", "IngrainCast", false, 0.35f, new Ev[] { E(0.3f, "RootsDigIn") }),
        new Clip("Ingrain", "IngrainLoop", true, 0.5f, new Ev[] { E(0.25f, "HealTick") }),
        new Clip("Ingrain", "IngrainEnd", false, 0.35f, new Ev[] { E(0.05f, "RootsPullOut"), E(0.3f, "Recovery") }),
        new Clip("Nourish", "NourishCast", false, 0.32f, new Ev[] { E(0.02f, "Bloom"), E(0.27f, "Recovery") }),
        new Clip("Recycle", "RecycleCast", false, 0.6f, new Ev[] { E(0.3f, "EnergyReturned"), E(0.55f, "Recovery") }),
        new Clip("Siphon", "SiphonCast", false, 0.35f, new Ev[] { E(0.3f, "VinesLatchOn") }),
        new Clip("Siphon", "SiphonLoop", true, 0.3f, new Ev[] { E(0.15f, "DrainTick") }),
        new Clip("Siphon", "SiphonEnd", false, 0.1f, new Ev[] { E(0.05f, "Recovery") }),
        new Clip("Barrage", "BarrageCast", false, 0.35f, new Ev[] { E(0.3f, "WindupDone") }),
        new Clip("Barrage", "BarrageLoop", true, 0.15f, new Ev[] { E(0.075f, "Punch") }),
        new Clip("Barrage", "BarrageEnd", false, 0.1f, new Ev[] { E(0.05f, "Recovery") }),
        new Clip("Cripple", "CrippleCast", false, 0.6f, new Ev[] { E(0.3f, "KickLands"), E(0.55f, "Recovery") }),
        new Clip("Parry", "ParryBrace", false, 0.07f, new Ev[] { E(0.02f, "Brace") }),
        new Clip("Parry", "ParryHold", true, 0.1f, new Ev[] { E(0.05f, "Holding") }),
        new Clip("Parry", "ParryRiposte", false, 0.35f, new Ev[] { E(0.05f, "Riposte"), E(0.3f, "Recovery") }),
        new Clip("Parry", "ParryEnd", false, 0.35f, new Ev[] { E(0.05f, "Riposte"), E(0.3f, "Recovery") }),
        new Clip("Rush", "RushCast", false, 1.5f, new Ev[] { E(0.5f, "LockOn"), E(0.8f, "Dash"), E(1.1f, "Strike"), E(1.45f, "Recovery") }),
        new Clip("Execute", "ExecuteCast", false, 0.6f, new Ev[] { E(0.3f, "FinishingBlow"), E(0.55f, "Recovery") }),
        new Clip("Resonance", "ResonanceCast", false, 0.35f, new Ev[] { E(0.3f, "BeamOpens") }),
        new Clip("Resonance", "ResonanceLoop", true, 0.2f, new Ev[] { E(0.1f, "BeamTick") }),
        new Clip("Resonance", "ResonanceEnd", false, 0.1f, new Ev[] { E(0.05f, "Recovery") }),
        new Clip("Fracture", "FractureCast", false, 0.6f, new Ev[] { E(0.3f, "LineSplitsOut"), E(0.55f, "Recovery") }),
        new Clip("Echo", "EchoCast", false, 0.45f, new Ev[] { E(0.15f, "SphereReleased"), E(0.4f, "Recovery") }),
        new Clip("Warp", "WarpCast", false, 0.55f, new Ev[] { E(0.5f, "PhaseOut") }),
        new Clip("Warp", "WarpIdle", true, 1.0f, new Ev[] {  }),
        new Clip("Warp", "WarpExit", false, 0.35f, new Ev[] { E(0.05f, "PhaseBackIn"), E(0.3f, "Recovery") }),
        new Clip("Curse", "CurseCast", false, 0.6f, new Ev[] { E(0.3f, "CurseTakesHold"), E(0.55f, "Recovery") }),
        new Clip("Shackle", "ShackleCast", false, 0.6f, new Ev[] { E(0.3f, "ChainsWrap"), E(0.55f, "Recovery") }),
    };

    [MenuItem("Tools/Decked-Out/Create Skill Animations")]
    public static void CreateAll()
    {
        GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        Animator animator = player ? player.GetComponent<Animator>() : null;
        AnimatorController controller = animator ? animator.runtimeAnimatorController as AnimatorController : null;
        if (!controller)
        {
            Debug.LogError("Create Skill Animations: couldn't find the Player prefab's Animator Controller.");
            return;
        }

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        HashSet<string> existingStates = new (machine.states.Select(s => s.state.name));

        int clipsMade = 0, statesMade = 0, column = 0, row = 0;
        foreach (Clip spec in Clips)
        {
            string path = spec.Path;
            MoveIntoSkillFolder(spec);
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip)
            {
                EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
                clip = BuildClip(spec);
                AssetDatabase.CreateAsset(clip, path);
                clipsMade++;
            }

            if (!existingStates.Contains(spec.name))
            {
                // Laid out in a block to the right of the existing states.
                Vector3 position = new (700 + column * 220, -200 + row * 60, 0);
                AnimatorState state = machine.AddState(spec.name, position);
                state.motion = clip;
                state.writeDefaultValues = false;
                existingStates.Add(spec.name);
                statesMade++;
                if (++row >= 20) { row = 0; column++; }
            }
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log($"Create Skill Animations: {clipsMade} clips and {statesMade} Animator states added to {controller.name}. Clips are in {ClipFolder}.");
    }

    /// <summary>
    /// Tools > Decked-Out > Organize Skill Animations: moves every skill clip into a folder named after its skill
    /// (FortifyCast → Skills/Fortify/). Moving keeps the clip's GUID, so the Animator states keep their clips.
    /// </summary>
    [MenuItem("Tools/Decked-Out/Organize Skill Animations")]
    public static void OrganizeAll()
    {
        int moved = 0;
        foreach (Clip spec in Clips) if (MoveIntoSkillFolder(spec)) moved++;
        AssetDatabase.SaveAssets();
        Debug.Log($"Organize Skill Animations: moved {moved} clips into per-skill folders under {ClipFolder}.");
    }

    /// <summary>Moves a clip left directly in the Skills folder (older layout) into its skill's folder. True if it moved.</summary>
    static bool MoveIntoSkillFolder(Clip spec)
    {
        string oldPath = $"{ClipFolder}/{spec.name}.anim";
        if (!AssetDatabase.LoadAssetAtPath<AnimationClip>(oldPath) || AssetDatabase.LoadAssetAtPath<AnimationClip>(spec.Path)) return false;
        EnsureFolder($"{ClipFolder}/{spec.skill}");
        string error = AssetDatabase.MoveAsset(oldPath, spec.Path);
        if (!string.IsNullOrEmpty(error)) { Debug.LogError($"Organize Skill Animations: {spec.name}: {error}"); return false; }
        return true;
    }

    static AnimationClip BuildClip(Clip spec)
    {
        if (spec is null) throw new System.ArgumentNullException(nameof(spec));
        AnimationClip clip = new () { name = spec.name, frameRate = 60 };

        // A clip with no curves has zero length and fires no events, so give it a constant curve that changes nothing:
        // SkillManager.enabled held at 1 (SkillManager is added to the Player at runtime).
        EditorCurveBinding binding = EditorCurveBinding.FloatCurve("", typeof(SkillManager), "m_Enabled");
        AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, spec.length, 1));

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = spec.loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AnimationUtility.SetAnimationEvents(clip, spec.events.Select(e => new AnimationEvent
        {
            time = e.time,
            functionName = "OnSkillAnimEvent",
            stringParameter = e.name,
        }).ToArray());
        return clip;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
