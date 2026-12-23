using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainCamera : MonoBehaviour
{
    [Tooltip("Glides the camera to the new room (ScriptableObjects/Events/RoomChanged).")]
    [SerializeField] VoidEventChannelSO roomChanged;
    [SerializeField] Transform target;
    [SerializeField] GameObject deathScreen;
    [SerializeField] Vector3 offset;
    [SerializeField] float dampening;

    Vector3 velocity;
    Vector3 position;            // where the camera rests; shake is added on top in LateUpdate
    bool cinematic;
    float shakeAmplitude, shakeDuration, shakeTimer;

    public static MainCamera Instance { get; private set; }

    /// <summary>True while a cutscene (PanTo/ReturnToTarget) has the camera, so it doesn't follow the player.</summary>
    public bool IsCinematic => cinematic;
    /// <summary>Where the camera sits when centred on its target, without the cursor lean.</summary>
    public Vector3 FollowPosition => target ? target.position + offset : position;

    void Awake()
    {
        Instance = this;
        position = transform.position;
    }

    void OnDestroy()
    {
        if (roomChanged) roomChanged.Unsubscribe(MoveCameraNonlinear);
        if (Instance == this) Instance = null;
    }

    // Start is called before the first frame update
    void Start()
    {
        roomChanged.Subscribe(MoveCameraNonlinear);

        velocity = Vector3.zero;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void FixedUpdate()
    {
        if (target == null || cinematic) return;
        Vector3 mouseBias = ((Vector3)MouseWorldPosition() - target.position) * 0.2f;
        mouseBias.z = 0;
        Vector3 movePos = target.position + mouseBias + offset;
        position = Vector3.SmoothDamp(position, movePos, ref velocity, dampening);
    }

    void LateUpdate()
    {
        Vector3 shake = Vector3.zero;
        if (shakeTimer > 0)
        {
            shakeTimer -= Time.deltaTime;
            shake = (Vector3)(Random.insideUnitCircle * shakeAmplitude * Mathf.Clamp01(shakeTimer / shakeDuration));
        }
        transform.position = position + shake;
    }

    /// <summary>Takes the camera from the player and glides it to a world point (eased in and out).</summary>
    public IEnumerator PanTo(Vector2 point, float duration)
    {
        cinematic = true;
        velocity = Vector3.zero;
        Vector3 to = (Vector3)point + offset;
        to.z = position.z;
        yield return Glide(() => to, duration);
    }

    /// <summary>Glides back onto the player, then hands the camera back to normal following.</summary>
    public IEnumerator ReturnToTarget(float duration)
    {
        cinematic = true;
        yield return Glide(() => { Vector3 p = FollowPosition; p.z = position.z; return p; }, duration);
        Release();
    }

    /// <summary>Ends a cutscene at once: the camera follows the player again from where it is.</summary>
    public void Release()
    {
        cinematic = false;
        velocity = Vector3.zero;
    }

    /// <summary>Puts the camera on the player at once (no cursor lean, no smoothing).</summary>
    public void SnapToTarget() => position = new (FollowPosition.x, FollowPosition.y, position.z);

    /// <summary>Shakes the view, fading out over the duration. A stronger shake replaces a weaker one.</summary>
    public void Shake(float amplitude, float duration)
    {
        if (shakeTimer > 0 && shakeAmplitude * Mathf.Clamp01(shakeTimer / shakeDuration) > amplitude) return;
        shakeAmplitude = amplitude;
        shakeDuration = Mathf.Max(duration, 0.01f);
        shakeTimer = shakeDuration;
    }

    IEnumerator Glide(System.Func<Vector3> destination, float duration)
    {
        Vector3 from = position;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / duration);
            k = k * k * k * (k * (6 * k - 15) + 10);   // smootherstep: gentle start and stop
            position = Vector3.LerpUnclamped(from, destination(), k);
            yield return null;
        }
        position = destination();
    }

    public void InitializeDeathScreen()
    {
        deathScreen.SetActive(true);
    }

    public void MoveCameraNonlinear()
    {
        position = target.position + offset;
        transform.position = position;
    }

    public void LoadMainMenu() => SceneHandler.SetScene(0);
    public void LoadVillage() => SceneHandler.SetScene(1);
    public void LoadDungeon() => SceneHandler.SetScene(2);

    public static Vector2 MousePixelPosition()
    {
        return Mouse.current.position.ReadValue();
    }

    /// <summary>When set, MouseWorldPosition returns this instead of the real cursor (tests aim skills with it).</summary>
    public static Vector2? AimOverride { get; set; }

    public static Vector2 MouseWorldPosition()
    {
        if (AimOverride.HasValue) return AimOverride.Value;
        return Camera.main.ScreenToWorldPoint(MousePixelPosition());
    }
}
