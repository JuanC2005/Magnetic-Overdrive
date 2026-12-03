using System.Collections;
using UnityEngine;

public class SmokeScreenshotCapture : MonoBehaviour
{
    public const string SessionPathKey = "MagneticOverdrive.SmokeScreenshotPath";

    [SerializeField] private string path;
    [SerializeField] private float captureDelay = 2.5f;

    public string Path
    {
        get => path;
        set => path = value;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateFromSession()
    {
#if UNITY_EDITOR
        string sessionPath = UnityEditor.SessionState.GetString(SessionPathKey, string.Empty);
        Debug.Log("[SMOKE] auto-create reading path: '" + sessionPath + "'");
        if (string.IsNullOrEmpty(sessionPath))
        {
            return;
        }

        GameObject captureObject = new GameObject("SmokeScreenshotCapture_Auto");
        SmokeScreenshotCapture capture = captureObject.AddComponent<SmokeScreenshotCapture>();
        capture.path = sessionPath;
        DontDestroyOnLoad(captureObject);
#endif
    }

    private IEnumerator Start()
    {
        if (string.IsNullOrEmpty(path))
        {
            yield break;
        }

        Debug.Log("[SMOKE] capture coroutine started");
        yield return new WaitForSecondsRealtime(captureDelay);
        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogWarning("[SMOKE] no main camera for capture");
            yield break;
        }

        const int width = 1600;
        const int height = 900;
        RenderTexture renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture previous = camera.targetTexture;
        camera.targetTexture = renderTexture;
        camera.Render();
        camera.targetTexture = previous;

        RenderTexture.active = renderTexture;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
        texture.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.Destroy(texture);
        renderTexture.Release();
        Object.Destroy(renderTexture);
        Debug.Log("[SMOKE] world screenshot saved: " + path);
        yield return new WaitForSecondsRealtime(0.5f);
    }
}
