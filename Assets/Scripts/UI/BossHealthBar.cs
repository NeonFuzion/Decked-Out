using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The large boss health bar across the bottom of the screen. It builds its own overlay canvas, so it needs
/// no scene setup: BossHealthBar.Show(health, name) makes one and plays its entrance (slides in, then the
/// fill sweeps up to the boss's health). It follows the boss's Health from then on, with a pale trail that
/// catches up after each hit, and fades away once the boss dies. Under the health sits the boss's stagger bar
/// (refills in yellow while the boss is stunned), and above its left end a row of the boss's debuff icons.
/// </summary>
public class BossHealthBar : MonoBehaviour
{
    static readonly Color FrameColor = new (0.06f, 0.05f, 0.07f, 0.92f);
    static readonly Color BackColor = new (0.22f, 0.07f, 0.08f, 1f);
    static readonly Color FillColor = new (0.84f, 0.16f, 0.18f, 1f);
    static readonly Color TrailColor = new (1f, 0.86f, 0.55f, 1f);
    static readonly Color StaggerBackColor = new (0.16f, 0.15f, 0.18f, 1f);
    static readonly Color StaggerColor = new (0.92f, 0.92f, 0.95f, 1f);
    static readonly Color StaggerRefillColor = new (1f, 0.85f, 0.2f, 1f);
    static readonly Color IconFrameColor = new (0.06f, 0.05f, 0.07f, 0.85f);

    const float Width = 900, Height = 22, Border = 4;
    const float SlideDistance = 60, SlideDuration = 0.35f, SweepDuration = 1f;
    const float TrailDelay = 0.45f, TrailSpeed = 0.8f, FillSpeed = 4f;
    const float FadeDelay = 1f, FadeDuration = 0.6f;
    const float StaggerHeight = 7, StaggerGap = 3, IconSize = 32, IconGap = 4, DebuffRowGap = 4;

    Health health;
    CanvasGroup group;
    RectTransform panel, fill, trail;
    float shown;          // fill on screen (0-1)
    float trailShown;
    float target;         // the boss's health
    float trailWait;
    bool revealing, hiding;

    Stagger stagger;
    DebuffManager debuffs;
    RectTransform staggerFill, debuffRow;
    Image staggerImage;
    float staggerShown = 1, staggerTarget = 1;
    Coroutine staggerRefill;
    readonly Dictionary<Debuff, (GameObject root, Graphic count)> debuffIcons = new ();

    /// <summary>True once the entrance has finished and the bar shows the boss's real health.</summary>
    public bool IsRevealed { get; private set; }
    /// <summary>Health share the fill is showing now (0-1).</summary>
    public float DisplayedFill => shown;
    public string BossName { get; private set; }

    /// <summary>Makes a boss bar for this Health and starts its entrance.</summary>
    public static BossHealthBar Show(Health health, string bossName, string title = "")
    {
        var root = new GameObject("BossHealthBar", typeof(RectTransform));
        var bar = root.AddComponent<BossHealthBar>();
        bar.Build(bossName, title);
        bar.Bind(health);
        bar.StartCoroutine(bar.Reveal());
        return bar;
    }

    void Build(string bossName, string title)
    {
        BossName = bossName;

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        group.blocksRaycasts = false;
        group.interactable = false;

        panel = Rect("Panel", transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(Width + Border * 2, Height + Border * 2));
        Box(panel, FrameColor);
        RectTransform back = Rect("Back", panel, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-Border * 2, -Border * 2));
        Box(back, BackColor);
        trail = Stretch("Trail", back);
        Box(trail, TrailColor);
        fill = Stretch("Fill", back);
        Box(fill, FillColor);
        // A lighter strip along the top of the fill, so it doesn't read as a flat block.
        RectTransform shine = Rect("Shine", fill, new Vector2(0, 0.55f), Vector2.one, Vector2.zero, Vector2.zero);
        Box(shine, new Color(1, 1, 1, 0.14f));
        SetWidth(fill, 0);
        SetWidth(trail, 0);

        // Stagger: a thin strip under the health bar.
        RectTransform staggerFrame = Rect("Stagger", panel, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, StaggerHeight + Border));
        staggerFrame.pivot = new Vector2(0.5f, 1);
        staggerFrame.anchoredPosition = new Vector2(0, -StaggerGap);
        Box(staggerFrame, FrameColor);
        RectTransform staggerBack = Rect("Back", staggerFrame, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-Border, -Border));
        Box(staggerBack, StaggerBackColor);
        staggerFill = Stretch("Fill", staggerBack);
        Box(staggerFill, StaggerColor);
        staggerImage = staggerFill.GetComponent<Image>();
        SetWidth(staggerFill, 1);

        // Debuffs: a row of icons sitting right on top of the bar, at its left end (the name goes above them).
        debuffRow = Rect("Debuffs", panel, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(Width / 2, IconSize));
        debuffRow.pivot = new Vector2(0, 0);
        debuffRow.anchoredPosition = new Vector2(0, DebuffRowGap);
        var layout = debuffRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = IconGap;
        layout.childAlignment = TextAnchor.LowerLeft;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        Label(bossName, title, panel);
    }

    void Bind(Health health)
    {
        this.health = health;
        if (!health) return;
        health.OnHealthChanged.AddListener(OnHealthChanged);
        health.Dying += OnDying;
        health.OnDeath.AddListener(OnDying);
        target = CurrentShare();

        // The boss has no bar over its head, so its stagger and debuffs report here instead.
        stagger = health.GetComponent<Stagger>();
        if (stagger) stagger.Initialize(OnStaggerChanged, OnStaggered);
        debuffs = health.GetComponent<DebuffManager>();
        if (debuffs)
        {
            debuffs.Initialize(OnDebuffChanged);
            foreach (Debuff debuff in new List<Debuff>(debuffs.ActiveDebuffs)) OnDebuffChanged(debuff, debuffs.GetStackCount(debuff));
        }
    }

    void OnDestroy()
    {
        if (stagger) stagger.Uninitialize();
        if (debuffs) debuffs.Uninitialize();
        if (!health) return;
        health.OnHealthChanged.RemoveListener(OnHealthChanged);
        health.Dying -= OnDying;
        health.OnDeath.RemoveListener(OnDying);
    }

    // ------------------------------------------------------------------ stagger

    void OnStaggerChanged(float share)
    {
        staggerTarget = Mathf.Clamp01(share);
    }

    /// <summary>The boss is stunned: the bar is empty, and refills in yellow over the stun.</summary>
    void OnStaggered(float duration)
    {
        if (staggerRefill != null) StopCoroutine(staggerRefill);
        staggerRefill = StartCoroutine(RefillStagger(duration));
    }

    IEnumerator RefillStagger(float duration)
    {
        staggerImage.color = StaggerRefillColor;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            staggerShown = Mathf.Clamp01(t / duration);
            SetWidth(staggerFill, staggerShown);
            yield return null;
        }
        staggerShown = staggerTarget = 1;
        SetWidth(staggerFill, 1);
        staggerImage.color = StaggerColor;
        staggerRefill = null;
    }

    // ------------------------------------------------------------------ debuffs

    void OnDebuffChanged(Debuff debuff, int stacks)
    {
        if (!debuff) return;
        if (stacks <= 0)
        {
            if (debuffIcons.Remove(debuff, out var gone) && gone.root) Destroy(gone.root);
            return;
        }
        if (!debuffIcons.TryGetValue(debuff, out var icon) || !icon.root)
        {
            icon = MakeDebuffIcon(debuff);
            debuffIcons[debuff] = icon;
        }
        string text = stacks > 1 ? stacks.ToString() : "";
        if (icon.count is TextMeshProUGUI tmp) tmp.text = text;
        else if (icon.count is Text legacy) legacy.text = text;
    }

    (GameObject, Graphic) MakeDebuffIcon(Debuff debuff)
    {
        RectTransform root = Rect(debuff.name, debuffRow, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(IconSize, IconSize));
        Box(root, IconFrameColor);
        RectTransform art = Rect("Icon", root, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-4, -4));
        var sprite = art.gameObject.AddComponent<Image>();
        sprite.sprite = debuff.Sprite;
        sprite.preserveAspect = true;
        sprite.raycastTarget = false;

        RectTransform countRect = Rect("Stacks", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Graphic count;
        if (TMP_Settings.defaultFontAsset)
        {
            var label = countRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = 16;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.BottomRight;
            label.outlineWidth = 0.25f;
            count = label;
        }
        else
        {
            var label = countRect.gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 16;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.LowerRight;
            count = label;
        }
        count.color = Color.white;
        count.raycastTarget = false;
        return (root.gameObject, count);
    }

    float CurrentShare() => health && health.MaxHP > 0 ? Mathf.Clamp01((float)health.HP / health.MaxHP) : 1;

    void OnHealthChanged(float share)
    {
        float old = target;
        target = Mathf.Clamp01(share);
        if (target < old) trailWait = TrailDelay;
    }

    void OnDying()
    {
        target = 0;
        if (!hiding) StartCoroutine(Hide());
    }

    IEnumerator Reveal()
    {
        revealing = true;
        Vector2 home = panel.anchoredPosition;
        for (float t = 0; t < SlideDuration; t += Time.deltaTime)
        {
            float k = 1 - Mathf.Pow(1 - t / SlideDuration, 3);
            group.alpha = k;
            panel.anchoredPosition = home + Vector2.down * SlideDistance * (1 - k);   // rises from the bottom edge
            yield return null;
        }
        group.alpha = 1;
        panel.anchoredPosition = home;

        // The fill charges up from empty to the boss's health.
        for (float t = 0; t < SweepDuration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0, 1, t / SweepDuration);
            shown = trailShown = k * CurrentShare();
            Apply();
            yield return null;
        }
        target = CurrentShare();
        shown = trailShown = target;
        Apply();
        revealing = false;
        IsRevealed = true;
    }

    IEnumerator Hide()
    {
        hiding = true;
        while (revealing) yield return null;
        yield return new WaitForSeconds(FadeDelay);
        float start = group.alpha;
        for (float t = 0; t < FadeDuration; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(start, 0, t / FadeDuration);
            yield return null;
        }
        Destroy(gameObject);
    }

    void Update()
    {
        if (!health && !hiding) OnDying();   // the boss was removed some other way
        if (revealing) return;

        shown = Mathf.MoveTowards(shown, target, Mathf.Max(Mathf.Abs(target - shown) * 10, FillSpeed * 0.1f) * Time.deltaTime);
        if (trailShown < shown) trailShown = shown;   // healing: the trail never sits under the fill
        else if ((trailWait -= Time.deltaTime) <= 0) trailShown = Mathf.MoveTowards(trailShown, shown, TrailSpeed * Time.deltaTime);
        Apply();

        if (staggerRefill == null && !Mathf.Approximately(staggerShown, staggerTarget))
        {
            staggerShown = Mathf.MoveTowards(staggerShown, staggerTarget, Mathf.Max(Mathf.Abs(staggerTarget - staggerShown) * 10, 0.4f) * Time.deltaTime);
            SetWidth(staggerFill, staggerShown);
        }
    }

    void Apply()
    {
        SetWidth(fill, shown);
        SetWidth(trail, trailShown);
    }

    // ------------------------------------------------------------------ building helpers

    static void SetWidth(RectTransform rect, float share)
    {
        if (rect is null) throw new System.ArgumentNullException(nameof(rect));
        rect.anchorMax = new Vector2(Mathf.Clamp01(share), 1);
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        rect.pivot = new Vector2(0, 0.5f);
        return rect;
    }

    static void Box(RectTransform rect, Color color)
    {
        if (rect is null) throw new System.ArgumentNullException(nameof(rect));
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    static void Label(string bossName, string title, RectTransform parent)
    {
        RectTransform rect = Rect("Name", parent, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(Width, 44));
        rect.pivot = new Vector2(0.5f, 0);
        rect.anchoredPosition = new Vector2(0, DebuffRowGap + IconSize + 6);   // above the debuff row

        if (TMP_Settings.defaultFontAsset)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = string.IsNullOrEmpty(title) ? bossName : $"{bossName}  <size=65%><alpha=#B0>{title}";
            label.fontSize = 30;
            label.alignment = TextAlignmentOptions.Bottom;
            label.color = Color.white;
            label.fontStyle = FontStyles.Bold;
            label.raycastTarget = false;
        }
        else
        {
            var label = rect.gameObject.AddComponent<Text>();
            label.text = string.IsNullOrEmpty(title) ? bossName : $"{bossName}  -  {title}";
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 28;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.LowerCenter;
            label.color = Color.white;
            label.raycastTarget = false;
        }
    }
}
