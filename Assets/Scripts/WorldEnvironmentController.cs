using UnityEngine;

[DisallowMultipleComponent]
public class WorldEnvironmentController : MonoBehaviour
{
    [SerializeField] private Color pollutedFogColor = new Color(0.05f, 0.09f, 0.1f, 1f);
    [SerializeField] private Color cleanFogColor = new Color(0.13f, 0.24f, 0.26f, 1f);
    [SerializeField] private float pollutedDensity = 0.006f;
    [SerializeField] private float cleanDensity = 0.0025f;

    private GameProgress progress;

    private void Start()
    {
        progress = GameProgress.Instance;
        if (progress != null)
        {
            progress.Changed += Refresh;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        Refresh();
    }

    private void OnDestroy()
    {
        if (progress != null)
        {
            progress.Changed -= Refresh;
        }
    }

    private void Refresh()
    {
        float normalized = progress == null || progress.TotalTurbines == 0
            ? 0f
            : progress.TurbinesBuilt / (float)progress.TotalTurbines;
        RenderSettings.fogColor = Color.Lerp(pollutedFogColor, cleanFogColor, normalized);
        RenderSettings.fogDensity = Mathf.Lerp(pollutedDensity, cleanDensity, normalized);
        RenderSettings.ambientIntensity = Mathf.Lerp(0.6f, 0.95f, normalized);
    }
}
