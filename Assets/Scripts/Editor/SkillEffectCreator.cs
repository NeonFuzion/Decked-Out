using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Decked-Out > Create Skill Effects
/// Builds a particle/sprite prefab (a variant of Prefabs/Skills/SkillObject) for every skill visual and wires it into
/// the tome assets: each tome's own visual fields, plus a cast, hit and charge effect on every tome.
/// - Sprites in Sprites/Effects/Skills get pixel-art import settings; one material per particle texture is made in
///   Materials/Skills from BubbleParticle.mat.
/// - Prefabs go to Prefabs/Skills/Effects and are rebuilt on every run (same GUIDs, so links stay).
/// - A tome field is only filled when it is empty or already points at a generated effect, so hand-made effects
///   (AcidifySkill) are never replaced.
/// </summary>
public static class SkillEffectCreator
{
    const string BasePrefab = "Assets/Prefabs/Skills/SkillObject.prefab";
    const string BaseMaterial = "Assets/Materials/BubbleParticle.mat";
    const string FxFolder = "Assets/Prefabs/Skills/Effects";
    const string MatFolder = "Assets/Materials/Skills";
    const string SpriteFolder = "Assets/Sprites/Effects/Skills";
    const string TriggerPath = "Logs/RunSkillEffects.txt";


    // ---------------------------------------------------------------- colours (the project's flat palette)
    static Color C(int r, int g, int b, float a = 1) => new (r / 255f, g / 255f, b / 255f, a);
    static readonly Color White = C(255, 255, 255), Grey = C(189, 189, 189), Steel = C(144, 164, 174);
    static readonly Color Fire1 = C(255, 87, 34), Fire2 = C(255, 193, 7), Ember = C(255, 213, 79);
    static readonly Color Water1 = C(3, 169, 244), Water2 = C(129, 212, 250);
    static readonly Color Wind1 = C(29, 233, 182), Wind2 = C(167, 255, 235);
    static readonly Color Earth1 = C(121, 85, 72), Earth2 = C(161, 136, 127), Sand = C(249, 168, 37);
    static readonly Color Elec1 = C(255, 235, 59), Elec2 = C(255, 255, 141), Cyan = C(0, 229, 255);
    static readonly Color Nat1 = C(100, 221, 23), Nat2 = C(178, 255, 89), Spore = C(174, 213, 129);
    static readonly Color Ice1 = C(178, 235, 242), Ice2 = C(255, 255, 255);
    static readonly Color Ghost1 = C(124, 77, 255), Ghost2 = C(179, 136, 255);
    static readonly Color Blood1 = C(213, 0, 0), Blood2 = C(255, 82, 82), Gold = C(255, 213, 79);

    // ---------------------------------------------------------------- recipe types
    enum Shape { Point, Circle, Edge, Box }
    enum SizeCurve { None, Shrink, Grow, Pop }

    /// <summary>One particle layer. Built with the fluent helpers below.</summary>
    class L
    {
        public string tex;
        public Color c1, c2;
        public Color[] palette;
        public float alpha = 1;
        public bool loop;
        public float rate;
        public int burst;
        public float burstTime;
        public float life1 = 0.5f, life2 = 0.5f, spd1, spd2, size1 = 0.3f, size2 = 0.3f;
        public bool size3D;
        public Vector2 size3;
        public Shape shape = Shape.Point;
        public float radius = 0.01f, thickness = 1, arc = 360, arcCenter;
        public Vector2 offset, box = Vector2.one;
        public float gravity, orbital, radial, spin, noise, drag, trail, stretch;
        public Vector2 vel;
        public bool world, randomRot, fadeIn, alignLocal;
        public SizeCurve sizeCurve;
        public int order = 5;
        public bool release, swell;

        public L Burst(int n, float t = 0) { burst = n; burstTime = t; return this; }
        public L Rate(float r) { rate = r; loop = true; return this; }
        public L Life(float a, float b = -1) { life1 = a; life2 = b < 0 ? a : b; return this; }
        public L Speed(float a, float b = -1) { spd1 = a; spd2 = b < 0 ? a : b; return this; }
        public L Size(float a, float b = -1) { size1 = a; size2 = b < 0 ? a : b; return this; }
        public L Size3(float x, float y) { size3D = true; size3 = new Vector2(x, y); return this; }
        public L Circle(float r, float thick = 1, float arcDeg = 360, float center = 0) { shape = Shape.Circle; radius = r; thickness = thick; arc = arcDeg; arcCenter = center; return this; }
        public L Edge(float halfLength) { shape = Shape.Edge; radius = halfLength; return this; }
        public L Box(float depth = 1, float width = 1) { shape = Shape.Box; box = new Vector2(depth, width); return this; }
        public L At(float x, float y) { offset = new Vector2(x, y); return this; }
        public L Grav(float g) { gravity = g; return this; }
        public L Vel(float x, float y) { vel = new Vector2(x, y); return this; }
        public L Orbit(float o) { orbital = o; return this; }
        public L Radial(float r) { radial = r; return this; }
        public L World() { world = true; return this; }
        public L Stretch(float length = 2) { stretch = length; return this; }
        public L Spin(float degreesPerSecond) { spin = degreesPerSecond; randomRot = true; return this; }
        public L Rot() { randomRot = true; return this; }
        public L Shrink() { sizeCurve = SizeCurve.Shrink; return this; }
        public L Grow() { sizeCurve = SizeCurve.Grow; return this; }
        public L Pop() { sizeCurve = SizeCurve.Pop; return this; }
        public L FadeIn() { fadeIn = true; return this; }
        public L Noise(float strength) { noise = strength; return this; }
        public L Drag(float d) { drag = d; return this; }
        public L Trail(float seconds) { trail = seconds; return this; }
        public L Order(int o) { order = o; return this; }
        public L Align() { alignLocal = true; return this; }
        public L A(float a) { alpha = a; return this; }
        public L Palette(params Color[] colors) { palette = colors; return this; }
        /// <summary>Charge effects: fired once when the charge is released (Burst sets how many), not while charging.</summary>
        public L OnRelease() { release = true; return this; }
        /// <summary>Charge effects: this layer grows as the charge fills (the glow in the middle).</summary>
        public L Swell() { swell = true; return this; }
    }

    class Body
    {
        public string sprite;
        public float worldWidth = 1, rotation, spin, bob;
        public Vector2 offset;
        public bool upright;
        public int order = 6;
    }

    class Fx
    {
        public string name;
        public SkillVisual.FitMode fit;
        public Body body;
        public List<L> layers = new ();
        public bool charge;
    }

    static L P(string tex, Color c1, Color? c2 = null) => new () { tex = tex, c1 = c1, c2 = c2 ?? c1 };
    static Fx Make(string name, SkillVisual.FitMode fit, Body body, params L[] layers)
    {
        if (layers is null) throw new System.ArgumentNullException(nameof(layers));
        return new () { name = name, fit = fit, body = body, layers = layers.ToList() };
    }
    static Fx Make(string name, params L[] layers) => Make(name, SkillVisual.FitMode.None, null, layers);
    static Body B(string sprite, float worldWidth) => new () { sprite = sprite, worldWidth = worldWidth };

    // Particle textures: name -> asset path.
    static readonly Dictionary<string, string> Tex = new ()
    {
        { "Spark", SpriteFolder + "/FxSpark.png" }, { "Star", SpriteFolder + "/FxStar.png" }, { "Dot", SpriteFolder + "/FxDot.png" },
        { "Soft", SpriteFolder + "/FxSoft.png" }, { "Ring", SpriteFolder + "/FxRing.png" }, { "Arc", SpriteFolder + "/FxArc.png" },
        { "Plus", SpriteFolder + "/FxPlus.png" }, { "Rune", SpriteFolder + "/FxRune.png" }, { "Crack", SpriteFolder + "/FxCrack.png" },
        { "Chain", SpriteFolder + "/FxChain.png" }, { "Flame", SpriteFolder + "/FxFlame.png" }, { "Bolt", SpriteFolder + "/FxBolt.png" },
        { "Leaf", SpriteFolder + "/FxLeaf.png" }, { "Spore", SpriteFolder + "/FxSpore.png" }, { "Wisp", SpriteFolder + "/FxWisp.png" },
        { "Drop", SpriteFolder + "/FxDrop.png" }, { "Rock", SpriteFolder + "/FxRock.png" }, { "Meteor", SpriteFolder + "/FxMeteor.png" },
        { "Dust", "Assets/Sprites/Effects/DustParticle.png" }, { "Explosion", "Assets/Sprites/Effects/ExplosionParticle.png" },
        { "Heal", "Assets/Sprites/Effects/HealParticle.png" }, { "Ice", "Assets/Sprites/Effects/IceParticle.png" },
        { "Sand", "Assets/Sprites/Effects/SandParticle.png" }, { "Hit", "Assets/Sprites/Effects/HitEffect.png" },
        { "Bubble", "Assets/Sprites/Effects/Bubble_Small.png" },
    };

    // ---------------------------------------------------------------- entry points
    static double nextPoll;

    [InitializeOnLoadMethod]
    static void Hook() => EditorApplication.update += Poll;

    const string PreviewTrigger = "Logs/PreviewSkillEffects.txt";

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 0.5;
        if (Application.isPlaying && File.Exists(PreviewTrigger))
        {
            string filter = File.ReadAllText(PreviewTrigger).Trim();
            File.Delete(PreviewTrigger);
            Preview(filter);
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(TriggerPath)) return;
        File.Delete(TriggerPath);
        EditorApplication.delayCall += CreateAll;
    }

    [MenuItem("Tools/Decked-Out/Create Skill Effects")]
    public static void CreateAll()
    {
        var log = new List<string>();
        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefab);
        Material baseMat = AssetDatabase.LoadAssetAtPath<Material>(BaseMaterial);
        if (!basePrefab || !baseMat)
        {
            Debug.LogError($"Create Skill Effects: needs {BasePrefab} and {BaseMaterial}.");
            return;
        }

        EnsureFolder(FxFolder);
        EnsureFolder(MatFolder);
        ImportSprites();

        Dictionary<string, SkillTomeSO> tomes = AssetDatabase.FindAssets("t:SkillTomeSO")
            .Select(g => AssetDatabase.LoadAssetAtPath<SkillTomeSO>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(t => t).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());

        float F(string tome, string field, float fallback)
        {
            if (!tomes.TryGetValue(tome, out SkillTomeSO t)) return fallback;
            SerializedProperty p = new SerializedObject(t).FindProperty(field);
            return p != null && p.propertyType == SerializedPropertyType.Float ? p.floatValue : fallback;
        }

        var built = new Dictionary<string, GameObject>();
        int count = 0;
        try
        {
            List<(Fx fx, string tome, string field)> recipes = Recipes(F);
            for (int i = 0; i < recipes.Count; i++)
            {
                Fx fx = recipes[i].fx;
                EditorUtility.DisplayProgressBar("Create Skill Effects", fx.name, (float)i / recipes.Count);
                if (!built.ContainsKey(fx.name))
                {
                    built[fx.name] = Build(fx, basePrefab, baseMat);
                    count++;
                }
            }

            foreach ((Fx fx, string tome, string field) in recipes)
            {
                if (tome == null) continue;
                if (tome == "*")
                {
                    foreach (SkillTomeSO t in tomes.Values) Assign(t, field, built[fx.name], log);
                    continue;
                }
                if (!tomes.TryGetValue(tome, out SkillTomeSO target)) { log.Add($"no tome named {tome}"); continue; }
                Assign(target, field, built[fx.name], log);
            }

            // Empty fields with a hand-made prefab named after the skill (Prefabs/Skills/AcidifySkill) get that prefab.
            foreach (SkillTomeSO t in tomes.Values) FillFromHandMade(t, log);

            // Cast and hit effects: a skill's own cast effect if it has one, otherwise its element's.
            var customCast = new HashSet<string>(recipes.Where(r => r.field == "castEffect" && r.tome != null && r.tome != "*").Select(r => r.tome));
            foreach (SkillTomeSO t in tomes.Values)
            {
                string element = ElementOf(t);
                if (!customCast.Contains(t.name) && built.TryGetValue("Cast" + element, out GameObject cast)) Assign(t, "castEffect", cast, log);
                if (built.TryGetValue("Hit" + element, out GameObject hit)) Assign(t, "hitEffect", hit, log);
                if (built.TryGetValue("Charge" + element, out GameObject charge)) Assign(t, "chargeEffect", charge, log);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/SkillEffects.txt", log);
        Debug.Log($"Create Skill Effects: built {count} effect prefabs in {FxFolder}; {log.Count} notes in Logs/SkillEffects.txt.");
    }

    static void FillFromHandMade(SkillTomeSO tome, List<string> log)
    {
        var handMade = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Skills/{tome.name}Skill.prefab");
        if (!handMade) return;
        var so = new SerializedObject(tome);
        SerializedProperty p = so.GetIterator();
        bool changed = false;
        while (p.NextVisible(true))
        {
            if (p.propertyType != SerializedPropertyType.ObjectReference || p.type != "PPtr<$GameObject>") continue;
            if (p.objectReferenceValue || p.name == "castEffect" || p.name == "hitEffect") continue;
            p.objectReferenceValue = handMade;
            changed = true;
            log.Add($"{tome.name}.{p.propertyPath} = {handMade.name} (hand-made)");
        }
        if (!changed) return;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(tome);
    }

    /// <summary>The tome's element asset name (the effect prefabs are named after it), or Physical if it has none.</summary>
    static string ElementOf(SkillTomeSO tome) => tome.Element ? tome.Element.name : "Physical";

    static void Assign(SkillTomeSO tome, string field, GameObject prefab, List<string> log)
    {
        var so = new SerializedObject(tome);
        SerializedProperty p = so.FindProperty(field);
        if (p == null || p.propertyType != SerializedPropertyType.ObjectReference) { log.Add($"{tome.name}: no field {field}"); return; }
        Object current = p.objectReferenceValue;
        if (current && !AssetDatabase.GetAssetPath(current).StartsWith(FxFolder + "/"))
        {
            log.Add($"{tome.name}.{field}: kept hand-made {current.name}");
            return;
        }
        if (current == prefab) return;
        p.objectReferenceValue = prefab;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(tome);
        log.Add($"{tome.name}.{field} = {prefab.name}");
    }

    /// <summary>
    /// Play mode only: spawns every generated effect (or those whose name contains filter) in a grid around the
    /// camera, zoomed out, to look them over. Spawned copies are plain instances, not pooled skill objects.
    /// </summary>
    [MenuItem("Tools/Decked-Out/Preview Skill Effects (Play mode)")]
    public static void PreviewAll() => Preview("");

    static void Preview(string filter)
    {
        if (!Application.isPlaying) { Debug.LogWarning("Preview Skill Effects: enter Play mode first."); return; }
        foreach (GameObject old in GameObject.FindGameObjectsWithTag("Untagged").Where(g => g.name.StartsWith("[Preview] "))) Object.Destroy(old);

        List<GameObject> prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { FxFolder })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p && (filter.Length == 0 || p.name.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0))
            .OrderBy(p => p.name).ToList();
        Camera cam = Camera.main;
        Vector3 center = cam ? cam.transform.position : Vector3.zero;
        int columns = Mathf.CeilToInt(Mathf.Sqrt(prefabs.Count * 1.6f));
        int rows = Mathf.CeilToInt(prefabs.Count / (float)columns);
        const float spacing = 4.5f;
        var names = new List<string>();
        for (int i = 0; i < prefabs.Count; i++)
        {
            int cx = i % columns, cy = i / columns;
            Vector3 pos = center + new Vector3((cx - (columns - 1) / 2f) * spacing, ((rows - 1) / 2f - cy) * spacing, 0);
            pos.z = 0;
            GameObject go = Object.Instantiate(prefabs[i], pos, Quaternion.identity);
            go.name = "[Preview] " + prefabs[i].name;
            names.Add($"{cy},{cx}: {prefabs[i].name}");
        }
        if (cam && cam.orthographic) cam.orthographicSize = Mathf.Max(cam.orthographicSize, rows * spacing / 2f + 1);
        File.WriteAllLines("Logs/SkillEffectsPreview.txt", names);
        Debug.Log($"Preview Skill Effects: {prefabs.Count} effects in a {columns}x{rows} grid; see Logs/SkillEffectsPreview.txt.");
    }

    // ---------------------------------------------------------------- the effects
    // tome "*" = every tome; tome null = built only (used as a default cast/hit effect).
    static List<(Fx, string, string)> Recipes(System.Func<string, string, float, float> F)
    {
        var list = new List<(Fx, string, string)>();
        void Add(string tome, string field, Fx fx) => list.Add((fx, tome, field));
        SkillVisual.FitMode Radius = SkillVisual.FitMode.Radius, Box = SkillVisual.FitMode.Box;

        // ---- element defaults: hit sparks and a cast shimmer
        void ElementFx(string el, L spark, L rise)
        {
            Add(null, null, Make("Hit" + el,
                spark,
                P("Ring", spark.c1, spark.c2).Burst(1).Life(0.22f).Size(1.1f).Grow().Order(6)));
            Add(null, null, Make("Cast" + el,
                P(rise.tex, rise.c1, rise.c2).Burst(6).Circle(0.5f, 0).Vel(0, 1.4f).Life(0.4f, 0.6f).Size(rise.size1, rise.size2).Shrink(),
                rise));

            // Charge-up over a cast's wind-up (0.1-0.6 s): motes pulled in fast from a ring and swirling, a shrinking ring,
            // a glow that grows with the charge; on release a ring and a burst of the element's particles.
            Fx charge = Make("Charge" + el,
                P(rise.tex, rise.c1, rise.c2).Rate(42).Circle(2.1f, 0).Radial(-6.5f).Orbit(2f).Life(0.28f, 0.34f)
                    .Size(rise.size1 * 1.6f, rise.size2 * 1.6f).Rot().FadeIn().Order(6),
                P("Dot", rise.c2, White).Rate(26).Circle(1.8f, 0).Radial(-5.8f).Orbit(2.6f).Life(0.26f, 0.32f).Size(0.12f, 0.2f).FadeIn().Order(6),
                P("Ring", rise.c1, rise.c2).A(0.5f).Rate(5).Life(0.3f).Size(4f).Shrink().Order(4),
                P("Soft", rise.c1, rise.c2).A(0.5f).Rate(18).Life(0.2f, 0.3f).Size(1.5f, 2f).FadeIn().Order(5).Swell(),
                P("Ring", rise.c2, White).Burst(1).Life(0.3f).Size(4.4f).Grow().Order(7).OnRelease(),
                P(rise.tex, rise.c1, rise.c2).Burst(22).Circle(0.35f).Speed(5f, 9f).Drag(3).Life(0.3f, 0.45f)
                    .Size(rise.size1 * 1.9f, rise.size2 * 1.9f).Rot().Shrink().Order(7).OnRelease());
            charge.charge = true;
            Add(null, null, charge);
        }
        L Sparks(string tex, Color a, Color b) => P(tex, a, b).Burst(7).Circle(0.15f).Speed(2.5f, 4.5f).Drag(4).Life(0.2f, 0.35f).Size(0.2f, 0.35f).Rot().Shrink().Order(6);
        L Rise(string tex, Color a, Color b, float s1 = 0.15f, float s2 = 0.3f) => P(tex, a, b).Rate(10).Circle(0.6f, 0).Vel(0, 1.2f).Life(0.5f, 0.7f).Size(s1, s2).Rot().Shrink();

        ElementFx("Physical", Sparks("Spark", Grey, White), Rise("Spark", Grey, White));
        ElementFx("Chained", Sparks("Hit", Steel, White), Rise("Chain", Steel, White, 0.25f, 0.35f));
        ElementFx("Fire", Sparks("Flame", Fire1, Fire2).Grav(-0.5f), Rise("Flame", Fire1, Fire2, 0.25f, 0.4f));
        ElementFx("Water", Sparks("Drop", Water1, Water2).Grav(1.5f), Rise("Drop", Water1, Water2, 0.2f, 0.3f));
        ElementFx("Wind", Sparks("Spark", Wind1, Wind2).Stretch(), Rise("Spark", Wind1, Wind2));
        ElementFx("Earth", Sparks("Rock", White, Earth2).Grav(2.5f), Rise("Sand", Earth2, Sand, 0.15f, 0.25f));
        ElementFx("Lightning", Sparks("Bolt", Elec1, White), Rise("Spark", Elec1, Elec2));
        ElementFx("Nature", Sparks("Leaf", White, Nat2).Spin(360), Rise("Leaf", White, Nat2, 0.2f, 0.3f).Spin(180));
        ElementFx("Ice", Sparks("Ice", Ice1, Ice2), Rise("Star", Ice1, Ice2, 0.15f, 0.25f));
        ElementFx("Haunted", Sparks("Wisp", Ghost1, Ghost2), Rise("Wisp", Ghost1, Ghost2, 0.2f, 0.35f).Noise(0.3f));

        // ---- skill-specific cast effects (skills with no visual of their own)
        // Shared smoke puff for any skill that fizzles (SkillTomeSO.SpawnSmoke). Every tome gets it; a hand-picked
        // prefab in a tome's Smoke Effect slot is kept.
        Add("*", "smokeEffect", Make("Smoke",
            P("Dust", C(117, 117, 117), C(176, 176, 176)).A(0.75f).Burst(14).Circle(0.45f).Speed(0.3f, 1f).Vel(0, 1.1f).Drag(1)
                .Life(0.9f, 1.4f).Size(0.7f, 1.2f).Rot().Grow().Order(6),
            P("Dust", C(66, 66, 66), C(110, 110, 110)).A(0.6f).Burst(8).Circle(0.3f).Speed(0.2f, 0.6f).Vel(0, 0.7f)
                .Life(0.7f, 1.1f).Size(0.45f, 0.8f).Rot().Grow().Order(5),
            P("Soft", C(150, 150, 150)).A(0.35f).Burst(1).Life(0.5f).Size(1.4f).Grow().Order(4)));
        Add("Rush", "castEffect", Make("RushCast",
            P("Dot", Grey, White).Rate(70).World().Circle(0.35f).Life(0.25f).Size(0.25f, 0.45f).Shrink(),
            P("Spark", White).Burst(8).Circle(0.4f).Speed(2, 3).Life(0.2f).Stretch().Shrink()));
        Add("Glide", "castEffect", Make("GlideCast",
            P("Ice", Ice1, Ice2).Rate(40).World().Circle(0.45f).Life(0.6f, 0.9f).Size(0.3f, 0.55f).Rot().Shrink().Order(1),
            P("Star", Ice2).Rate(10).World().Circle(0.5f).Life(0.4f, 0.6f).Size(0.15f, 0.25f).FadeIn()));
        Add("Levitate", "castEffect", Make("LevitateCast",
            P("Spark", Wind1, Wind2).Rate(28).Circle(0.7f, 0).Vel(0, 2.6f).Life(0.35f, 0.55f).Size(0.2f, 0.3f).Stretch(),
            P("Dust", White, Wind2).A(0.5f).Rate(8).Circle(0.5f).At(0, -0.5f).Life(0.5f).Size(0.6f, 0.9f).Grow().Order(1)));
        Add("Warp", "castEffect", Make("WarpCast",
            P("Wisp", Ghost1, Ghost2).Rate(18).World().Circle(0.5f).Vel(0, 0.8f).Life(0.6f, 0.9f).Size(0.3f, 0.5f).Noise(0.5f).FadeIn(),
            P("Soft", Ghost1, Ghost2).A(0.35f).Rate(6).Life(0.5f).Size(1.2f, 1.6f).Grow().Order(4)));
        Add("Ingrain", "castEffect", Make("IngrainCast",
            P("Leaf", White, Nat2).Rate(12).Circle(0.8f, 0).Orbit(1.5f).Vel(0, 0.6f).Life(0.8f, 1.2f).Size(0.25f, 0.35f).Spin(180),
            P("Dust", Earth2, Sand).A(0.6f).Rate(6).Circle(0.6f).At(0, -0.5f).Life(0.5f).Size(0.4f, 0.6f).Grow().Order(1),
            P("Heal", White).Rate(6).Circle(0.6f).Vel(0, 1).Life(0.5f, 0.7f).Size(0.12f, 0.2f)));
        Add("Comet", "castEffect", Make("CometCast",
            P("Flame", Fire1, Fire2).Rate(55).World().Circle(0.4f).Vel(0, 0.5f).Life(0.3f, 0.5f).Size(0.4f, 0.7f).Shrink(),
            P("Explosion", White).Burst(10).Circle(0.3f).Speed(2, 4).Drag(3).Life(0.3f, 0.45f).Size(0.4f, 0.7f).Rot().Shrink()));
        Add("Parry", "castEffect", Make("ParryCast",
            P("Ring", Gold, White).Burst(1).Life(0.3f).Size(1.8f).Grow().Order(6),
            P("Star", Gold, White).Burst(6).Circle(0.5f).Speed(2, 3).Life(0.3f).Size(0.2f, 0.3f).Shrink(),
            P("Ring", Gold).A(0.6f).Rate(3).Life(0.35f).Size(1.5f).Grow()));
        Add("Cauterize", "castEffect", Make("CauterizeCast",
            P("Flame", Fire1, Fire2).Rate(22).Circle(0.6f).Vel(0, 1.5f).Life(0.4f, 0.6f).Size(0.3f, 0.5f).Shrink(),
            P("Plus", C(255, 183, 77), C(255, 236, 179)).Rate(4).Circle(0.5f).Vel(0, 1).Life(0.6f).Size(0.25f).FadeIn()));
        // Cauterize: a big blade of fire along the aim (Edge layers from 0.5 to 4.3 in front of the player; the
        // tome's stopDistance matches its reach), and the explosion where it stabs, sized to the skill's range.
        Add("Cauterize", "fireSword", Make("CauterizeSword",
            P("Flame", Fire1, Fire2).Burst(40).Edge(1.9f).At(2.4f, 0).Speed(2, 5).Life(0.15f, 0.3f).Size(0.6f, 0.95f).Rot().Shrink().Order(7),
            P("Flame", Fire1, Fire2).Rate(300).Edge(1.9f).At(2.4f, 0).Speed(0.4f, 1.4f).Life(0.14f, 0.24f).Size(0.6f, 1f).Rot().Shrink().Order(7),
            P("Dot", Ember, White).Rate(220).Edge(1.8f).At(2.35f, 0).Life(0.08f, 0.14f).Size(0.3f, 0.42f).Order(8),
            P("Spark", Fire2, White).Rate(60).At(4.4f, 0).Speed(1, 3).Life(0.12f, 0.22f).Size(0.3f, 0.5f).Stretch().Order(8),
            P("Soft", Fire1, Fire2).A(0.5f).Rate(18).At(0.6f, 0).Life(0.15f, 0.22f).Size(1.4f, 1.8f).Order(6),
            P("Soft", Fire1, Fire2).A(0.3f).Rate(24).Edge(1.8f).At(2.4f, 0).Life(0.15f, 0.25f).Size(1.2f, 1.6f).Order(5)));
        float cauterizeRange = F("Cauterize", "range", 2.5f);
        Add("Cauterize", "explosionEffect", Make("CauterizeExplosion",
            P("Soft", Fire1, Fire2).A(0.6f).Burst(1).Life(0.25f).Size(cauterizeRange * 1.1f).Pop().Order(5),
            P("Explosion", White).Burst(6).Circle(0.3f).Speed(0.5f, 1.5f).Life(0.25f, 0.4f).Size(0.9f, 1.4f).Rot().Pop().Order(8),
            P("Flame", Fire1, Fire2).Burst(36).Circle(0.25f).Speed(cauterizeRange * 1.6f, cauterizeRange * 3.6f).Drag(4).Life(0.3f, 0.55f).Size(0.35f, 0.6f).Rot().Shrink().Order(7),
            P("Ring", Fire2, White).Burst(1).Life(0.3f).Size(cauterizeRange * 1.5f).Grow().Order(7),
            P("Dot", Ember, Fire2).Burst(20).Circle(0.4f).Speed(1.5f, 4f).Grav(-0.8f).Drag(1.5f).Life(0.6f, 1f).Size(0.08f, 0.14f).FadeIn().Order(8)));
        Add("Recycle", "castEffect", Make("RecycleCast",
            P("Leaf", White, Nat2).Rate(16).Circle(0.9f, 0).Orbit(3).Radial(-0.6f).Life(0.6f, 0.9f).Size(0.25f, 0.35f).Spin(200),
            P("Heal", White).Rate(6).Circle(0.5f).Vel(0, 1).Life(0.5f).Size(0.12f, 0.2f)));
        Add("Barrage", "castEffect", Make("BarrageCast",
            P("Hit", Steel, White).Rate(14).Circle(0.9f, 0).Life(0.15f, 0.25f).Size(0.45f, 0.75f).Rot().Pop(),
            P("Spark", Grey, White).Rate(20).Circle(0.8f, 0).Speed(1, 2).Life(0.15f).Size(0.15f, 0.25f).Stretch()));
        Add("Execute", "castEffect", Make("ExecuteCast",
            P("Arc", Blood1, Blood2).Burst(1, 0.1f).Life(0.3f).Size(2.4f).Rot().Pop().Order(6),
            P("Spark", Blood1, Blood2).Burst(10, 0.1f).Circle(0.4f).Speed(2, 4).Life(0.25f).Size(0.2f, 0.3f).Stretch()));
        L chainSwirl = P("Chain", Steel, White).Rate(12).Circle(0.8f, 0).Orbit(4).Life(0.4f, 0.6f).Size(0.3f, 0.4f).Rot();
        Add("Lash", "castEffect", Make("LashCast", chainSwirl));
        Add("Cripple", "castEffect", Make("CrippleCast", chainSwirl));

        // ---- Wind
        Add("Aeroslash", "slashEffect", Make("AeroslashSlash",
            P("Arc", Wind1, Wind2).Burst(1).At(1.2f, 0).Life(0.3f).Size(3).Align().Pop(),
            P("Spark", Wind1, Wind2).Burst(14).Circle(1.4f, 0, 120).Speed(1, 2).Life(0.25f, 0.4f).Size(0.2f, 0.35f).Stretch().Shrink()));
        Add("Gale", "windWall", Make("GaleWall", Box, null,
            P("Spark", Wind1, Wind2).Rate(50).Box().Vel(4, 0).Life(0.25f, 0.4f).Size(0.2f, 0.35f).Stretch(),
            P("Dust", C(224, 247, 250), Wind2).A(0.5f).Rate(14).Box().Vel(2, 0).Life(0.4f).Size(0.5f, 0.9f).Grow()));
        float steamRange = F("Steamjet", "range", 7), steamCone = F("Steamjet", "coneAngle", 45);
        Add("Steamjet", "steamEffect", Make("SteamjetSteam",
            P("Dust", White, C(207, 216, 220)).A(0.75f).Burst(28).Circle(0.2f, 1, steamCone).Speed(steamRange, steamRange * 1.4f).Drag(3).Life(0.5f, 0.8f).Size(0.4f, 0.7f).Grow(),
            P("Dot", White).Burst(14).Circle(0.2f, 1, steamCone * 0.6f).Speed(8, 12).Drag(2).Life(0.3f).Size(0.15f, 0.25f).Stretch()));
        float vanishR = F("Vanish", "radius", 2.5f);
        Add("Vanish", "burstEffect", Make("VanishBurst",
            P("Dust", C(224, 247, 250), Wind2).Burst(18).Circle(0.3f).Speed(2, vanishR * 1.6f).Drag(4).Life(0.4f, 0.6f).Size(0.5f, 0.9f).Grow(),
            P("Spark", Wind1, Wind2).Burst(10).Circle(0.2f).Speed(4, 7).Life(0.25f).Size(0.2f, 0.3f).Stretch(),
            P("Ring", Wind2).Burst(1).Life(0.3f).Size(vanishR * 2).Grow()));
        Add("Whirlwind", "tornado", Make("WhirlwindTornado", Radius, null,
            P("Spark", Wind1, Wind2).Rate(60).Circle(1, 0.2f).Orbit(5).Radial(-0.6f).Vel(0, 0.6f).Life(0.6f, 0.9f).Size(0.2f, 0.35f).Stretch(),
            P("Dust", Wind2, White).A(0.5f).Rate(20).Circle(0.6f).Orbit(4).Vel(0, 1.2f).Life(0.6f).Size(0.5f, 0.9f).Grow(),
            P("Leaf", White, Nat2).Rate(4).Circle(1, 0).Orbit(5).Vel(0, 0.8f).Life(0.8f).Size(0.2f, 0.3f).Spin(360)));

        // ---- Water
        Add("Bubble", "waterBubble", Make("BubbleProjectile", Radius, new Body { sprite = "Assets/Sprites/Effects/Bubble_Large.png", worldWidth = 1.8f },
            P("Bubble", White).Rate(14).World().Circle(0.5f).Life(0.3f, 0.5f).Size(0.15f, 0.3f).Shrink()));
        Add("Cleanse", "rainCloud", Make("CleanseCloud", Radius, new Body { sprite = SpriteFolder + "/FxCloud.png", worldWidth = 1.4f, offset = new Vector2(0, 0.55f), bob = 0.04f },
            P("Drop", Water1, Water2).Rate(40).Circle(1).At(0, 0.45f).Vel(0, -4).Life(0.25f, 0.3f).Size(0.08f, 0.12f).Stretch(),
            P("Ring", Water2).A(0.6f).Rate(10).Circle(1).Life(0.25f).Size(0.12f).Grow().Order(1)));
        Add("Riptide", "waterTether", Make("RiptideTether",
            P("Drop", Water1, Water2).Rate(18).Circle(0.7f, 0).Orbit(4).Life(0.4f, 0.6f).Size(0.2f, 0.3f),
            P("Bubble", White).Rate(6).Circle(0.5f).Vel(0, 0.8f).Life(0.5f).Size(0.12f, 0.2f)));
        Add("Snipe", "waterBolt", Make("SnipeBolt", SkillVisual.FitMode.None, new Body { sprite = SpriteFolder + "/FxWaterBolt.png", worldWidth = 1.6f },
            P("Drop", Water1, Water2).Rate(50).World().Circle(0.15f).Life(0.2f, 0.35f).Size(0.15f, 0.25f).Shrink(),
            P("Dot", White).Rate(20).World().Circle(0.1f).Life(0.15f, 0.25f).Size(0.1f, 0.15f)));
        Add("Tsunami", "largeWave", Make("TsunamiWave", Box, null,
            P("Drop", Water1, Water2).Rate(90).Box().Vel(2, 2.5f).Grav(1.2f).Life(0.4f, 0.6f).Size(0.25f, 0.45f),
            P("Soft", White).A(0.7f).Rate(40).Box().Vel(1.5f, 1).Life(0.3f, 0.5f).Size(0.4f, 0.8f).Grow(),
            P("Soft", Water1).A(0.5f).Rate(30).Box().Life(0.3f).Size(0.8f, 1.2f).Order(4)));

        // ---- Fire
        float fall = F("Bombard", "fallTime", 0.6f), impact = F("Bombard", "impactRadius", 3);
        Add("Bombard", "meteor", Make("BombardMeteor",
            P("Ring", Fire1, Fire2).A(0.5f).Burst(1).Life(fall).Size(impact * 2).FadeIn().Order(1),
            P("Meteor", White).Burst(1).At(2.4f, 7.2f).Vel(-2.4f / fall, -7.2f / fall).Life(fall).Size(1.4f).Trail(0.25f),
            P("Explosion", White).Burst(22, fall - 0.05f).Circle(0.3f).Speed(3, 7).Drag(3).Life(0.35f, 0.55f).Size(0.5f, 0.9f).Rot().Shrink(),
            P("Dust", Earth2, Grey).Burst(10, fall - 0.05f).Circle(0.5f).Speed(1, 3).Life(0.6f).Size(0.8f, 1.2f).Grow(),
            P("Ring", Fire2).Burst(1, fall - 0.05f).Life(0.3f).Size(impact * 2).Grow()));
        Add("Eruption", "slagWave", Make("EruptionSlag", Box, null,
            P("Flame", Fire1, Fire2).Rate(70).Box().Vel(1, 1.5f).Life(0.3f, 0.5f).Size(0.3f, 0.6f).Shrink(),
            P("Rock", C(255, 138, 101), Earth2).Rate(20).Box().Vel(1, 3).Grav(2).Life(0.5f).Size(0.25f, 0.35f).Rot(),
            P("Soft", Fire1).A(0.6f).Rate(25).Box().Life(0.3f).Size(0.9f, 1.3f).Order(4)));
        float fwR = F("Fireworks", "explosionRadius", 1.2f);
        Add("Fireworks", "explosionEffect", Make("FireworksBurst",
            P("Star", White).Palette(C(255, 64, 129), Gold, Cyan, Nat2, White).Burst(26).Circle(0.1f).Speed(2.5f, fwR * 4.5f).Drag(2.5f).Grav(0.6f).Life(0.5f, 0.8f).Size(0.2f, 0.35f).Shrink(),
            P("Ring", Gold, White).Burst(1).Life(0.25f).Size(fwR * 2).Grow(),
            P("Soft", White).Burst(1).Life(0.12f).Size(1.2f)));
        Add("Wildfire", "fireball", Make("WildfireFireball", SkillVisual.FitMode.None, new Body { sprite = SpriteFolder + "/FxFireball.png", worldWidth = 1.1f },
            P("Flame", Fire1, Fire2).Rate(45).World().Circle(0.2f).Life(0.25f, 0.4f).Size(0.18f, 0.3f).Shrink(),
            P("Dot", Ember).Rate(15).World().Circle(0.15f).Speed(0.5f, 1).Grav(-0.3f).Life(0.4f, 0.6f).Size(0.05f, 0.08f)));
        Add("Wildfire", "burningArea", Make("WildfireArea", Radius, null,
            P("Flame", Fire1, Fire2).Rate(40).Circle(1).Vel(0, 1).Life(0.35f, 0.6f).Size(0.16f, 0.32f).Shrink(),
            P("Dot", Ember).Rate(12).Circle(1).Vel(0, 1.6f).Noise(0.4f).Life(0.5f, 0.8f).Size(0.05f, 0.09f),
            P("Soft", Fire1).A(0.3f).Rate(10).Circle(0.8f).Life(0.5f).Size(0.7f, 1.1f).Order(1)));

        // ---- Earth
        float belchDist = F("Belch", "distance", 2.5f), belchR = F("Belch", "radius", 2.5f);
        // The spray fans out from the player (at -distance) to cover the hit circle: wider and faster for bigger radii.
        float belchReach = (belchDist + belchR) / 5f, belchCone = Mathf.Clamp(belchR * 16, 30, 80);
        Add("Belch", "sandRockStream", Make("BelchStream",
            P("Sand", White).Rate(70 * belchReach).At(-belchDist, 0).Circle(0.3f, 1, belchCone).Speed(6 * belchReach, 9 * belchReach).Drag(1).Life(0.4f, 0.6f).Size(0.2f, 0.4f).Rot(),
            P("Rock", White, Earth2).Rate(18 * belchReach).At(-belchDist, 0).Circle(0.3f, 1, belchCone * 0.9f).Speed(5 * belchReach, 8 * belchReach).Life(0.4f, 0.6f).Size(0.25f, 0.4f).Spin(360),
            P("Dust", Sand, Earth2).A(0.5f).Rate(15 * belchReach).At(belchDist * 0.3f, 0).Circle(belchR * 0.6f).Life(0.5f).Size(0.7f, 1).Grow()));
        Add("Catapult", "boulderVisual", Make("CatapultBoulderLift", SkillVisual.FitMode.None, new Body { sprite = SpriteFolder + "/FxBoulder.png", worldWidth = 1.5f },
            P("Dust", Earth2, Grey).A(0.7f).Burst(8).At(0, -1).Circle(0.5f).Speed(1, 2).Life(0.4f).Size(0.5f, 0.8f).Grow()));
        Add("Catapult", "boulderProjectile", Make("CatapultBoulder", SkillVisual.FitMode.None, new Body { sprite = SpriteFolder + "/FxBoulder.png", worldWidth = 1.3f, spin = -540 },
            P("Dust", Earth2, Grey).A(0.6f).Rate(18).World().Circle(0.3f).Life(0.4f).Size(0.4f, 0.7f).Grow(),
            P("Rock", White, Earth2).Rate(5).World().Circle(0.3f).Speed(0.5f, 1.5f).Grav(2).Life(0.5f).Size(0.2f, 0.3f).Rot()));
        Add("Catapult", "breakEffect", Make("CatapultBreak",
            P("Rock", White, Earth2).Burst(14).Circle(0.4f).Speed(2.5f, 5.5f).Grav(3).Drag(1).Life(0.5f, 0.8f).Size(0.25f, 0.45f).Spin(540).Order(3),
            P("Rock", Earth2, Grey).Burst(10).Circle(0.3f).Speed(1, 3).Grav(2.5f).Life(0.4f, 0.6f).Size(0.12f, 0.22f).Spin(360).Order(2),
            P("Dust", Earth2, Grey).A(0.7f).Burst(12).Circle(0.5f).Speed(1, 2.5f).Drag(2).Life(0.5f, 0.8f).Size(0.7f, 1.1f).Rot().Grow().Order(1),
            P("Crack", C(78, 52, 46), Earth1).Burst(1).Life(0.6f).Size(1.4f).Rot().FadeIn().Order(0)));
        float quakeLen = F("Earthquake", "length", 6), quakeLife = F("Earthquake", "fissureLifetime", 1.5f);
        Add("Earthquake", "fissure", Make("EarthquakeFissure",
            P("Crack", C(78, 52, 46), Earth1).Burst(8).Edge(quakeLen / 2).Life(quakeLife * 0.9f, quakeLife).Size(0.9f, 1.3f).Align().FadeIn().Order(1),
            P("Rock", White, Earth2).Burst(16).Edge(quakeLen / 2).Speed(2, 4).Grav(2.5f).Life(0.6f, 0.9f).Size(0.25f, 0.4f).Spin(360),
            P("Dust", Earth2, Grey).A(0.6f).Rate(20).Edge(quakeLen / 2).Life(0.6f).Size(0.6f, 1).Grow(),
            P("Sand", White).Burst(12).Edge(quakeLen / 2).Speed(1, 3).Life(0.5f).Size(0.15f, 0.25f)));
        Add("Erosion", "sandStream", Make("ErosionStream", Box, null,
            P("Sand", White).Rate(60).Box().Vel(3, 0).Noise(0.6f).Life(0.4f, 0.6f).Size(0.15f, 0.3f).Rot(),
            P("Dust", Sand, Earth2).A(0.45f).Rate(18).Box().Vel(1.5f, 0).Life(0.5f).Size(0.7f, 1.1f).Grow()));
        Add("Fortify", "earthArmor", Make("FortifyArmor",
            P("Rock", White, Earth2).Rate(10).Circle(0.9f, 0).Orbit(2.5f).Life(0.8f, 1).Size(0.35f, 0.5f).Spin(90).FadeIn(),
            P("Sand", Earth2, Sand).Rate(8).Circle(0.8f, 0).Orbit(2).Life(0.5f).Size(0.12f, 0.2f),
            P("Soft", Earth2).A(0.25f).Rate(3).Life(0.6f).Size(2.2f).Order(4)));
        Add("Quicksand", "quicksand", Make("QuicksandZone", Radius, null,
            P("Sand", White).Rate(45).Circle(1, 0.3f).Orbit(1.2f).Radial(-0.4f).Life(0.8f, 1.2f).Size(0.15f, 0.3f).Rot().Order(1),
            P("Ring", Sand, Earth2).A(0.5f).Rate(1.5f).Life(1.2f).Size(2).FadeIn().Order(1),
            P("Soft", Sand).A(0.25f).Rate(3).Life(1).Size(2).Order(0)));

        // ---- Ice
        Add("Frostbite", "frostEffect", Make("FrostbiteBurst",
            P("Ice", Ice1, Ice2).Burst(14).Circle(0.2f).Speed(2, 4).Drag(3).Life(0.5f, 0.8f).Size(0.3f, 0.6f).Rot().Shrink(),
            P("Star", Ice2).Burst(8).Circle(0.6f).Life(0.4f, 0.7f).Size(0.2f, 0.3f).FadeIn(),
            P("Soft", Ice1).A(0.5f).Burst(1).Life(0.4f).Size(1.6f).Grow()));
        Add("Icicannon", "icicle", Make("IcicannonIcicle", SkillVisual.FitMode.None, new Body { sprite = "Assets/Sprites/Projectiles/LargeIcicleProjectile.png", worldWidth = 2.2f, rotation = -45 },
            P("Ice", Ice1, Ice2).Rate(30).World().Circle(0.3f).Life(0.3f, 0.5f).Size(0.2f, 0.35f).Rot().Shrink(),
            P("Star", Ice2).Rate(10).World().Circle(0.3f).Life(0.3f, 0.5f).Size(0.12f, 0.2f).FadeIn()));
        Add("Impale", "iceCrystal", Make("ImpaleCrystal",
            P("Ice", Ice1, Ice2).Burst(7).Circle(0.3f, 1, 70, 90).Speed(2, 4).Grav(2).Life(0.5f, 0.8f).Size(0.6f, 1).Rot(),
            P("Star", Ice2).Burst(6).Circle(0.5f).Life(0.4f, 0.6f).Size(0.15f, 0.25f).FadeIn(),
            P("Soft", Ice1).A(0.5f).Burst(1).Life(0.5f).Size(1.4f).Grow()));
        Add("Refract", "iceArmor", Make("RefractArmor",
            P("Ice", Ice1, Ice2).Rate(12).Circle(1, 0).Orbit(2).Life(0.7f, 1).Size(0.3f, 0.45f).Rot().FadeIn(),
            P("Star", Ice2).Rate(6).Circle(0.9f).Life(0.4f, 0.6f).Size(0.15f, 0.25f).FadeIn(),
            P("Soft", Ice1).A(0.25f).Rate(3).Life(0.6f).Size(2.2f).Order(4)));
        Add("Shrapnel", "iceWall", Make("ShrapnelWall", SkillVisual.FitMode.None, new Body { sprite = "Assets/Sprites/Projectiles/IceWall.png", worldWidth = 3, rotation = 90 },
            P("Ice", Ice1, Ice2).Rate(8).Circle(1.2f).Life(0.6f).Size(0.25f, 0.4f).Rot().FadeIn(),
            P("Soft", Ice2).A(0.3f).Rate(5).Circle(1).Life(0.6f).Size(1.2f, 1.6f).Grow()));
        Add("Shrapnel", "iceShard", Make("ShrapnelShard", SkillVisual.FitMode.None, new Body { sprite = "Assets/Sprites/Projectiles/IcicleProjectile.png", worldWidth = 0.8f, rotation = -45 },
            P("Star", Ice1, Ice2).Rate(20).World().Circle(0.1f).Life(0.2f).Size(0.1f, 0.2f)));

        // ---- Lightning
        Add("Defibrillate", "shockEffect", Make("DefibrillateShock",
            P("Bolt", Elec1, White).Burst(10).Circle(0.4f).Speed(3, 6).Life(0.15f, 0.3f).Size(0.4f, 0.7f).Rot(),
            P("Ring", Elec1).Burst(1).Life(0.25f).Size(2.4f).Grow(),
            P("Plus", Nat2, C(204, 255, 144)).Burst(5).Circle(0.5f).Vel(0, 1.5f).Life(0.5f).Size(0.25f)));
        float dischargeR = F("Discharge", "radius", 3.5f);
        Add("Discharge", "burstEffect", Make("DischargeBurst",
            P("Spark", Elec1, Elec2).Burst(30).Circle(0.3f).Speed(dischargeR * 1.5f, dischargeR * 2.5f).Drag(4).Life(0.25f, 0.4f).Size(0.25f, 0.45f).Stretch(),
            P("Bolt", Elec1, White).Burst(12).Circle(dischargeR * 0.6f, 0.5f).Life(0.15f, 0.3f).Size(0.5f, 0.8f).Rot(),
            P("Ring", Elec1).Burst(1).Life(0.3f).Size(dischargeR * 2).Grow(),
            P("Soft", Elec2).A(0.5f).Burst(1).Life(0.15f).Size(2)));
        Add("Ionize", "beamEffect", Make("IonizeZap",
            P("Spark", Cyan, C(224, 247, 250)).Burst(16).Circle(0.6f).Speed(1, 3).Life(0.2f, 0.35f).Size(0.2f, 0.3f).Stretch(),
            P("Bolt", Cyan, White).Burst(3).Circle(0.5f).Life(0.15f, 0.3f).Size(0.5f, 0.8f).Rot(),
            P("Ring", Cyan).Burst(1).Life(0.25f).Size(1.4f).Grow()));
        float rerouteR = F("Reroute", "radius", 4);
        Add("Reroute", "shockwaveEffect", Make("RerouteShockwave",
            P("Ring", Elec1).Burst(1).Life(0.35f).Size(rerouteR * 2).Grow(),
            P("Ring", Elec2).Burst(1, 0.08f).Life(0.3f).Size(rerouteR * 1.6f).Grow(),
            P("Spark", Elec1, Elec2).Burst(24).Circle(0.3f).Speed(rerouteR * 2, rerouteR * 3).Drag(4).Life(0.3f).Size(0.25f, 0.4f).Stretch()));
        Add("Smite", "boltEffect", Make("SmiteBolt",
            P("Bolt", Elec1, White).Burst(1).At(0, 2.6f).Size3(1.6f, 6).Life(0.2f),
            P("Bolt", Elec2, White).Burst(1, 0.08f).At(0.2f, 2.6f).Size3(1.2f, 5.5f).Life(0.15f),
            P("Spark", Elec1, Elec2).Burst(18).Circle(0.2f).Speed(3, 6).Life(0.25f, 0.4f).Size(0.2f, 0.35f).Stretch(),
            P("Ring", Elec2).Burst(1).Life(0.3f).Size(2.4f).Grow(),
            P("Dust", Grey, White).A(0.6f).Burst(6).Circle(0.3f).Speed(1, 2).Life(0.5f).Size(0.5f, 0.8f).Grow().Order(4)));
        Add("Tesla", "teslaCoil", Make("TeslaCoilTower", SkillVisual.FitMode.None, new Body { sprite = SpriteFolder + "/FxTeslaCoil.png", worldWidth = 1.25f, offset = new Vector2(0, 0.6f), upright = true },
            P("Spark", Elec1, Elec2).Rate(14).At(0, 1.4f).Circle(0.25f).Speed(1.5f, 3).Life(0.1f, 0.2f).Size(0.2f, 0.3f).Stretch(),
            P("Bolt", Elec1, White).Rate(4).At(0, 1.3f).Circle(0.4f).Life(0.1f, 0.15f).Size(0.4f, 0.6f).Rot(),
            P("Soft", Elec2).A(0.4f).Rate(4).At(0, 1.4f).Life(0.3f).Size(0.8f, 1.1f)));
        Add("Tesla", "zapEffect", Make("TeslaZap",
            P("Bolt", Elec1, White).Burst(3).Circle(0.3f).Life(0.12f, 0.2f).Size(0.5f, 0.8f).Rot(),
            P("Spark", Elec1, Elec2).Burst(8).Circle(0.2f).Speed(2, 4).Life(0.2f).Size(0.15f, 0.25f).Stretch()));

        // ---- Nature
        Add("Infect", "spores", Make("InfectSpores",
            P("Spore", White).Rate(35).Circle(0.3f).Life(0.25f, 0.4f).Size(0.3f, 0.5f).Spin(180),
            P("Spore", White).Rate(18).World().Circle(0.2f).Noise(0.4f).Life(0.5f, 0.8f).Size(0.2f, 0.35f).Shrink(),
            P("Soft", Spore).A(0.4f).Rate(6).Life(0.25f).Size(0.8f, 1)));
        Add("Nourish", "bloomEffect", Make("NourishBloom",
            P("Leaf", White, Nat2).Burst(14).Circle(0.3f).Speed(1.5f, 3).Drag(2).Life(0.5f, 0.8f).Size(0.3f, 0.45f).Spin(270),
            P("Plus", Nat2, C(204, 255, 144)).Burst(6).Circle(0.6f).Vel(0, 1.4f).Life(0.6f, 0.8f).Size(0.2f, 0.3f).FadeIn(),
            P("Ring", Nat1).Burst(1).Life(0.35f).Size(2.2f).Grow(),
            P("Heal", White).Burst(10).Circle(0.8f).Vel(0, 1).Life(0.5f, 0.7f).Size(0.15f, 0.25f)));
        Add("Siphon", "vines", Make("SiphonVines",
            P("Leaf", White, Nat2).Rate(14).Circle(0.7f, 0).Orbit(3).Life(0.6f, 0.8f).Size(0.25f, 0.4f).Spin(180),
            P("Chain", C(51, 105, 30), Nat1).Rate(6).Circle(0.6f, 0).Orbit(2).Life(0.6f).Size(0.35f).Rot(),
            P("Heal", Blood2, C(255, 138, 128)).Rate(10).Circle(0.5f).Vel(0, 1).Life(0.5f).Size(0.12f, 0.2f)));
        Add("Synthesize", "forestSpirit", Make("SynthesizeSpirit", SkillVisual.FitMode.None, new Body { sprite = SpriteFolder + "/FxSpirit.png", worldWidth = 1.2f, bob = 0.12f, upright = true },
            P("Leaf", White, Nat2).Rate(6).World().Circle(0.3f).Vel(0, -0.3f).Life(0.6f, 0.9f).Size(0.2f, 0.3f).Spin(180),
            P("Heal", White).Rate(8).World().Circle(0.4f).Life(0.4f, 0.6f).Size(0.1f, 0.18f)));

        // ---- Haunted
        Add("Curse", "curseAura", Make("CurseAura",
            P("Wisp", Ghost1, Ghost2).Rate(14).Circle(1.4f, 0.3f).Vel(0, 0.9f).Noise(0.4f).Life(0.7f, 1).Size(0.3f, 0.5f).FadeIn(),
            P("Rune", Ghost2, White).Rate(4).Circle(1.2f, 0).Orbit(1).Life(0.8f).Size(0.25f, 0.35f).FadeIn(),
            P("Soft", Ghost1).A(0.25f).Rate(3).Life(0.7f).Size(2.8f).Order(1)));
        Add("Echo", "sphere", Make("EchoSphere", SkillVisual.FitMode.None, new Body { sprite = SpriteFolder + "/FxOrb.png", worldWidth = 0.7f },
            P("Wisp", Ghost1, Ghost2).Rate(25).World().Circle(0.15f).Life(0.25f, 0.4f).Size(0.2f, 0.35f).Shrink(),
            P("Soft", Ghost2).A(0.5f).Rate(10).World().Life(0.2f).Size(0.5f, 0.7f)));
        float fracLen = F("Fracture", "length", 10), fracTime = F("Fracture", "duration", 2);
        Add("Fracture", "fractureLine", Make("FractureLine",
            P("Crack", Ghost1, Ghost2).Burst(12).At(fracLen / 2, 0).Edge(fracLen / 2).Life(fracTime * 0.9f, fracTime).Size(0.9f, 1.3f).Align().FadeIn().Order(1),
            P("Wisp", Ghost1, Ghost2).Rate(16).At(fracLen / 2, 0).Edge(fracLen / 2).Grav(-0.3f).Noise(0.3f).Life(0.5f, 0.8f).Size(0.2f, 0.35f),
            P("Soft", Ghost2).A(0.35f).Rate(10).At(fracLen / 2, 0).Edge(fracLen / 2).Life(0.4f).Size(0.6f, 0.9f).Order(1)));
        Add("Resonance", "beamEffect", Make("ResonancePulse",
            P("Ring", Ghost2).Burst(1).Life(0.2f).Size(1.4f).Grow(),
            P("Wisp", Ghost1, Ghost2).Burst(6).Circle(0.2f).Speed(1.5f, 2.5f).Life(0.2f, 0.3f).Size(0.2f, 0.3f)));
        Add("Shackle", "spectralChains", Make("ShackleChains",
            P("Chain", Ghost2, White).Rate(10).Circle(0.8f, 0).Orbit(2.5f).Life(0.6f, 0.8f).Size(0.35f, 0.45f).Rot().FadeIn(),
            P("Wisp", Ghost1, Ghost2).Rate(6).Circle(0.5f).Vel(0, 0.7f).Life(0.5f).Size(0.2f, 0.3f),
            P("Rune", Ghost2).A(0.7f).Rate(2).Life(0.6f).Size(0.5f).FadeIn().Order(1)));

        return list;
    }

    // ---------------------------------------------------------------- building
    static readonly Dictionary<string, Material> materials = new ();

    static GameObject Build(Fx fx, GameObject basePrefab, Material baseMat)
    {
        string path = $"{FxFolder}/{fx.name}.prefab";
        var root = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        try
        {
            root.name = fx.name;
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // The base prefab's own particle system stays silent; layers live under "Fit" so Radius fitting scales them all.
            ParticleSystem rootPs = root.GetComponent<ParticleSystem>();
            if (rootPs)
            {
                ResetModules(rootPs);
                ParticleSystem.MainModule main = rootPs.main;
                main.loop = false;
                main.duration = 0.1f;
                ParticleSystem.EmissionModule emission = rootPs.emission;
                emission.enabled = false;
                rootPs.GetComponent<ParticleSystemRenderer>().enabled = false;
            }

            var fitRoot = new GameObject("Fit").transform;
            fitRoot.SetParent(root.transform, false);

            var chargeLayers = new List<ParticleSystem>();
            var swellLayers = new List<Transform>();
            var releaseLayers = new List<ParticleSystem>();
            var releaseCounts = new List<int>();
            for (int i = 0; i < fx.layers.Count; i++)
            {
                L l = fx.layers[i];
                var go = new GameObject($"Layer{i} {l.tex}{(l.release ? " (release)" : "")}");
                go.transform.SetParent(fitRoot, false);
                ParticleSystem ps = go.AddComponent<ParticleSystem>();
                Configure(ps, l, baseMat);
                if (!fx.charge) continue;
                if (l.release)
                {
                    // Fired by SkillCharge.Finish with Emit, so it emits nothing by itself.
                    ParticleSystem.MainModule main = ps.main;
                    main.playOnAwake = false;
                    main.loop = false;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.enabled = false;
                    releaseLayers.Add(ps);
                    releaseCounts.Add(Mathf.Max(1, l.burst));
                }
                else
                {
                    chargeLayers.Add(ps);
                    if (l.swell) swellLayers.Add(go.transform);
                }
            }

            Transform body = null;
            if (fx.body != null)
            {
                Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(fx.body.sprite).OfType<Sprite>().FirstOrDefault();
                if (!sprite) Debug.LogWarning($"Create Skill Effects: {fx.name} has no sprite at {fx.body.sprite}.");
                else
                {
                    body = new GameObject("Body").transform;
                    body.SetParent(fx.fit == SkillVisual.FitMode.Radius ? fitRoot : root.transform, false);
                    body.localPosition = fx.body.offset;
                    body.localRotation = Quaternion.Euler(0, 0, fx.body.rotation);
                    body.localScale = Vector3.one * (fx.body.worldWidth / Mathf.Max(0.01f, sprite.bounds.size.x));
                    SpriteRenderer sr = body.gameObject.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingOrder = fx.body.order;
                    sr.sortingLayerName = SortingLayers.Effects;
                }
            }

            SkillVisual visual = root.GetComponent<SkillVisual>();
            if (!visual) visual = root.AddComponent<SkillVisual>();
            visual.Fit = fx.fit;
            visual.FitRoot = fitRoot;
            visual.Body = body;
            visual.Spin = fx.body?.spin ?? 0;
            visual.Bob = fx.body?.bob ?? 0;
            visual.KeepUpright = fx.body?.upright ?? false;

            if (fx.charge)
            {
                SkillCharge charge = root.GetComponent<SkillCharge>();
                if (!charge) charge = root.AddComponent<SkillCharge>();
                charge.Setup(chargeLayers.ToArray(), swellLayers.ToArray(), releaseLayers.ToArray(), releaseCounts.ToArray(), fitRoot);
            }

            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static void ResetModules(ParticleSystem ps)
    {
        if (ps is null) throw new System.ArgumentNullException(nameof(ps));
        var a = ps.velocityOverLifetime; a.enabled = false;
        var b = ps.limitVelocityOverLifetime; b.enabled = false;
        var c = ps.colorOverLifetime; c.enabled = false;
        var d = ps.sizeOverLifetime; d.enabled = false;
        var e = ps.rotationOverLifetime; e.enabled = false;
        var f = ps.noise; f.enabled = false;
        var g = ps.trails; g.enabled = false;
        var h = ps.textureSheetAnimation; h.enabled = false;
        var i = ps.forceOverLifetime; i.enabled = false;
        var j = ps.inheritVelocity; j.enabled = false;
        var k = ps.collision; k.enabled = false;
        var l = ps.subEmitters; l.enabled = false;
        var m = ps.lights; m.enabled = false;
        var n = ps.externalForces; n.enabled = false;
        var o = ps.colorBySpeed; o.enabled = false;
        var p = ps.sizeBySpeed; p.enabled = false;
        var q = ps.rotationBySpeed; q.enabled = false;
        var r = ps.trigger; r.enabled = false;
        var s = ps.customData; s.enabled = false;
    }

    static void Configure(ParticleSystem ps, L l, Material baseMat)
    {
        if (ps is null) throw new System.ArgumentNullException(nameof(ps));
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ResetModules(ps);

        ParticleSystem.MainModule main = ps.main;
        main.loop = l.loop;
        main.duration = l.loop ? 1 : Mathf.Max(0.2f, l.burstTime + 0.1f);
        main.playOnAwake = true;
        main.startDelay = 0;
        main.startLifetime = new ParticleSystem.MinMaxCurve(l.life1, l.life2);
        main.startSpeed = new ParticleSystem.MinMaxCurve(l.spd1, l.spd2);
        if (l.size3D)
        {
            main.startSize3D = true;
            main.startSizeX = l.size3.x;
            main.startSizeY = l.size3.y;
            main.startSizeZ = 1;
        }
        else
        {
            main.startSize3D = false;
            main.startSize = new ParticleSystem.MinMaxCurve(l.size1, l.size2);
        }
        main.startRotation = l.randomRot ? new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2) : new ParticleSystem.MinMaxCurve(0);
        main.startColor = StartColor(l);
        main.gravityModifier = l.gravity;
        main.simulationSpace = l.world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 300;
        main.stopAction = ParticleSystemStopAction.None;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = l.rate;
        emission.rateOverDistance = 0;
        emission.SetBursts(l.burst > 0 ? new[] { new ParticleSystem.Burst(l.burstTime, (short)l.burst) } : new ParticleSystem.Burst[0]);

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.position = l.offset;
        shape.rotation = Vector3.zero;
        shape.scale = Vector3.one;
        switch (l.shape)
        {
            case Shape.Point:
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.01f;
                shape.radiusThickness = 1;
                shape.arc = 360;
                break;
            case Shape.Circle:
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = Mathf.Max(0.01f, l.radius);
                shape.radiusThickness = l.thickness;
                shape.arc = l.arc;
                shape.rotation = new Vector3(0, 0, l.arcCenter - (l.arc < 360 ? l.arc / 2 : 0));
                break;
            case Shape.Edge:
                shape.shapeType = ParticleSystemShapeType.SingleSidedEdge;
                shape.radius = Mathf.Max(0.01f, l.radius);
                break;
            case Shape.Box:
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(l.box.x, l.box.y, 0);
                break;
        }

        if (l.vel != Vector2.zero || l.orbital != 0 || l.radial != 0)
        {
            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(l.vel.x);
            vel.y = new ParticleSystem.MinMaxCurve(l.vel.y);
            vel.z = new ParticleSystem.MinMaxCurve(0);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(l.orbital);
            vel.radial = new ParticleSystem.MinMaxCurve(l.radial);
        }

        if (l.drag > 0)
        {
            ParticleSystem.LimitVelocityOverLifetimeModule limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = new ParticleSystem.MinMaxCurve(100);
            limit.drag = new ParticleSystem.MinMaxCurve(l.drag);
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;
        }

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            l.fadeIn
                ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) }
                : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.55f), new GradientAlphaKey(0, 1) });
        col.color = new ParticleSystem.MinMaxGradient(fade);

        if (l.sizeCurve != SizeCurve.None)
        {
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            AnimationCurve curve = l.sizeCurve switch
            {
                SizeCurve.Shrink => AnimationCurve.Linear(0, 1, 1, 0),
                SizeCurve.Grow => new AnimationCurve(new Keyframe(0, 0.35f, 0, 2), new Keyframe(1, 1, 0.3f, 0)),
                _ => new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.3f, 1.1f), new Keyframe(1, 0.8f)),
            };
            size.size = new ParticleSystem.MinMaxCurve(1, curve);
        }

        if (l.spin != 0)
        {
            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-l.spin * Mathf.Deg2Rad, l.spin * Mathf.Deg2Rad);
        }

        if (l.noise > 0)
        {
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = new ParticleSystem.MinMaxCurve(l.noise);
            noise.frequency = 0.8f;
            noise.scrollSpeed = new ParticleSystem.MinMaxCurve(0.5f);
            noise.quality = ParticleSystemNoiseQuality.Low;
        }

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.enabled = true;
        renderer.sharedMaterial = MaterialFor(l.tex, baseMat);
        renderer.sortingOrder = l.order;
        renderer.sortingLayerName = SortingLayers.Effects;
        renderer.alignment = l.alignLocal ? ParticleSystemRenderSpace.Local : ParticleSystemRenderSpace.View;
        if (l.stretch > 0)
        {
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = l.stretch;
            renderer.velocityScale = 0.05f;
        }
        else renderer.renderMode = ParticleSystemRenderMode.Billboard;

        if (l.trail > 0)
        {
            ParticleSystem.TrailModule trails = ps.trails;
            trails.enabled = true;
            trails.mode = ParticleSystemTrailMode.PerParticle;
            trails.ratio = 1;
            trails.lifetime = new ParticleSystem.MinMaxCurve(l.trail);
            trails.dieWithParticles = true;
            trails.inheritParticleColor = true;
            trails.sizeAffectsWidth = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(0.6f, AnimationCurve.Linear(0, 1, 1, 0));
            var trailFade = new Gradient();
            trailFade.SetKeys(
                new[] { new GradientColorKey(Fire2, 0), new GradientColorKey(Fire1, 1) },
                new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0, 1) });
            trails.colorOverTrail = new ParticleSystem.MinMaxGradient(trailFade);
            renderer.trailMaterial = MaterialFor("Soft", baseMat);
        }
    }

    static ParticleSystem.MinMaxGradient StartColor(L l)
    {
        if (l.palette != null && l.palette.Length > 0)
        {
            var g = new Gradient { mode = GradientMode.Fixed };
            int n = Mathf.Min(8, l.palette.Length);
            var keys = new GradientColorKey[n];
            for (int i = 0; i < n; i++) keys[i] = new GradientColorKey(l.palette[i], (i + 1f) / n);
            g.SetKeys(keys, new[] { new GradientAlphaKey(l.alpha, 0), new GradientAlphaKey(l.alpha, 1) });
            return new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        }
        Color a = l.c1, b = l.c2;
        a.a *= l.alpha;
        b.a *= l.alpha;
        return new ParticleSystem.MinMaxGradient(a, b);
    }

    static Material MaterialFor(string tex, Material baseMat)
    {
        if (materials.TryGetValue(tex, out Material cached) && cached) return cached;
        string matPath = $"{MatFolder}/Fx{tex}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!mat)
        {
            mat = new Material(baseMat);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        if (Tex.TryGetValue(tex, out string texPath))
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (!texture) Debug.LogWarning($"Create Skill Effects: missing texture {texPath}.");
            mat.mainTexture = texture;
            EditorUtility.SetDirty(mat);
        }
        materials[tex] = mat;
        return mat;
    }

    // ---------------------------------------------------------------- import settings and folders
    static void ImportSprites()
    {
        if (!AssetDatabase.IsValidFolder(SpriteFolder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue;
            bool changed = ti.textureType != TextureImporterType.Sprite || ti.filterMode != FilterMode.Point
                || !Mathf.Approximately(ti.spritePixelsPerUnit, 8) || ti.textureCompression != TextureImporterCompression.Uncompressed;
            if (!changed) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 8;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
