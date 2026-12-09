using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] GameObject deathScreen;
    [SerializeField] Vector3 offset;
    [SerializeField] float dampening;

    Vector3 velocity;

    // Start is called before the first frame update
    void Start()
    {
        EventManager.OnRoomChanged.AddListener(MoveCameraNonlinear);

        velocity = Vector3.zero;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void FixedUpdate()
    {
        if (target == null) return;
        Vector3 mouseBias = ((Vector3)MouseWorldPosition() - target.position) * 0.2f;
        Vector3 movePos = target.position + mouseBias + offset;
        transform.position = Vector3.SmoothDamp(transform.position, movePos, ref velocity, dampening);
    }

    public void InitializeDeathScreen()
    {
        deathScreen.SetActive(true);
    }

    public void MoveCameraNonlinear()
    {
        transform.position = target.position + offset;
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
