using UnityEngine;

public enum MagneticTargetKind
{
    Anchor,
    Sentinel,
    FactoryCore,
    Other
}

[DisallowMultipleComponent]
public class MagneticTarget : MonoBehaviour
{
    [SerializeField] private MagneticPolarity polarity = MagneticPolarity.Red;
    [SerializeField] private MagneticTargetKind kind = MagneticTargetKind.Other;

    public MagneticPolarity Polarity => polarity;
    public MagneticTargetKind Kind => kind;
    public virtual bool CanBeMagnetized => isActiveAndEnabled;

    protected void SetKind(MagneticTargetKind value)
    {
        kind = value;
    }

    public virtual void OnMagneticPull(JouleMagneticController source)
    {
    }

    public virtual void OnOverdrive(JouleMagneticController source)
    {
    }

    public virtual void OnMagneticRelease(JouleMagneticController source)
    {
    }

    public virtual void ReceiveMagneticDamage(float amount, JouleMagneticController source)
    {
        OnOverdrive(source);
    }
}
