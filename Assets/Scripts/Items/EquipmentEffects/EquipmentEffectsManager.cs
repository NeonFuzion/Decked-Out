using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class EquipmentEffectsManager : MonoBehaviour
{
    [Tooltip("Passes the player's kills to kill effects (ScriptableObjects/Events/Kill).")]
    [SerializeField] AttackDataEventChannelSO kill;
    [SerializeField] UnityEvent onDamageDealt, onDamageTaken, onDash, onKill;

    List<TimerPair> timePairs;
    List<PassiveEffect> passiveEffects;

    public UnityEvent OnDamageDealt { get => onDamageDealt; }
    public UnityEvent OnDamageTaken { get => onDamageTaken; }
    public UnityEvent OnDash { get => onDash; }
    public UnityEvent OnKill { get => onKill; }

    /// <summary>Kill hook with the killing hit, for effects that need the target or attacker.</summary>
    public event Action<AttackData> KillLanded;
    /// <summary>The player's hit landed: the hit (element, type) and what it did (targets, damage dealt). Lifesteal, Shrapnel.</summary>
    public event Action<AttackData, HitResult> DamageDealtDetailed;
    /// <summary>The player took a hit: the hit (attacker, element, type) and the damage taken. Reroute, Refract, Fortify.</summary>
    public event Action<AttackData, HitResult> DamageTakenDetailed;
    /// <summary>The player dashed. Vanish.</summary>
    public event Action Dashed;

    private void Awake()
    {
        timePairs = new List<TimerPair>();
        passiveEffects = new List<PassiveEffect>();

        kill.Subscribe(InvokeOnKill);
    }

    void OnDestroy()
    {
        if (kill) kill.Unsubscribe(InvokeOnKill);
    }

    // Update is called once per frame
    void Update()
    {
        for (int i = 0; i < timePairs.Count; i++)
        {
            TimerPair pair = timePairs[i];
            pair.IncrementTime(Time.deltaTime);

            if (pair.Time > 0) continue;
            timePairs.Remove(pair);
            i--;
            pair.OnFinish?.Invoke();
        }
    }

    public void AddTimerPair(UnityAction unityEvent, float waitTime, PassiveEffect equipmentEffect)
    {
        timePairs.Add(new (waitTime, unityEvent, equipmentEffect));
    }

    public void RemoveAllEffects()
    {
        onDamageDealt.RemoveAllListeners();
        onDamageTaken.RemoveAllListeners();
        onDash.RemoveAllListeners();
        onKill.RemoveAllListeners();

        timePairs.Clear();
        passiveEffects.Clear();
    }

    public void AddPassiveEffect(PassiveEffect equipmentEffect)
    {
        passiveEffects.Add(equipmentEffect);
    }

    public void RemovePassiveEffect(PassiveEffect equipmentEffect)
    {
        passiveEffects.Remove(equipmentEffect);
    }

    public void InvokeOnDamageDealt() => onDamageDealt?.Invoke();

    public void InvokeOnDamageDealt(AttackData hit, HitResult result)
    {
        onDamageDealt?.Invoke();
        DamageDealtDetailed?.Invoke(hit, result);
    }

    public void InvokeOnDamageTaken() => onDamageTaken?.Invoke();

    public void InvokeOnDamageTaken(AttackData hit, HitResult result)
    {
        onDamageTaken?.Invoke();
        DamageTakenDetailed?.Invoke(hit, result);
    }

    public void InvokeOnDash()
    {
        onDash?.Invoke();
        Dashed?.Invoke();
    }

    public void InvokeOnKill() => onKill?.Invoke();

    public void InvokeOnKill(AttackData killingHit)
    {
        onKill?.Invoke();
        KillLanded?.Invoke(killingHit);
    }
}

public class TimerPair
{
    float time;
    UnityEvent onFinish;
    PassiveEffect passiveEffect;

    public TimerPair(float time, UnityAction unityAction, PassiveEffect passiveEffect)
    {
        this.time = time;
        this.passiveEffect = passiveEffect;

        onFinish = new UnityEvent();
        onFinish.AddListener(unityAction);
    }

    public float Time { get => time; }
    public UnityEvent OnFinish { get => onFinish; }
    public PassiveEffect PassiveEffect { get => passiveEffect; }

    public void IncrementTime(float increment)
    {
        time -= increment;
    }

    public void AddTime(float increment)
    {
        time += increment;
    }
}