using UnityEngine;

public class TurbineController : MagneticTarget
{
    [SerializeField] private float boostDuration = 2f;
    private float boostTimer;

    private void Update()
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
}
