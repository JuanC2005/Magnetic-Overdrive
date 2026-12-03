using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;
using UnityEngine.UI;

public class GameplayEndToEndProbe : MonoBehaviour
{
    [SerializeField] private bool runOnStart;
    private Mouse mouse;
    private Keyboard keyboard;
    private bool failed;

    public bool RunOnStart
    {
        get => runOnStart;
        set => runOnStart = value;
    }

    private void Start()
    {
        if (runOnStart)
        {
            StartCoroutine(Run());
        }
    }

    private IEnumerator Run()
    {
        yield return null;
        mouse = InputSystem.AddDevice<Mouse>();
        keyboard = InputSystem.AddDevice<Keyboard>();
        PlayerInput playerInput = Object.FindFirstObjectByType<PlayerInput>();
        if (playerInput != null)
        {
            InputUser.PerformPairingWithDevice(mouse, playerInput.user);
            InputUser.PerformPairingWithDevice(keyboard, playerInput.user);
            InputAction lookAction = playerInput.actions.FindAction("Player/Look", true);
            InputAction attackAction = playerInput.actions.FindAction("Player/Attack", true);
            Debug.Log(string.Format("[E2E INPUT] map={0} lookEnabled={1} lookControls={2} attackEnabled={3} attackControls={4}", playerInput.actions.FindActionMap("Player").enabled, lookAction.enabled, lookAction.controls.Count, attackAction.enabled, attackAction.controls.Count));
            lookAction.performed += context => Debug.Log("[E2E INPUT] Look performed");
            attackAction.started += context => Debug.Log("[E2E INPUT] Attack started");
        }
        InputSystem.Update();

        Check("scene systems", Object.FindFirstObjectByType<GameplayInputRouter>() != null && Object.FindFirstObjectByType<GameUIController>() != null);
        Check("three factories", Object.FindObjectsByType<ContaminatedFactory>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length == 3);
        Check("six sentinels", Object.FindObjectsByType<SentinelEnemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length == 6);
        Check("fourteen anchors", Object.FindObjectsByType<MagneticAnchor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length == 14);
        Check("ui layout", VerifyUiLayout());

        foreach (SentinelEnemy otherSentinel in Object.FindObjectsByType<SentinelEnemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            otherSentinel.gameObject.SetActive(false);
        }

        foreach (EnergyProjectile existingProjectile in Object.FindObjectsByType<EnergyProjectile>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            Object.Destroy(existingProjectile.gameObject);
        }

        JouleCameraFollow cameraRig = Object.FindFirstObjectByType<JouleCameraFollow>();
        float initialYaw = cameraRig.transform.eulerAngles.y;
        cameraRig.ApplyLookDelta(new Vector2(75f, -20f));
        yield return null;
        Check("mouse camera orbit", Mathf.Abs(Mathf.DeltaAngle(initialYaw, cameraRig.transform.eulerAngles.y)) > 0.1f);

        JouleMagneticController controller = Object.FindFirstObjectByType<JouleMagneticController>();
        Camera camera = Camera.main;
        GameObject anchorObject = new GameObject("E2EAnchor");
        anchorObject.transform.position = camera.transform.position + camera.transform.forward * 6f;
        anchorObject.AddComponent<SphereCollider>().radius = 1f;
        anchorObject.AddComponent<MagneticAnchor>();
        Physics.SyncTransforms();
        yield return null;
        controller.FireMagnet();
        yield return null;
        Check("magnet hook", controller.IsAttached && Object.FindFirstObjectByType<MagneticRope>()?.HasTarget == true);
        controller.ReleaseMagnet(false);
        yield return null;
        Check("gravity restored after release", controller.GetComponent<Rigidbody>().useGravity);

        foreach (EnergyProjectile strayProjectile in Object.FindObjectsByType<EnergyProjectile>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            Object.Destroy(strayProjectile.gameObject);
        }

        yield return null;

        GameObject joule = GameObject.Find("Joule");
        GameObject sentinelObject = new GameObject("E2ESentinel");
        sentinelObject.transform.position = joule.transform.position + Vector3.up * 3f;
        sentinelObject.AddComponent<SphereCollider>().radius = 0.8f;
        SentinelEnemy sentinel = sentinelObject.AddComponent<SentinelEnemy>();
        Physics.SyncTransforms();
        yield return new WaitForSeconds(1.0f);
        Vector3 rayOrigin = sentinelObject.transform.position + Vector3.up * 0.1f;
        Vector3 rayDestination = joule.transform.position + Vector3.up;
        Vector3 rayDirection = rayDestination - rayOrigin;
        bool rayClear = !Physics.Raycast(rayOrigin, rayDirection.normalized, out RaycastHit debugHit, rayDirection.magnitude, ~0, QueryTriggerInteraction.Ignore);
        Debug.Log(string.Format("[E2E INFO] sentinel ray clear={0} hit={1} state={2} dist={3:0.0}", rayClear, rayClear ? "none" : debugHit.collider.name, sentinel.State, Vector3.Distance(sentinelObject.transform.position, joule.transform.position)));
        Check("sentinel detection", sentinel.PlayerDetected && sentinel.State != SentinelState.Patrol);
        Object.Destroy(sentinelObject);

        JouleHealth health = joule.GetComponent<JouleHealth>();
        float healthBefore = health.CurrentHealth;
        GameObject projectileObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectileObject.name = "E2EProjectile";
        projectileObject.transform.position = joule.transform.position + Vector3.up;
        projectileObject.transform.localScale = Vector3.one * 0.18f;
        EnergyProjectile projectile = projectileObject.AddComponent<EnergyProjectile>();
        projectile.Configure(joule.transform, 12f);
        Physics.SyncTransforms();
        yield return new WaitForSeconds(0.3f);
        Check("projectile damage", health.CurrentHealth < healthBefore);
        health.Restore(health.MaxHealth);
        Object.Destroy(projectileObject);

        ContaminatedFactory sourceFactory = Object.FindFirstObjectByType<ContaminatedFactory>();
        GameObject factoryObject = Object.Instantiate(sourceFactory.gameObject, camera.transform.position + camera.transform.forward * 7f, Quaternion.identity);
        ContaminatedFactory testFactory = factoryObject.GetComponent<ContaminatedFactory>();
        controller.ReleaseMagnet(false);
        Physics.SyncTransforms();
        yield return null;
        controller.FireMagnet();
        yield return null;
        controller.ActivateOverdrive();
        yield return new WaitForSeconds(0.2f);
        Check("factory overdrive", testFactory.IsDestroyed);
        yield return null;
        Check("gravity restored after target destroyed", joule.GetComponent<Rigidbody>().useGravity);

        BuildPad pad = Object.FindFirstObjectByType<BuildPad>();
        Check("construction pad", pad != null);
        if (pad != null)
        {
            joule.transform.position = pad.transform.position + Vector3.up;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            pad.BuildForTests();
            yield return null;
            Check("turbine construction", GameProgress.Instance.TurbinesBuilt >= 1);
        }

        GameObject builtTurbine = GameObject.Find("WindTowerEngine_Built");
        Check("built turbine exists", builtTurbine != null);
        bool rotorOk = false;
        if (builtTurbine != null)
        {
            Renderer[] turbineRenderers = builtTurbine.GetComponentsInChildren<Renderer>(true);
            if (turbineRenderers.Length > 0)
            {
                Bounds turbineBounds = turbineRenderers[0].bounds;
                for (int i = 1; i < turbineRenderers.Length; i++)
                {
                    turbineBounds.Encapsulate(turbineRenderers[i].bounds);
                }

                Debug.Log("[E2E INFO] turbine height=" + turbineBounds.size.y.ToString("0.0"));
                Check("turbine monumental height", turbineBounds.size.y >= 20f);
            }
            else
            {
                Check("turbine monumental height", false);
            }

            Animator turbineAnimator = builtTurbine.GetComponentInChildren<Animator>(true);
            bool hasAnimator = turbineAnimator != null && turbineAnimator.runtimeAnimatorController != null;
            Transform sampleBone = null;
            foreach (Transform bone in builtTurbine.GetComponentsInChildren<Transform>(true))
            {
                string lower = bone.name.ToLowerInvariant();
                if (lower.Contains("vint") || lower.Contains("engine"))
                {
                    sampleBone = bone;
                    break;
                }
            }

            if (sampleBone == null)
            {
                foreach (Transform bone in builtTurbine.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name.StartsWith("Bone"))
                    {
                        sampleBone = bone;
                        break;
                    }
                }
            }

            Quaternion before = sampleBone != null ? sampleBone.rotation : Quaternion.identity;
            yield return null;
            yield return null;
            Quaternion after = sampleBone != null ? sampleBone.rotation : Quaternion.identity;
            float angleDelta = sampleBone != null ? Quaternion.Angle(before, after) : -1f;
            rotorOk = hasAnimator || angleDelta > 0.01f;
            Debug.Log(string.Format("[E2E INFO] turbine animator={0} boneDelta={1:0.00}", hasAnimator, angleDelta));
        }

        Check("turbine rotor setup", rotorOk);

        GameProgress.Instance.RegisterTurbineBuilt();
        GameProgress.Instance.RegisterTurbineBuilt();
        Check("victory transition", GameFlowController.Instance.IsFinished);

        if (!failed)
        {
            Debug.Log("[E2E PASS] Magnetic Overdrive gameplay flow passed.");
        }
        else
        {
            Debug.LogError("[E2E FAIL] One or more gameplay checks failed.");
        }

        Object.Destroy(anchorObject);
        Object.Destroy(factoryObject);
        if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        Destroy(this);
    }

    private bool VerifyUiLayout()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return false;
        }

        RectTransform hud = FindRect(canvas.transform, "HUD");
        RectTransform status = FindRect(canvas.transform, "Status");
        RectTransform objectives = FindRect(canvas.transform, "Objectives");
        RectTransform context = FindRect(canvas.transform, "Context");
        RectTransform controls = FindRect(canvas.transform, "Controls");
        RectTransform crosshair = FindRect(canvas.transform, "Crosshair");
        if (hud == null || status == null || objectives == null || context == null || controls == null || crosshair == null)
        {
            Debug.LogWarning("[E2E INFO] ui elements missing");
            return false;
        }

        bool hudStretched = hud.anchorMin == Vector2.zero && hud.anchorMax == Vector2.one;
        bool statusOk = status.anchorMin == new Vector2(0f, 1f)
            && status.anchorMax == new Vector2(0f, 1f)
            && status.pivot == new Vector2(0f, 1f)
            && status.anchoredPosition.x > 0f
            && status.anchoredPosition.y < 0f;
        bool objectivesOk = objectives.anchorMin == new Vector2(1f, 1f)
            && objectives.anchorMax == new Vector2(1f, 1f)
            && objectives.pivot == new Vector2(1f, 1f)
            && objectives.anchoredPosition.x < 0f
            && objectives.anchoredPosition.y < 0f;
        bool contextOk = context.anchorMin == new Vector2(0.5f, 0f)
            && context.pivot == new Vector2(0.5f, 0f)
            && context.anchoredPosition.y > 0f;
        bool controlsOk = controls.anchorMin == Vector2.zero
            && controls.pivot == Vector2.zero
            && controls.anchoredPosition.x > 0f
            && controls.anchoredPosition.y > 0f;
        bool crosshairOk = crosshair.anchorMin == new Vector2(0.5f, 0.5f) && crosshair.anchorMax == new Vector2(0.5f, 0.5f);
        Slider[] sliders = Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool slidersOk = sliders.Length >= 2 && sliders.All(slider => slider.fillRect != null);

        Debug.Log(string.Format(
            "[E2E INFO] ui hud={0} status={1} objectives={2} context={3} controls={4} crosshair={5} sliders={6}",
            hudStretched, statusOk, objectivesOk, contextOk, controlsOk, crosshairOk, slidersOk));
        return hudStretched && statusOk && objectivesOk && contextOk && controlsOk && crosshairOk && slidersOk;
    }

    private static RectTransform FindRect(Transform root, string elementName)
    {
        foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
        {
            if (rect.name == elementName)
            {
                return rect;
            }
        }

        return null;
    }

    private void Check(string name, bool condition)
    {
        if (condition)
        {
            Debug.Log("[E2E PASS] " + name);
        }
        else
        {
            failed = true;
            Debug.LogError("[E2E FAIL] " + name);
        }
    }

    private static void Press(InputControl control)
    {
        InputSystem.QueueDeltaStateEvent(control, (byte)1);
        InputSystem.Update();
    }

    private static void Release(InputControl control)
    {
        InputSystem.QueueDeltaStateEvent(control, (byte)0);
        InputSystem.Update();
    }

}
