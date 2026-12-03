using UnityEngine;

public enum MagneticPolarity
{
    Red,
    Cyan
}

public static class MagneticPolarityExtensions
{
    public static Color EmissionColor(this MagneticPolarity polarity)
    {
        return polarity == MagneticPolarity.Red
            ? new Color(8f, 0.02f, 0.01f, 1f)
            : new Color(0.01f, 6f, 8f, 1f);
    }

    public static Color LightColor(this MagneticPolarity polarity)
    {
        return polarity == MagneticPolarity.Red
            ? new Color(1f, 0.04f, 0.02f)
            : new Color(0.02f, 0.8f, 1f);
    }
}
