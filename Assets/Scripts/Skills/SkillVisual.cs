using UnityEngine;

/// <summary>
/// The look of a spawned skill object (made by Tools > Decked-Out > Create Skill Effects).
/// - Fit Radius: the "Fit" child is scaled by the object's Radius (effects are authored for radius 1).
/// - Fit Box: Box-shaped particle layers are stretched to the object's BoxSize (depth along its direction, width across).
/// - The body sprite can spin, bob and stay upright, and hides as soon as the object is released, while its
///   particles fade out (SkillObject waits for them before going back to the pool).
/// </summary>
[RequireComponent(typeof(SkillObject))]
public class SkillVisual : MonoBehaviour
{
    public enum FitMode { None, Radius, Box }

    [SerializeField] FitMode fit;
    [Tooltip("Scaled by the object's Radius when Fit is Radius.")]
    [SerializeField] Transform fitRoot;
    [SerializeField] Transform body;
    [Tooltip("Degrees per second the body turns.")]
    [SerializeField] float spin;
    [Tooltip("Height of the body's up-and-down float.")]
    [SerializeField] float bob;
    [Tooltip("Keep the body's sprite upright even when the object turns (summons, towers).")]
    [SerializeField] bool keepUpright;

    SkillObject skillObject;
    SpriteRenderer[] sprites;
    ParticleSystem[] boxLayers;
    Vector3[] boxBaseScale;
    Vector3 bodyBasePosition;
    Quaternion bodyBaseRotation;
    float appliedRadius = -1, spinAngle;
    Vector2 appliedBox = new (-1, -1);
    bool hidden;

    public FitMode Fit { get => fit; set => fit = value; }
    public Transform FitRoot { get => fitRoot; set => fitRoot = value; }
    public Transform Body { get => body; set => body = value; }
    public float Spin { get => spin; set => spin = value; }
    public float Bob { get => bob; set => bob = value; }
    public bool KeepUpright { get => keepUpright; set => keepUpright = value; }

    void Awake()
    {
        skillObject = GetComponent<SkillObject>();
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        if (body)
        {
            bodyBasePosition = body.localPosition;
            bodyBaseRotation = body.localRotation;
        }

        ParticleSystem[] all = GetComponentsInChildren<ParticleSystem>(true);
        int count = 0;
        foreach (ParticleSystem particles in all) if (particles.shape.enabled && particles.shape.shapeType == ParticleSystemShapeType.Box) count++;
        boxLayers = new ParticleSystem[count];
        boxBaseScale = new Vector3[count];
        count = 0;
        foreach (ParticleSystem particles in all)
        {
            if (!particles.shape.enabled || particles.shape.shapeType != ParticleSystemShapeType.Box) continue;
            boxLayers[count] = particles;
            boxBaseScale[count] = particles.shape.scale;
            count++;
        }
    }

    void OnEnable()
    {
        appliedRadius = -1;
        appliedBox = new Vector2(-1, -1);
        spinAngle = 0;
        SetHidden(false);
        if (fit == FitMode.Radius && fitRoot) fitRoot.localScale = Vector3.one;
    }

    void LateUpdate()
    {
        if (skillObject.IsReleased)
        {
            SetHidden(true);
            return;
        }

        if (fit == FitMode.Radius && fitRoot && !Mathf.Approximately(skillObject.Radius, appliedRadius))
        {
            appliedRadius = skillObject.Radius;
            fitRoot.localScale = Vector3.one * Mathf.Max(0.05f, appliedRadius);
        }
        else if (fit == FitMode.Box && skillObject.BoxSize != appliedBox)
        {
            appliedBox = skillObject.BoxSize;
            if (appliedBox != Vector2.zero)
            {
                for (int i = 0; i < boxLayers.Length; i++)
                {
                    ParticleSystem.ShapeModule shape = boxLayers[i].shape;
                    shape.scale = new Vector3(boxBaseScale[i].x * appliedBox.y, boxBaseScale[i].y * appliedBox.x, boxBaseScale[i].z);
                }
            }
        }

        if (!body) return;
        spinAngle += spin * Time.deltaTime;
        Quaternion turn = Quaternion.Euler(0, 0, spinAngle);
        if (keepUpright) body.rotation = turn;
        else body.localRotation = bodyBaseRotation * turn;
        if (bob != 0) body.localPosition = bodyBasePosition + Vector3.up * (Mathf.Sin((Time.time - skillObject.SpawnTime) * 4f) * bob);
    }

    void SetHidden(bool hide)
    {
        if (hidden == hide) return;
        hidden = hide;
        foreach (SpriteRenderer spriteRenderer in sprites) if (spriteRenderer) spriteRenderer.enabled = !hide;
    }
}
