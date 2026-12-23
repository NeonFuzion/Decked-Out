using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Set-up for item lists in scroll views (the crafting menu's recipes, the inventory grid): a faster mouse wheel,
/// and a content area that's only as tall as its items, so the list stops at the last one instead of scrolling
/// into empty space.
/// </summary>
public static class ScrollMenu
{
    /// <summary>Pixels per mouse-wheel notch (the scene had 1, which barely moved).</summary>
    public const float WheelSpeed = 45f;

    /// <summary>Tunes the scroll view that holds <paramref name="content"/>. Safe to call more than once.</summary>
    public static void Setup(Transform content, float wheelSpeed = WheelSpeed)
    {
        if (content is null) throw new System.ArgumentNullException(nameof(content));
        ScrollRect scroll = content.GetComponentInParent<ScrollRect>(true);
        if (!scroll) return;

        scroll.scrollSensitivity = wheelSpeed;
        scroll.movementType = ScrollRect.MovementType.Clamped;   // no rubber-banding past the ends

        // Size the content to its items (its layout group's preferred height), top-anchored so it grows down.
        RectTransform rect = scroll.content ? scroll.content : content as RectTransform;
        if (!rect) return;
        ContentSizeFitter fitter = rect.GetComponent<ContentSizeFitter>();
        if (!fitter) fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
    }

    /// <summary>
    /// Turns a panel that lays out its children with a <see cref="GridLayoutGroup"/> into a vertical scroll view,
    /// at runtime: the slots move into a masked content area, and a thin scrollbar on the right appears only when
    /// the grid is taller than the panel. Returns the new parent of the slots. Safe to call more than once.
    /// </summary>
    public static RectTransform MakeGridScrollable(RectTransform panel, float scrollbarWidth = 12f)
    {
        if (panel is null) throw new System.ArgumentNullException(nameof(panel));
        ScrollRect existing = panel.GetComponent<ScrollRect>();
        if (existing && existing.content) return existing.content;

        Transform[] slots = new Transform[panel.childCount];
        for (int i = 0; i < slots.Length; i++) slots[i] = panel.GetChild(i);

        RectTransform viewport = NewRect("Viewport", panel);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();   // clips slots and their clicks outside the panel

        RectTransform content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        // Move the grid layout from the panel to the content, fixing the column count so it never reflows.
        GridLayoutGroup oldGrid = panel.GetComponent<GridLayoutGroup>();
        GridLayoutGroup grid = content.gameObject.AddComponent<GridLayoutGroup>();
        if (oldGrid)
        {
            grid.padding = oldGrid.padding;
            grid.cellSize = oldGrid.cellSize;
            grid.spacing = oldGrid.spacing;
            grid.startCorner = oldGrid.startCorner;
            grid.startAxis = oldGrid.startAxis;
            grid.childAlignment = oldGrid.childAlignment;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = oldGrid.constraint == GridLayoutGroup.Constraint.FixedColumnCount
                ? oldGrid.constraintCount
                : Mathf.Max(1, Mathf.FloorToInt((panel.rect.width - oldGrid.padding.horizontal + oldGrid.spacing.x)
                                                / (oldGrid.cellSize.x + oldGrid.spacing.x)));
            oldGrid.enabled = false;
            Object.Destroy(oldGrid);
        }

        foreach (Transform slot in slots) slot.SetParent(content, false);

        // Scrollbar: a faint track with a handle, inset into the panel's right padding.
        float inset = 4f;
        RectTransform bar = NewRect("Scrollbar", panel);
        bar.anchorMin = new Vector2(1, 0);
        bar.anchorMax = new Vector2(1, 1);
        bar.pivot = new Vector2(1, 0.5f);
        bar.sizeDelta = new Vector2(scrollbarWidth, -2 * inset);
        bar.anchoredPosition = new Vector2(-inset, 0);
        Image track = bar.gameObject.AddComponent<Image>();
        track.color = new Color(0, 0, 0, 0.2f);

        RectTransform area = NewRect("Sliding Area", bar);
        Stretch(area);
        RectTransform handle = NewRect("Handle", area);
        Stretch(handle);
        Image handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = new Color(0.42f, 0.27f, 0.13f, 0.9f);

        Scrollbar scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        ScrollRect scroll = existing ? existing : panel.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scroll.verticalScrollbarSpacing = 0;

        Setup(content);
        Refresh(content);
        return content;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>Call after adding or hiding items, so the content height and scroll position update this frame.</summary>
    public static void Refresh(Transform content)
    {
        if (content is null) throw new System.ArgumentNullException(nameof(content));
        ScrollRect scroll = content.GetComponentInParent<ScrollRect>(true);
        RectTransform rect = scroll && scroll.content ? scroll.content : content as RectTransform;
        if (!rect) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        RectTransform view = scroll ? (scroll.viewport ? scroll.viewport : (RectTransform)scroll.transform) : null;
        if (view && rect.rect.height <= view.rect.height) scroll.verticalNormalizedPosition = 1;   // fits: show from the top
    }
}
