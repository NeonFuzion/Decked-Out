using UnityEngine;

/// <summary>Carries a hit: Kill (raised by the Player once per kill it lands, with the killing hit).</summary>
[CreateAssetMenu(menuName = "Events/Attack Data Event Channel")]
public class AttackDataEventChannelSO : EventChannelSO<AttackData> { }
