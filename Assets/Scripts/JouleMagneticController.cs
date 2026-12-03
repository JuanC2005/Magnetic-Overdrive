using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(GameplayInputRouter))]
public class JouleMagneticController : MonoBehaviour
{
    [Header("Guante")]
    [SerializeField] private GameObject glovePrefab;
    [SerializeField] private float gloveScale = 0.2f;
    [SerializeField] private MagneticPolarity startingPolarity = MagneticPolarity.Red;
    [SerializeField] private Material ropeMaterial;

    [Header("Apuntado")]
    [SerializeField] private Camera aimCamera;
    [SerializeField] private float magnetRange = 35f;
    [SerializeField] private float aimAssistRadius = 0.6f;
    [SerializeField] private LayerMask aimMask = ~0;

    [Header("Cuerda fisica")]
    [SerializeField] private float ropeSpring = 22f;
    [SerializeField] private float ropeDamping = 8f;
    [SerializeField] private float climbSpeed = 5f;
    [SerializeField] private float releaseImpulse = 8f;

    [Header("Overdrive")]
    [SerializeField] private float maxEnergy = 100f;
    [SerializeField] private float energyRegeneration = 12f;
    [SerializeField] private float overdriveCost = 35f;
    [SerializeField] private float overdriveChargeTime = 0.25f;

    private Animator animator;
    private Rigidbody body;
    private GameplayInputRouter input;
    private JouleCameraFollow cameraRig;
    private MagneticRope rope;
    private MagneticTarget currentTarget;
    private MagneticTarget aimTarget;
    private GameObject gloveInstance;
    private Transform emitPoint;
    private Light emitLight;
    private MaterialPropertyBlock propertyBlock;
    private MagneticPolarity polarity;
    private Vector3 aimPoint;
    private float climbInput;
    private float energy;
    private float overdriveTimer;
    private float missTimer;
    private bool interactHeld;
    private bool pulling;
    private bool overdriveTriggered;
    private bool wasAttached;
    private float ropeLength;

    public MagneticPolarity Polarity => polarity;
    public MagneticTarget CurrentTarget => currentTarget;
    public MagneticTarget AimTarget => aimTarget;
    public MagneticTargetKind AimKind => aimTarget != null ? aimTarget.Kind : MagneticTargetKind.Other;
    public Vector3 AimPoint => aimPoint;
    public float EnergyNormalized => maxEnergy <= 0f ? 0f : energy / maxEnergy;
    public bool IsPulling => pulling;
    public bool IsAttached => currentTarget != null && rope != null && rope.HasTarget;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        body = GetComponent<Rigidbody>();
        input = GetComponent<GameplayInputRouter>();
        cameraRig = FindFirstObjectByType<JouleCameraFollow>();
        propertyBlock = new MaterialPropertyBlock();
        polarity = startingPolarity;
        energy = maxEnergy;
    }

    private void OnEnable()
    {
        if (input == null)
        {
            return;
        }

        input.AttackStarted += FireOrRelease;
        input.InteractStarted += BeginInteract;
        input.InteractCanceled += EndInteract;
        input.MoveChanged += OnMove;
        input.PreviousPerformed += TogglePolarity;
        input.NextPerformed += TogglePolarity;
    }

    private void Start()
    {
        if (aimCamera == null)
        {
            aimCamera = Camera.main;
        }

        AttachGlove();
        CreateRope();
        ApplyPolarityVisuals();
    }

    private void OnDisable()
    {
        if (input == null)
        {
            return;
        }

        input.AttackStarted -= FireOrRelease;
        input.InteractStarted -= BeginInteract;
        input.InteractCanceled -= EndInteract;
        input.MoveChanged -= OnMove;
        input.PreviousPerformed -= TogglePolarity;
        input.NextPerformed -= TogglePolarity;
    }

    private void Update()
    {
        UpdateAim();

        bool attached = IsAttached;
        if (wasAttached && !attached)
        {
            body.useGravity = true;
            currentTarget = null;
            pulling = false;
            SetClimbing(0f);
            SetSwinging(false);
            SetAnimatorBool("PullRope", false);
        }

        wasAttached = attached;

        if (!attached)
        {
            if (rope != null && rope.HasTarget)
            {
                missTimer -= Time.deltaTime;
                if (missTimer <= 0f)
                {
                    rope.Clear();
                }
            }

            energy = Mathf.Min(maxEnergy, energy + energyRegeneration * Time.deltaTime);
            return;
        }

        if (!interactHeld)
        {
            SetClimbing(climbInput);
            SetSwinging(Mathf.Abs(climbInput) <= 0.01f && currentTarget.Kind == MagneticTargetKind.Anchor);
        }

        if (interactHeld)
        {
            if (!pulling)
            {
                BeginPull();
            }

            overdriveTimer += Time.deltaTime;
            if (!overdriveTriggered && overdriveTimer >= overdriveChargeTime)
            {
                ActivateOverdrive();
            }
        }
        else
        {
            energy = Mathf.Min(maxEnergy, energy + energyRegeneration * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (!IsAttached || currentTarget == null)
        {
            return;
        }

        body.useGravity = false;
        Vector3 anchor = currentTarget.transform.position;
        Vector3 toAnchor = anchor - transform.position;
        float distance = toAnchor.magnitude;
        Vector3 direction = distance > 0.001f ? toAnchor / distance : Vector3.up;
        Vector3 radialVelocity = Vector3.Project(body.linearVelocity, direction);
        float radialError = distance - ropeLength;
        Vector3 springForce = direction * (radialError * ropeSpring) - radialVelocity * ropeDamping;
        body.AddForce(springForce, ForceMode.Acceleration);

        if (Mathf.Abs(climbInput) > 0.01f)
        {
            body.AddForce(direction * (climbInput * climbSpeed), ForceMode.Acceleration);
        }

        if (pulling && currentTarget.Kind != MagneticTargetKind.Anchor)
        {
            body.AddForce(direction * 10f, ForceMode.Acceleration);
        }

        if (cameraRig != null && (pulling || currentTarget.Kind != MagneticTargetKind.Anchor))
        {
            cameraRig.FaceTargetForward(1f - Mathf.Exp(-12f * Time.fixedDeltaTime));
        }
    }

    public void SetPolarity(MagneticPolarity value)
    {
        polarity = value;
        ApplyPolarityVisuals();
    }

    public void TogglePolarity()
    {
        SetPolarity(polarity == MagneticPolarity.Red ? MagneticPolarity.Cyan : MagneticPolarity.Red);
    }

    public void SetClimbing(float speed)
    {
        SetAnimatorBool("RopeClimb", Mathf.Abs(speed) > 0.01f);
        SetAnimatorFloat("ClimbSpeed", speed);
    }

    public void SetSwinging(bool value)
    {
        SetAnimatorBool("Swinging", value);
    }

    public void ReleaseMagnet(bool launch)
    {
        if (!IsAttached && (rope == null || !rope.HasTarget))
        {
            return;
        }

        Vector3 releaseDirection = cameraRig != null ? cameraRig.Forward : transform.forward;
        MagneticTarget releasedTarget = currentTarget;
        if (releasedTarget != null)
        {
            releasedTarget.OnMagneticRelease(this);
        }

        rope?.Clear();
        currentTarget = null;
        pulling = false;
        interactHeld = false;
        overdriveTriggered = false;
        wasAttached = false;
        SetAnimatorBool("PullRope", false);
        SetClimbing(0f);
        SetSwinging(false);
        body.useGravity = true;

        if (launch)
        {
            body.AddForce((releaseDirection + Vector3.up * 0.35f).normalized * releaseImpulse, ForceMode.VelocityChange);
        }
    }

    private void FireOrRelease()
    {
        if (IsAttached || (rope != null && rope.HasTarget))
        {
            ReleaseMagnet(false);
            return;
        }

        FireMagnet();
    }

    public void FireMagnet()
    {
        if (rope == null || emitPoint == null)
        {
            return;
        }

        SetAnimatorTrigger("MagnetThrow");
        if (cameraRig != null)
        {
            cameraRig.FaceTargetForward(1f - Mathf.Exp(-20f * Time.deltaTime));
        }

        Vector3 destination = aimTarget != null ? aimPoint : (aimCamera != null ? aimCamera.transform.position + aimCamera.transform.forward * 5f : transform.position + transform.forward * 5f);
        currentTarget = aimTarget;
        rope.Fire(destination, currentTarget);
        missTimer = 0.35f;

        if (currentTarget == null)
        {
            SetSwinging(false);
            return;
        }

        ropeLength = Mathf.Max(1.5f, Vector3.Distance(transform.position, currentTarget.transform.position));
        currentTarget.OnMagneticPull(this);
        SetSwinging(currentTarget.Kind == MagneticTargetKind.Anchor);
    }

    private void BeginInteract()
    {
        if (!IsAttached)
        {
            return;
        }

        interactHeld = true;
        overdriveTimer = 0f;
        overdriveTriggered = false;
        BeginPull();
    }

    private void EndInteract()
    {
        interactHeld = false;
        overdriveTimer = 0f;
        overdriveTriggered = false;
        pulling = false;
        SetAnimatorBool("PullRope", false);
        if (IsAttached)
        {
            currentTarget.OnMagneticRelease(this);
        }
    }

    private void BeginPull()
    {
        if (currentTarget == null)
        {
            return;
        }

        pulling = true;
        SetClimbing(0f);
        SetSwinging(false);
        SetAnimatorBool("PullRope", true);
        currentTarget.OnMagneticPull(this);
    }

    public void ActivateOverdrive()
    {
        if (energy < overdriveCost)
        {
            return;
        }

        energy -= overdriveCost;
        overdriveTriggered = true;
        SetAnimatorTrigger("Overdrive");
        rope?.Pulse();
        currentTarget?.OnOverdrive(this);
    }

    private void OnMove(Vector2 value)
    {
        climbInput = value.y;
    }

    private void UpdateAim()
    {
        if (aimCamera == null)
        {
            aimTarget = null;
            return;
        }

        Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        aimPoint = ray.origin + ray.direction * magnetRange;
        aimTarget = null;
        RaycastHit[] hits = Physics.SphereCastAll(ray, aimAssistRadius, magnetRange, aimMask, QueryTriggerInteraction.Collide);
        float closest = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            MagneticTarget candidate = hit.collider.GetComponentInParent<MagneticTarget>();
            if (candidate == null || !candidate.CanBeMagnetized || hit.distance >= closest)
            {
                continue;
            }

            closest = hit.distance;
            aimTarget = candidate;
            aimPoint = hit.point;
        }
    }

    private void AttachGlove()
    {
        if (glovePrefab == null || animator == null)
        {
            Debug.LogError("JouleMagneticController necesita glovePrefab y Animator Humanoid.", this);
            return;
        }

        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (hand == null)
        {
            hand = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        }

        if (hand == null)
        {
            Debug.LogError("No se encontró RightHand ni RightLowerArm en Joule.", this);
            return;
        }

        gloveInstance = Instantiate(glovePrefab, hand);
        gloveInstance.name = "MagneticGlove_Runtime";
        gloveInstance.transform.localPosition = Vector3.zero;
        gloveInstance.transform.localRotation = Quaternion.identity;
        gloveInstance.transform.localScale = Vector3.one * gloveScale;

        foreach (Collider collider in gloveInstance.GetComponentsInChildren<Collider>(true))
        {
            Destroy(collider);
        }

        emitPoint = FindChild(gloveInstance.transform, "MagnetEmitPoint");
        emitLight = emitPoint != null ? emitPoint.GetComponentInChildren<Light>(true) : null;
    }

    private void CreateRope()
    {
        if (emitPoint == null)
        {
            return;
        }

        GameObject ropeObject = new GameObject("MagneticRope_Runtime");
        ropeObject.transform.SetParent(transform, false);
        ropeObject.AddComponent<LineRenderer>();
        rope = ropeObject.AddComponent<MagneticRope>();
        rope.Initialize(emitPoint, ropeMaterial, polarity);
    }

    private void ApplyPolarityVisuals()
    {
        Color emission = polarity.EmissionColor();
        Color lightColor = polarity.LightColor();
        if (emitLight != null)
        {
            emitLight.color = lightColor;
            emitLight.intensity = 5f;
        }

        if (emitPoint != null)
        {
            foreach (Renderer renderer in emitPoint.GetComponentsInChildren<Renderer>(true))
            {
                renderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_EmissionColor", emission);
                propertyBlock.SetColor("_BaseColor", lightColor);
                renderer.SetPropertyBlock(propertyBlock);
            }
        }

        rope?.SetPolarity(polarity);
    }

    private void SetAnimatorTrigger(string parameter)
    {
        if (HasAnimatorParameter(parameter, AnimatorControllerParameterType.Trigger))
        {
            animator.SetTrigger(parameter);
        }
    }

    private void SetAnimatorBool(string parameter, bool value)
    {
        if (HasAnimatorParameter(parameter, AnimatorControllerParameterType.Bool))
        {
            animator.SetBool(parameter, value);
        }
    }

    private void SetAnimatorFloat(string parameter, float value)
    {
        if (HasAnimatorParameter(parameter, AnimatorControllerParameterType.Float))
        {
            animator.SetFloat(parameter, value);
        }
    }

    private bool HasAnimatorParameter(string parameter, AnimatorControllerParameterType type)
    {
        if (animator == null)
        {
            return false;
        }

        foreach (AnimatorControllerParameter candidate in animator.parameters)
        {
            if (candidate.name == parameter && candidate.type == type)
            {
                return true;
            }
        }

        return false;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName)
            {
                return child;
            }
        }

        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = polarity.LightColor();
        Gizmos.DrawWireSphere(transform.position, 8f);
    }
}
