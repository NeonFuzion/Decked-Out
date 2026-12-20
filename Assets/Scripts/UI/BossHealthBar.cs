using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The large boss health bar across the top of the screen. It builds its own overlay canvas, so it needs
/// no scene setup: BossHealthBar.Show(health, name) makes one and plays its entrance (slides in, then the
/// fill sweeps up to the boss's health). It follows the boss's Health from then on, with a pale trail that
/// catches up after each hit, and fades away once the boss dies.
/// </summary>
public class BossHealthBar : MonoBehaviour
{
    static readonly Color FrameColor = new (0.06f, 0.05f, 0.07f, 0.92f);
    static readonly Color BackColor = new (0.22f, 0.07f, 0.08f, 1f);
    static readonly Color FillColor = new (0.84f, 0.16f, 0.18f, 1f);
    static readonly Color TrailColor = new (1f, 0.86f, 0.55f, 1f);

    const float Width = 900, Height = 22, Border = 4;
    const float SlideDistance = 60, SlideDuration = 0.35f, SweepDuration = 1f;
    const float TrailDelay = 0.45f, TrailSpeed = 0.8f, FillSpeed = 4f;
    const float FadeDelay = 1f, FadeDuration = 0.6f;

    Health health;
    CanvasGroup group;
    RectTransform panel, fill, trail;
    float shown;          // fill on screen (0-1)
    float trailShown;
    float target;         // the boss's health
    float trailWait;
    bool revealing, hiding;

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

        panel = Rect("Panel", transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(Width + Border * 2, Height + Border * 2));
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
    }

    void OnDestroy()
    {
        if (!health) return;
        health.OnHealthChanged.RemoveListener(OnHealthChanged);
        health.Dying -= OnDying;
        health.OnDeath.RemoveListener(OnDying);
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
            panel.anchoredPosition = home + Vector2.up * SlideDistance * (1 - k);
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
        rect.anchoredPosition = new Vector2(0, 6);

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
