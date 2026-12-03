using System.Linq;
using UnityEngine;

public class TurbineController : MagneticTarget
{
    [SerializeField] private Transform[] rotorTransforms;
    [SerializeField] private float rotationSpeed = 35f;
    [SerializeField] private float boostedRotationSpeed = 120f;
    [SerializeField] private float boostDuration = 2f;

    private float boostTimer;
    private bool hasAnimator;

    private void Awake()
    {
        if (rotorTransforms == null || rotorTransforms.Length == 0)
        {
            rotorTransforms = FindRotors(transform);
        }

        if (rotorTransforms.Length == 0)
        {
            var bones = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in transform.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith("Bone"))
                {
                    bones.Add(child);
                }
            }

            rotorTransforms = bones.Take(Mathf.Min(8, bones.Count)).ToArray();
        }

        hasAnimator = GetComponentInChildren<Animator>(true) != null;
    }

    private void Update()
    {
        if (hasAnimator)
        {
            TickBoost();
            return;
        }

        RotateRotor(Time.deltaTime);
        TickBoost();
    }

    private void LateUpdate()
    {
        if (hasAnimator)
        {
            RotateRotor(Time.deltaTime);
        }
    }

    private void RotateRotor(float deltaTime)
    {
        float speed = boostTimer > 0f ? boostedRotationSpeed : rotationSpeed;
        foreach (Transform rotor in rotorTransforms)
        {
            if (rotor != null)
            {
                rotor.Rotate(Vector3.forward, speed * deltaTime, Space.Self);
            }
        }
    }

    private void TickBoost()
    {
        if (boostTimer > 0f)
        {
            boostTimer -= Time.deltaTime;
        }
    }

    public override void OnMagneticPull(JouleMagneticController source)
    {
        boostTimer = boostDuration;
    }

    public override void OnOverdrive(JouleMagneticController source)
    {
        boostTimer = boostDuration;
    }

    private static Transform[] FindRotors(Transform root)
    {
        var results = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            string name = child.name.ToLowerInvariant();
            if (name.Contains("rotor") || name.Contains("blade") || name.Contains("fan") || name.Contains("propeller") || name.Contains("vint") || name.Contains("engine"))
            {
                results.Add(child);
            }
        }

        return results.ToArray();
    }
}
