using UnityEngine;

[DisallowMultipleComponent]
public class MagneticAnchor : MagneticTarget
{
    [SerializeField] private float attractionStrength = 1f;
    private Renderer[] renderers;

    private void Awake()
    {
        SetKind(MagneticTargetKind.Anchor);
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    public float AttractionStrength => attractionStrength;

    public override void OnMagneticPull(JouleMagneticController source)
    {
        SetEmission(new Color(0.01f, 7f, 8f, 1f));
    }

    public override void OnMagneticRelease(JouleMagneticController source)
    {
        SetEmission(new Color(0.01f, 2f, 3f, 1f));
    }

    private void SetEmission(Color color)
    {
        if (renderers == null)
        {
            return;
        }

        foreach (Renderer renderer in renderers)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", color);
            renderer.SetPropertyBlock(block);
        }
    }
}
