using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class StaggerBar : MonoBehaviour
{
    [SerializeField] Image fill;
    [SerializeField] float lerpSpeed = 10f;
    [Tooltip("Slowest the bar moves, in full bars per second, so a drain to empty always finishes quickly (4 = 0.25 s).")]
    [SerializeField] float minSpeed = 4f;
    [SerializeField] Color normalColor = Color.white, refillingColor = Color.yellow;

    float targetFill;
    bool isStaggered;

    void Start()
    {
        Initialize();
    }

    void Update()
    {
        if (isStaggered) return;
        if (fill.fillAmount == targetFill) return;
        float step = Mathf.Max(Mathf.Abs(targetFill - fill.fillAmount) * lerpSpeed, minSpeed) * Time.deltaTime;
        fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, targetFill, step);
    }

    IEnumerator StaggerCoroutine(float stunDuration)
    {
        // Stagger waits for the bar to drain before the stun starts (Stagger.breakDelay), so it is empty here.
        float elapsed = 0;
        isStaggered = true;
        fill.color = refillingColor;
        fill.fillAmount = 0;
        while (elapsed < stunDuration)
        {
            elapsed += Time.deltaTime;
            fill.fillAmount = Mathf.Clamp01(elapsed / stunDuration);
            yield return null;
        }
        fill.fillAmount = 1;
        targetFill = 1;
        isStaggered = false;
        fill.color = normalColor;
    }

    public void Initialize()
    {
        StopAllCoroutines();
        isStaggered = false;
        targetFill = 1;
        fill.color = normalColor;
        fill.fillAmount = 1;
    }

    public void SetFill(float percentage)
    {
        targetFill = Mathf.Clamp01(percentage);
    }

    public void SetRefilling(float duration)
    {
        StartCoroutine(StaggerCoroutine(duration));
    }
}
