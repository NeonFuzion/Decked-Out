using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row of the player's buff icons (from <see cref="PlayerBuffs"/>), top-left under the health and mana bars.
/// Builds its own icons, so it needs no prefab. PlayerUI creates one under its resource bars if the scene has none;
/// timed buffs darken clockwise as they run out.
/// </summary>
public class BuffBar : MonoBehaviour
{
    static readonly Color FrameColor = new (0.08f, 0.07f, 0.1f, 0.85f);
    static readonly Color ShadeColor = new (0, 0, 0, 0.6f);
    static Sprite white;   // a Filled Image draws nothing radial without a sprite
    static Sprite White => white ? white : white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));

    [SerializeField] float iconSize = 40, spacing = 6;

    PlayerBuffs buffs;
    readonly List<(PlayerBuffs.Entry entry, RectTransform root, Image shade)> icons = new ();

    /// <summary>Makes a bar under a group of HUD bars (all of its visible children), left-aligned with them.</summary>
    public static BuffBar CreateBelow(RectTransform group, float gap = 10)
    {
        if (group is null) throw new System.ArgumentNullException(nameof(group));
        Canvas.ForceUpdateCanvases();

        // The lowest and leftmost point of everything drawn in the group.
        Vector3[] corners = new Vector3[4];
        float minX = float.MaxValue, minY = float.MaxValue;
        foreach (Graphic graphic in group.GetComponentsInChildren<Graphic>())
        {
            graphic.rectTransform.GetWorldCorners(corners);
            minX = Mathf.Min(minX, corners[0].x);
            minY = Mathf.Min(minY, corners[0].y);
        }
        if (minX == float.MaxValue)
        {
            group.GetWorldCorners(corners);
            minX = corners[0].x;
            minY = corners[0].y;
        }

        var rect = new GameObject("BuffBar", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(group.parent, false);
        rect.anchorMin = rect.anchorMax = group.anchorMin;   // follows the same screen corner as the bars
        rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(600, 40);
        float scale = rect.lossyScale.y > 0 ? rect.lossyScale.y : 1;
        rect.position = new Vector3(minX, minY - gap * scale, rect.position.z);

        var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        BuffBar bar = rect.gameObject.AddComponent<BuffBar>();
        layout.spacing = bar.spacing;
        return bar;
    }

    public void Bind(PlayerBuffs buffs)
    {
        if (this.buffs) this.buffs.Changed -= Rebuild;
        this.buffs = buffs;
        if (buffs) buffs.Changed += Rebuild;
        Rebuild();
    }

    void OnDestroy()
    {
        if (buffs) buffs.Changed -= Rebuild;
    }

    void Rebuild()
    {
        foreach (var icon in icons) if (icon.root) Destroy(icon.root.gameObject);
        icons.Clear();
        if (!buffs) return;
        foreach (PlayerBuffs.Entry entry in buffs.Entries) icons.Add(MakeIcon(entry));
    }

    (PlayerBuffs.Entry, RectTransform, Image) MakeIcon(PlayerBuffs.Entry entry)
    {
        RectTransform root = NewRect("Buff", transform);
        root.sizeDelta = new Vector2(iconSize, iconSize);
        Image frame = root.gameObject.AddComponent<Image>();
        frame.color = FrameColor;
        frame.raycastTarget = false;

        RectTransform art = NewRect("Icon", root);
        art.anchorMin = Vector2.zero;
        art.anchorMax = Vector2.one;
        art.offsetMin = new Vector2(3, 3);
        art.offsetMax = new Vector2(-3, -3);
        Image sprite = art.gameObject.AddComponent<Image>();
        sprite.sprite = entry.Icon;
        sprite.preserveAspect = true;
        sprite.raycastTarget = false;
        if (!entry.Icon) sprite.color = new Color(1, 1, 1, 0.25f);

        RectTransform shadeRect = NewRect("Countdown", root);
        shadeRect.anchorMin = Vector2.zero;
        shadeRect.anchorMax = Vector2.one;
        shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
        Image shade = shadeRect.gameObject.AddComponent<Image>();
        shade.sprite = White;
        shade.color = ShadeColor;
        shade.type = Image.Type.Filled;
        shade.fillMethod = Image.FillMethod.Radial360;
        shade.fillOrigin = (int)Image.Origin360.Top;
        shade.fillClockwise = true;
        shade.fillAmount = 0;
        shade.raycastTarget = false;
        return (entry, root, shade);
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    void Update()
    {
        foreach (var (entry, _, shade) in icons)
        {
            if (!shade) continue;
            shade.fillAmount = entry.ShowsCountdown ? 1 - entry.Remaining / entry.Duration : 0;
        }
    }
}
