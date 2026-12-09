using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] Image fill;
    [SerializeField] float lerpSpeed = 10f;
    [Tooltip("Slowest the bar moves, in full bars per second, so a drain to empty always finishes quickly (4 = 0.25 s).")]
    [SerializeField] float minSpeed = 4f;

    float targetFill;
    Transform followTarget;

    void Start()
    {
        targetFill = 1;
        fill.fillAmount = targetFill;
    }

    void Update()
    {
        if (followTarget) transform.position = followTarget.position;

        if (fill.fillAmount == targetFill) return;
        float step = Mathf.Max(Mathf.Abs(targetFill - fill.fillAmount) * lerpSpeed, minSpeed) * Time.deltaTime;
        fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, targetFill, step);
    }

    public void Initialize(Transform followTarget = null, int currentHealth = 1)
    {
        this.followTarget = followTarget;

        targetFill = currentHealth;
        fill.fillAmount = currentHealth;
    }

    public void SetFill(float percentage)
    {
        targetFill = Mathf.Clamp01(percentage);
    }
}
