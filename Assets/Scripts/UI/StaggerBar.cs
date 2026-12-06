using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class StaggerBar : MonoBehaviour
{
    [SerializeField] Image fill;
    [SerializeField] float lerpSpeed = 10f;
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
        if (Mathf.Abs(fill.fillAmount - targetFill) < 0.01f) return;
        fill.fillAmount = Mathf.Lerp(fill.fillAmount, targetFill, lerpSpeed * Time.deltaTime);
    }

    IEnumerator StaggerCoroutine(float stunDuration)
    {
        float elapsed = 0;
        isStaggered = true;
        fill.color = refillingColor;
        while (elapsed < stunDuration)
        {
            elapsed += Time.deltaTime;
            targetFill = Mathf.Lerp(0, 1, elapsed / stunDuration);
            yield return null;
        }
        isStaggered = false;
        fill.color = normalColor;
    }

    public void Initialize()
    {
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
