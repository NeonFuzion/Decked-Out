using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Analytics;

public class DamageObject : MonoBehaviour
{
    [SerializeField] int criticalHitFontSize, speed, criticalHitSpeed, lifeTime;
    [Tooltip("Colour of heal numbers. Damage numbers take their element's colour (ElementSO.DamageColor), white if untyped.")]
    [SerializeField] Color healingColor;

    float currentLifetime;

    TextMeshPro tmp;
    RectTransform rectTransform;
    Vector2 direction;

    void Awake()
    {
        tmp = GetComponent<TextMeshPro>();
        rectTransform = GetComponent<RectTransform>();
    }

    // Update is called once per frame
    void Update()
    {
        currentLifetime -= Time.deltaTime;
        rectTransform.localScale = Vector3.one * currentLifetime;
        transform.position -= (Vector3)direction.normalized * Time.deltaTime * speed * lifeTime;
        if (currentLifetime > 0) return;

        PrefabPool.Release(gameObject);
    }

    /// <summary>Shows a number flying away along <paramref name="direction"/>. A null element is untyped (white).</summary>
    public void Instantiate(int amount, bool isHeal, Vector2 direction, ElementSO element)
    {
        GetComponent<TextMeshPro>().SetText(Mathf.Abs(amount).ToString());
        this.direction = direction;
        currentLifetime = lifeTime;

        Color color = element ? element.DamageColor : Color.white;
        tmp.color = isHeal ? healingColor : color;
    }
}

public enum DamageType { None, CriticalHit, Heal }