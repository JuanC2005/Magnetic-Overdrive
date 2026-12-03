using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GameUIController : MonoBehaviour
{
    private Canvas canvas;
    private GameObject hud;
    private GameObject pausePanel;
    private GameObject victoryPanel;
    private GameObject gameOverPanel;
    private Image crosshair;
    private Slider healthSlider;
    private Slider energySlider;
    private Text healthText;
    private Text energyText;
    private Text polarityText;
    private Text objectivesText;
    private Text contextText;
    private Text controlsText;
    private Image damageFlash;
    private JouleMagneticController magneticController;
    private JouleHealth health;
    private GameplayInputRouter input;
    private GameProgress progress;
    private float damageFlashTimer;

    private void Awake()
    {
        BuildInterface();
        magneticController = FindFirstObjectByType<JouleMagneticController>();
        health = FindFirstObjectByType<JouleHealth>();
        input = FindFirstObjectByType<GameplayInputRouter>();
        progress = GameProgress.Instance != null ? GameProgress.Instance : FindFirstObjectByType<GameProgress>();

        if (health != null)
        {
            health.Damaged += OnDamaged;
        }

        if (progress != null)
        {
            progress.Changed += RefreshObjectives;
        }
    }

    private void Start()
    {
        RefreshObjectives();
        SetPauseVisible(false);
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.Damaged -= OnDamaged;
        }

        if (progress != null)
        {
            progress.Changed -= RefreshObjectives;
        }
    }

    private void Update()
    {
        if (magneticController == null)
        {
            magneticController = FindFirstObjectByType<JouleMagneticController>();
        }

        if (health == null)
        {
            health = FindFirstObjectByType<JouleHealth>();
        }

        if (healthSlider != null && health != null)
        {
            healthSlider.value = health.Normalized;
            healthText.text = string.Format("VIDA {0:0}/{1:0}", health.CurrentHealth, health.MaxHealth);
        }

        if (energySlider != null && magneticController != null)
        {
            energySlider.value = magneticController.EnergyNormalized;
            energyText.text = string.Format("OVERDRIVE {0:0}%", magneticController.EnergyNormalized * 100f);
            polarityText.text = magneticController.Polarity == MagneticPolarity.Red
                ? "[1] ROJO - ATRACCION"
                : "[2] AZUL - REPULSION";
        }

        UpdateCrosshair();
        UpdateContextPrompt();
        UpdateDamageFlash();
    }

    public void SetPauseVisible(bool visible)
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(visible);
        }

        if (hud != null)
        {
            hud.SetActive(!visible);
        }
    }

    public void ShowVictory()
    {
        victoryPanel?.SetActive(true);
        hud?.SetActive(false);
    }

    public void ShowGameOver()
    {
        gameOverPanel?.SetActive(true);
        hud?.SetActive(false);
    }

    private void UpdateCrosshair()
    {
        if (crosshair == null)
        {
            return;
        }

        Color color = Color.white;
        float scale = 1f;
        if (magneticController != null && magneticController.AimTarget != null)
        {
            color = magneticController.AimKind == MagneticTargetKind.Anchor
                ? new Color(0.05f, 1f, 0.9f)
                : new Color(1f, 0.12f, 0.04f);
            scale = 1.35f;
        }

        foreach (Image child in crosshair.GetComponentsInChildren<Image>(true))
        {
            if (child != crosshair)
            {
                child.color = color;
            }
        }

        Color transparent = color;
        transparent.a = 0f;
        crosshair.color = transparent;
        crosshair.rectTransform.localScale = Vector3.one * scale;
    }

    private void UpdateContextPrompt()
    {
        if (contextText == null)
        {
            return;
        }

        BuildPad nearbyPad = FindNearestBuildPad();
        if (nearbyPad != null && nearbyPad.PlayerInside && !nearbyPad.IsBuilt)
        {
            contextText.text = "[F] CONSTRUIR TURBINA EOLICA";
        }
        else if (magneticController != null && magneticController.IsAttached)
        {
            contextText.text = "[E] OVERDRIVE   [CLICK IZQ / ESPACIO] SOLTAR   [W/S] ESCALAR";
        }
        else
        {
            contextText.text = "[CLICK IZQ] ENGANCHAR   [E] OVERDRIVE   [ESPACIO] SALTAR";
        }
    }

    private BuildPad FindNearestBuildPad()
    {
        BuildPad[] pads = FindObjectsByType<BuildPad>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        BuildPad nearest = null;
        float distance = float.MaxValue;
        if (magneticController == null)
        {
            return null;
        }

        foreach (BuildPad pad in pads)
        {
            float candidateDistance = Vector3.Distance(pad.transform.position, magneticController.transform.position);
            if (candidateDistance < distance && candidateDistance <= 3.2f)
            {
                distance = candidateDistance;
                nearest = pad;
            }
        }

        return nearest;
    }

    private void RefreshObjectives()
    {
        if (objectivesText == null || progress == null)
        {
            return;
        }

        objectivesText.text = string.Format(
            "FABRICAS DESTRUIDAS: {0}/{1}\nTURBINAS CONSTRUIDAS: {2}/{3}\nCENTINELAS NEUTRALIZADOS: {4}/{5}",
            progress.FactoriesDestroyed,
            progress.TotalFactories,
            progress.TurbinesBuilt,
            progress.TotalTurbines,
            progress.SentinelsNeutralized,
            progress.TotalSentinels);
    }

    private void OnDamaged(float amount)
    {
        damageFlashTimer = 0.3f;
    }

    private void UpdateDamageFlash()
    {
        if (damageFlash == null)
        {
            return;
        }

        damageFlashTimer -= Time.unscaledDeltaTime;
        Color color = damageFlash.color;
        color.a = Mathf.Clamp01(damageFlashTimer / 0.3f) * 0.65f;
        damageFlash.color = color;
    }

    private void BuildInterface()
    {
        canvas = GetComponentInChildren<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("GameplayCanvas");
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            PlayerInput playerInput = FindFirstObjectByType<PlayerInput>();
            if (playerInput != null)
            {
                inputModule.actionsAsset = playerInput.actions;
                inputModule.AssignDefaultActions();
            }
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hud = CreatePanel("HUD", canvas.transform, new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one);
        RectTransform hudRect = hud.GetComponent<RectTransform>();
        Stretch(hudRect);
        hud.GetComponent<Image>().raycastTarget = false;

        crosshair = CreateImage("Crosshair", hud.transform, new Color(1f, 1f, 1f, 0f), new Vector2(32f, 32f), new Vector2(0.5f, 0.5f), Vector2.zero);
        CreateCrosshairBars(crosshair.transform);
        damageFlash = CreateImage("DamageFlash", hud.transform, new Color(1f, 0f, 0f, 0f), Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero);
        Stretch(damageFlash.rectTransform);
        damageFlash.transform.SetAsFirstSibling();

        GameObject topLeft = CreatePanel("Status", hud.transform, new Color(0.01f, 0.03f, 0.05f, 0.76f), new Vector2(22f, -22f), new Vector2(380f, 192f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        RectTransform statusRect = topLeft.GetComponent<RectTransform>();
        statusRect.pivot = new Vector2(0f, 1f);
        statusRect.anchoredPosition = new Vector2(22f, -22f);

        healthText = CreateText("HealthText", topLeft.transform, "VIDA 100/100", font, 20, Color.white, new Vector2(18f, -14f), new Vector2(340f, 26f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f));
        healthText.rectTransform.pivot = new Vector2(0f, 1f);
        healthSlider = CreateSlider("Health", topLeft.transform, new Color(0.9f, 0.05f, 0.08f), new Vector2(18f, -46f), 1f);
        energyText = CreateText("EnergyText", topLeft.transform, "OVERDRIVE 100%", font, 18, Color.white, new Vector2(18f, -68f), new Vector2(340f, 26f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f));
        energyText.rectTransform.pivot = new Vector2(0f, 1f);
        energySlider = CreateSlider("Energy", topLeft.transform, new Color(0.05f, 0.85f, 1f), new Vector2(18f, -98f), 1f);
        polarityText = CreateText("PolarityText", topLeft.transform, "[1] ROJO - ATRACCION", font, 17, new Color(1f, 0.2f, 0.1f), new Vector2(18f, -130f), new Vector2(340f, 26f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f));
        polarityText.rectTransform.pivot = new Vector2(0f, 1f);

        objectivesText = CreateText("Objectives", hud.transform, "FABRICAS DESTRUIDAS: 0/3\nTURBINAS CONSTRUIDAS: 0/3\nCENTINELAS NEUTRALIZADOS: 0/6", font, 18, Color.white, new Vector2(-24f, -24f), new Vector2(420f, 110f), TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f));
        objectivesText.rectTransform.pivot = new Vector2(1f, 1f);
        contextText = CreateText("Context", hud.transform, "[CLICK IZQ] ENGANCHAR", font, 21, Color.white, new Vector2(0f, 40f), new Vector2(900f, 40f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        contextText.rectTransform.pivot = new Vector2(0.5f, 0f);
        controlsText = CreateText("Controls", hud.transform, "WASD MOVER   MOUSE CAMARA   1/2 POLARIDAD   E OVERDRIVE   ESPACIO SALTAR   F CONSTRUIR   ESC PAUSA", font, 15, new Color(0.65f, 0.8f, 0.85f), new Vector2(24f, 18f), new Vector2(1400f, 24f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0f));
        controlsText.rectTransform.pivot = new Vector2(0f, 0f);

        pausePanel = CreateMenuPanel("PAUSA", font, "REANUDAR", "REINICIAR");
        victoryPanel = CreateMenuPanel("VICTORIA", font, "JUGAR DE NUEVO", "SALIR");
        gameOverPanel = CreateMenuPanel("GAME OVER", font, "REINTENTAR", "SALIR");
        pausePanel.SetActive(false);
        victoryPanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    private GameObject CreateMenuPanel(string title, Font font, string primary, string secondary)
    {
        GameObject panel = CreatePanel(title + "Panel", canvas.transform, new Color(0.005f, 0.015f, 0.025f, 0.94f), Vector2.zero, new Vector2(620f, 360f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        CreateText("Title", panel.transform, title, font, 42, new Color(0.1f, 0.95f, 1f), new Vector2(0f, 95f), new Vector2(580f, 70f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        Button resume = CreateButton("Primary", panel.transform, primary, font, new Vector2(0f, -15f));
        Button restart = CreateButton("Secondary", panel.transform, secondary, font, new Vector2(0f, -90f));
        resume.onClick.AddListener(() =>
        {
            if (title == "PAUSA")
            {
                FindFirstObjectByType<GameFlowController>()?.SetPaused(false);
            }
            else
            {
                FindFirstObjectByType<GameFlowController>()?.RestartScene();
            }
        });
        restart.onClick.AddListener(() => FindFirstObjectByType<GameFlowController>()?.RestartScene());
        return panel;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color, Vector2 position, Vector2 size, Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        GameObject objectToCreate = new GameObject(name);
        objectToCreate.transform.SetParent(parent, false);
        Image image = objectToCreate.AddComponent<Image>();
        image.color = color;
        RectTransform rect = objectToCreate.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f);
        rect.anchorMax = anchorMax ?? rect.anchorMin;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return objectToCreate;
    }

    private static Image CreateImage(string name, Transform parent, Color color, Vector2 size, Vector2 anchor, Vector2 position)
    {
        GameObject imageObject = new GameObject(name);
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.AddComponent<Image>();
        image.color = color;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return image;
    }

    private static void CreateCrosshairBars(Transform parent)
    {
        CreateImage("Horizontal", parent, Color.white, new Vector2(30f, 2f), new Vector2(0.5f, 0.5f), Vector2.zero);
        CreateImage("Vertical", parent, Color.white, new Vector2(2f, 30f), new Vector2(0.5f, 0.5f), Vector2.zero);
    }

    private static Slider CreateSlider(string name, Transform parent, Color color, Vector2 position, float value)
    {
        GameObject sliderObject = new GameObject(name, typeof(RectTransform));
        sliderObject.transform.SetParent(parent, false);
        RectTransform rect = sliderObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(330f, 14f);

        GameObject background = new GameObject("Background", typeof(RectTransform));
        background.transform.SetParent(sliderObject.transform, false);
        Image backgroundImage = background.AddComponent<Image>();
        backgroundImage.color = new Color(0.02f, 0.05f, 0.07f, 0.92f);
        backgroundImage.raycastTarget = false;
        Stretch(backgroundImage.rectTransform);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(2f, 2f);
        fillAreaRect.offsetMax = new Vector2(-2f, -2f);

        GameObject fill = new GameObject("Fill", typeof(RectTransform));
        fill.transform.SetParent(fillArea.transform, false);
        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = color;
        fillImage.raycastTarget = false;
        RectTransform fillRect = fillImage.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Slider slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = value;
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fillRect;
        slider.targetGraphic = fillImage;
        return slider;
    }

    private static Text CreateText(string name, Transform parent, string value, Font font, int size, Color color, Vector2 position, Vector2 dimensions, TextAnchor alignment, Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        Text text = textObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f);
        rect.anchorMax = anchorMax ?? rect.anchorMin;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        return text;
    }

    private static Button CreateButton(string name, Transform parent, string label, Font font, Vector2 position)
    {
        GameObject buttonObject = CreatePanel(name, parent, new Color(0.04f, 0.18f, 0.22f, 1f), position, new Vector2(300f, 52f));
        Button button = buttonObject.AddComponent<Button>();
        CreateText("Label", buttonObject.transform, label, font, 18, Color.white, Vector2.zero, new Vector2(290f, 48f), TextAnchor.MiddleCenter);
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
