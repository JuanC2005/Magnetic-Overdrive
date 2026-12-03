using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MagneticOverdriveAssetTools
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AnimationFolder = "Assets/Models/Animaciones";
    private const string AvatarPath = "Assets/Models/Joule/JouleHumanoidAvatar.asset";
    private const string MixamoSourceAvatarPath = "Assets/Models/Joule/JouleMixamoSourceAvatar.asset";
    private const string GloveModelPath = "Assets/Models/Iman/source/model.glb";
    private const string SentinelModelPath = "Assets/Models/Sentinels/security_drone.glb";
    private const string TurbineModelPath = "Assets/Models/Turbine/source/WindTowerEngine_01.fbx";
    private const string TurbineTextureFolder = "Assets/Models/Turbine/textures";
    private const string ControllerPath = "Assets/Models/Animaciones/JouleAnimator.controller";
    private const string GeneratedFolder = "Assets/Generated";
    private const string PrefabFolder = "Assets/Prefabs";
    private const string MaterialFolder = "Assets/Materials";

    private static readonly string[] NewAnimationFiles =
    {
        "Falling Idle.fbx",
        "Goalie Throw.fbx",
        "Pulling A Rope.fbx",
        "Rope Climb.fbx",
        "Swinging.fbx"
    };

    [MenuItem("Magnetic Overdrive/Build Integration")]
    public static void BuildIntegration()
    {
        EnsureFolder(GeneratedFolder);
        EnsureFolder(GeneratedFolder + "/Turbine");
        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);
        EnsureFolder(MaterialFolder + "/Magnetic");
        EnsureFolder(MaterialFolder + "/Sentinel");
        EnsureFolder(MaterialFolder + "/Turbine");

        CreateLineMaterial();

        ConfigureTurbineTextures();
        ConfigureTurbineAnimation();

        GameObject glovePrefab = CreateGlovePrefab();
        GameObject sentinelPrefab = CreateSentinelPrefab();
        GameObject turbinePrefab = CreateTurbinePrefab();

        ConfigureJouleAnimations();
        ConfigureJouleAnimatorController();
        ConfigureScene(glovePrefab, sentinelPrefab, turbinePrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Magnetic Overdrive: integración de assets completada.");
    }

    [MenuItem("Magnetic Overdrive/Validate Integration")]
    public static void ValidateIntegration()
    {
        int errors = 0;
        errors += ValidateGlove();
        errors += ValidateSentinel();
        errors += ValidateTurbineTextures();
        errors += ValidateAnimations();
        errors += ValidateAnimatorController();

        if (errors == 0)
        {
            Debug.Log("Magnetic Overdrive: validación completada sin errores.");
        }
        else
        {
            Debug.LogError("Magnetic Overdrive: validación terminada con " + errors + " error(es).");
        }
    }

    private const string SmokeScreenshotPath = "C:/Users/Juan/AppData/Local/Temp/opencode/magnetic-smoke.png";

    [MenuItem("Magnetic Overdrive/Run Play Mode Smoke Test")]
    public static void RunPlayModeSmokeTest()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SessionState.SetString(SmokeScreenshotCapture.SessionPathKey, SmokeScreenshotPath);
        SessionState.SetBool("MagneticOverdrive.PlayModeSmokeTest", true);
        smokeTestDeadline = EditorApplication.timeSinceStartup + 6d;
        EditorApplication.update -= FinishPlayModeSmokeTest;
        EditorApplication.update += FinishPlayModeSmokeTest;
        EditorApplication.isPlaying = true;
    }

    private static double smokeTestDeadline;

    [InitializeOnLoadMethod]
    private static void ResumePlayModeSmokeTest()
    {
        if (SessionState.GetBool("MagneticOverdrive.PlayModeSmokeTest", false))
        {
            smokeTestDeadline = EditorApplication.timeSinceStartup + 6d;
            EditorApplication.update -= FinishPlayModeSmokeTest;
            EditorApplication.update += FinishPlayModeSmokeTest;
        }
    }

    private static void FinishPlayModeSmokeTest()
    {
        if (!EditorApplication.isPlaying)
        {
            return;
        }

        if (smokeTestDeadline <= 0d)
        {
            smokeTestDeadline = EditorApplication.timeSinceStartup + 6d;
        }

        if (EditorApplication.timeSinceStartup < smokeTestDeadline)
        {
            return;
        }

        EditorApplication.update -= FinishPlayModeSmokeTest;
        SessionState.SetBool("MagneticOverdrive.PlayModeSmokeTest", false);
        SessionState.SetString(SmokeScreenshotCapture.SessionPathKey, string.Empty);
        EditorApplication.isPlaying = false;
        Debug.Log("Magnetic Overdrive: Play Mode smoke test completado.");
        EditorApplication.Exit(0);
    }

    [MenuItem("Magnetic Overdrive/Run Gameplay End-to-End Test")]
    public static void RunGameplayEndToEndTest()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject systems = GameObject.Find("GameSystems");
        if (systems == null)
        {
            throw new InvalidOperationException("No se encontro GameSystems en la escena principal.");
        }

        GameplayEndToEndProbe probe = systems.GetComponent<GameplayEndToEndProbe>();
        if (probe == null)
        {
            probe = systems.AddComponent<GameplayEndToEndProbe>();
        }

        probe.RunOnStart = true;
        SessionState.SetBool("MagneticOverdrive.EndToEndTest", true);
        endToEndDeadline = EditorApplication.timeSinceStartup + 18d;
        EditorApplication.update -= FinishEndToEndTest;
        EditorApplication.update += FinishEndToEndTest;
        EditorApplication.isPlaying = true;
    }

    private static double endToEndDeadline;

    [InitializeOnLoadMethod]
    private static void ResumeEndToEndTest()
    {
        if (SessionState.GetBool("MagneticOverdrive.EndToEndTest", false))
        {
            endToEndDeadline = EditorApplication.timeSinceStartup + 35d;
            EditorApplication.update -= FinishEndToEndTest;
            EditorApplication.update += FinishEndToEndTest;
        }
    }

    private static void FinishEndToEndTest()
    {
        if (!EditorApplication.isPlaying)
        {
            return;
        }

        if (endToEndDeadline <= 0d)
        {
            endToEndDeadline = EditorApplication.timeSinceStartup + 35d;
        }

        if (EditorApplication.timeSinceStartup < endToEndDeadline)
        {
            return;
        }

        EditorApplication.update -= FinishEndToEndTest;
        SessionState.SetBool("MagneticOverdrive.EndToEndTest", false);
        EditorApplication.isPlaying = false;
        Debug.Log("Magnetic Overdrive: end-to-end test completed.");
        EditorApplication.Exit(0);
    }

    private static void ConfigureTurbineTextures()
    {
        string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { TurbineTextureFolder });
        foreach (string guid in textureGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                continue;
            }

            string lower = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            bool secondary = lower.Contains("roughness") || lower.Contains("metallic") || lower.Contains("mixed_ao") || lower.Contains("opacity");
            importer.maxTextureSize = secondary ? 1024 : 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = false;
            importer.compressionQuality = 50;

            if (lower.Contains("normal"))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
            }
            else if (secondary)
            {
                importer.sRGBTexture = false;
            }
            else
            {
                importer.sRGBTexture = true;
            }

            importer.SaveAndReimport();
        }
    }

    private static void ConfigureTurbineAnimation()
    {
        ModelImporter importer = AssetImporter.GetAtPath(TurbineModelPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogWarning("No se encontró ModelImporter para la turbina: " + TurbineModelPath);
            return;
        }

        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        if (clips.Length == 0)
        {
            return;
        }

        foreach (ModelImporterClipAnimation clip in clips)
        {
            clip.loopTime = true;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    private static GameObject CreateGlovePrefab()
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GloveModelPath);
        if (modelAsset == null)
        {
            throw new InvalidOperationException("No se pudo cargar el modelo del guante: " + GloveModelPath);
        }

        GameObject root = new GameObject("MagneticGlove");
        GameObject model = UnityEngine.Object.Instantiate(modelAsset);
        model.name = "GloveModel";
        model.transform.SetParent(root.transform, false);

        Transform emitPoint = new GameObject("MagnetEmitPoint").transform;
        emitPoint.SetParent(root.transform, false);
        emitPoint.localPosition = new Vector3(0f, -0.25f, 0.55f);

        Material emitterMaterial = CreateOrUpdateEmissionMaterial(
            MaterialFolder + "/Magnetic/MagneticEmitter.mat",
            "MagneticEmitter",
            MagneticPolarity.Red.EmissionColor(),
            MagneticPolarity.Red.LightColor());

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "MagneticEmitterCore";
        core.transform.SetParent(emitPoint, false);
        core.transform.localScale = Vector3.one * 0.08f;
        core.GetComponent<Renderer>().sharedMaterial = emitterMaterial;

        Light pointLight = new GameObject("MagneticEmitterLight").AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.range = 1.8f;
        pointLight.intensity = 4f;
        pointLight.color = MagneticPolarity.Red.LightColor();
        pointLight.transform.SetParent(emitPoint, false);

        RemoveColliders(root);
        return SavePrefab(root, PrefabFolder + "/MagneticGlove.prefab");
    }

    private static GameObject CreateSentinelPrefab()
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelModelPath);
        if (modelAsset == null)
        {
            throw new InvalidOperationException("No se pudo cargar el modelo del centinela: " + SentinelModelPath);
        }

        GameObject root = new GameObject("Sentinel");
        GameObject model = UnityEngine.Object.Instantiate(modelAsset);
        model.name = "DroneModel";
        model.transform.SetParent(root.transform, false);
        model.transform.localScale = Vector3.one * 0.25f;
        model.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

        foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Object_6" || child.name == "Object_7")
            {
                child.gameObject.SetActive(false);
            }
        }

        Material visorMaterial = CreateOrUpdateEmissionMaterial(
            MaterialFolder + "/Sentinel/SentinelVisor.mat",
            "SentinelVisor",
            new Color(0.08f, 0.01f, 0.005f, 1f),
            new Color(8f, 0.08f, 0.01f, 1f));
        ReplaceMaterialByName(model, "glassMat", visorMaterial);

        RemoveColliders(root);
        SphereCollider sphere = root.AddComponent<SphereCollider>();
        sphere.radius = 0.8f;
        sphere.center = Vector3.zero;
        root.AddComponent<SentinelEnemy>();

        return SavePrefab(root, PrefabFolder + "/Sentinel.prefab");
    }

    private static GameObject CreateTurbinePrefab()
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TurbineModelPath);
        if (modelAsset == null)
        {
            throw new InvalidOperationException("No se pudo cargar el modelo de la turbina: " + TurbineModelPath);
        }

        GameObject root = new GameObject("WindTowerEngine");
        GameObject model = UnityEngine.Object.Instantiate(modelAsset);
        model.name = "TurbineModel";
        model.transform.SetParent(root.transform, false);

        AssignTurbineMaterials(model);
        RemoveColliders(root);

        Bounds bounds = GetRendererBounds(root);
        Transform structureCollider = new GameObject("StructureCollider").transform;
        structureCollider.SetParent(root.transform, false);
        structureCollider.localPosition = root.transform.InverseTransformPoint(bounds.center);
        BoxCollider structureBox = structureCollider.gameObject.AddComponent<BoxCollider>();
        structureBox.size = DivideByLossyScale(bounds.size, root.transform.lossyScale);

        Transform interactionTrigger = new GameObject("InteractionTrigger").transform;
        interactionTrigger.SetParent(root.transform, false);
        interactionTrigger.localPosition = structureCollider.localPosition;
        BoxCollider triggerBox = interactionTrigger.gameObject.AddComponent<BoxCollider>();
        triggerBox.isTrigger = true;
        triggerBox.size = structureBox.size * 1.1f;

        TurbineController controller = root.AddComponent<TurbineController>();
        SetRotorReferences(controller, model);
        root.transform.localScale = CalculateTurbineScale(modelAsset);

        return SavePrefab(root, PrefabFolder + "/WindTowerEngine.prefab");
    }

    private const float TurbineTargetHeight = 30f;

    private static Vector3 CalculateTurbineScale(GameObject turbineAsset)
    {
        Bounds turbineBounds = GetRendererBounds(turbineAsset);
        if (turbineBounds.size.y <= 0.001f)
        {
            return Vector3.one;
        }

        float scale = TurbineTargetHeight / turbineBounds.size.y;
        scale = Mathf.Clamp(scale, 0.02f, 5f);
        Debug.Log(string.Format("Escala de WindTowerEngine para altura objetivo de {0} m: {1:0.000}", TurbineTargetHeight, scale));
        return Vector3.one * scale;
    }

    private static void AssignTurbineMaterials(GameObject model)
    {
        Dictionary<string, Dictionary<string, Texture2D>> textures = LoadTurbineTextureGroups();
        foreach (KeyValuePair<string, Dictionary<string, Texture2D>> group in textures)
        {
            CreateTurbineMaterial(group.Key, group.Value);
        }

        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                string materialName = materials[i] != null ? materials[i].name.ToLowerInvariant() : string.Empty;
                string groupName = FindGroupName(materialName, textures.Keys);
                if (groupName == null && renderer.name != null)
                {
                    groupName = FindGroupName(renderer.name.ToLowerInvariant(), textures.Keys);
                }

                if (!string.IsNullOrEmpty(groupName))
                {
                    materials[i] = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Turbine/Material_" + groupName + ".mat");
                }
            }

            renderer.sharedMaterials = materials;
        }
    }

    private static Dictionary<string, Dictionary<string, Texture2D>> LoadTurbineTextureGroups()
    {
        var result = new Dictionary<string, Dictionary<string, Texture2D>>(StringComparer.OrdinalIgnoreCase);
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TurbineTextureFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = Path.GetFileNameWithoutExtension(path);
            if (!fileName.StartsWith("Material_", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string remainder = fileName.Substring("Material_".Length);
            string suffix = GetTextureSuffix(remainder);
            if (suffix == null)
            {
                continue;
            }

            string groupName = remainder.Substring(0, remainder.Length - suffix.Length).TrimEnd('_');
            if (!result.TryGetValue(groupName, out Dictionary<string, Texture2D> group))
            {
                group = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
                result.Add(groupName, group);
            }

            group[suffix.TrimStart('_')] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        return result;
    }

    private static void CreateTurbineMaterial(string groupName, Dictionary<string, Texture2D> textures)
    {
        string path = MaterialFolder + "/Turbine/Material_" + groupName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(FindUrpLitShader()) { name = "Material_" + groupName };
            AssetDatabase.CreateAsset(material, path);
        }

        Texture2D baseColor = GetTexture(textures, "Base_color");
        Texture2D normal = GetTexture(textures, "Normal_DirectX");
        Texture2D ao = GetTexture(textures, "Mixed_AO");
        Texture2D emissive = GetTexture(textures, "Emissive");
        Texture2D metallic = GetTexture(textures, "Metallic");
        Texture2D roughness = GetTexture(textures, "Roughness");

        SetTexture(material, "_BaseMap", baseColor);
        material.SetColor("_BaseColor", Color.white);
        SetTexture(material, "_BumpMap", normal);
        if (normal != null)
        {
            material.EnableKeyword("_NORMALMAP");
        }

        SetTexture(material, "_OcclusionMap", ao);
        if (ao != null)
        {
            material.EnableKeyword("_OCCLUSIONMAP");
        }

        if (metallic != null || roughness != null)
        {
            Texture2D metallicSmoothness = CreateMetallicSmoothnessTexture(groupName, metallic, roughness);
            SetTexture(material, "_MetallicGlossMap", metallicSmoothness);
            material.EnableKeyword("_METALLICGLOSSMAP");
            material.SetFloat("_Metallic", 1f);
        }

        SetTexture(material, "_EmissionMap", emissive);
        if (emissive != null)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.white);
        }

        EditorUtility.SetDirty(material);
    }

    private static Texture2D CreateMetallicSmoothnessTexture(string groupName, Texture2D metallic, Texture2D roughness)
    {
        string outputPath = GeneratedFolder + "/Turbine/Material_" + groupName + "_MetallicSmoothness.png";
        int width = metallic != null ? metallic.width : roughness.width;
        int height = metallic != null ? metallic.height : roughness.height;
        Color32[] metallicPixels = ReadPixels(metallic, out int metallicWidth, out int metallicHeight);
        Color32[] roughnessPixels = ReadPixels(roughness, out int roughnessWidth, out int roughnessHeight);
        var output = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                byte metallicValue = SampleChannel(metallicPixels, metallicWidth, metallicHeight, x, y, width, height);
                byte roughnessValue = SampleChannel(roughnessPixels, roughnessWidth, roughnessHeight, x, y, width, height);
                output[y * width + x] = new Color32(metallicValue, metallicValue, metallicValue, (byte)(255 - roughnessValue));
            }
        }

        Texture2D generated = new Texture2D(width, height, TextureFormat.RGBA32, true, true);
        generated.SetPixels32(output);
        generated.Apply(true, false);
        File.WriteAllBytes(Path.GetFullPath(outputPath), generated.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(generated);
        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(outputPath);
    }

    private static Color32[] ReadPixels(Texture2D texture, out int width, out int height)
    {
        if (texture == null)
        {
            width = 1;
            height = 1;
            return new[] { new Color32(0, 0, 0, 255) };
        }

        width = texture.width;
        height = texture.height;
        RenderTexture previous = RenderTexture.active;
        RenderTexture renderTexture = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Graphics.Blit(texture, renderTexture);
        RenderTexture.active = renderTexture;

        Texture2D readableCopy = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        readableCopy.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
        readableCopy.Apply();
        Color32[] pixels = readableCopy.GetPixels32();

        UnityEngine.Object.DestroyImmediate(readableCopy);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(renderTexture);
        return pixels;
    }

    private static byte SampleChannel(Color32[] pixels, int sourceWidth, int sourceHeight, int x, int y, int targetWidth, int targetHeight)
    {
        if (pixels == null || pixels.Length == 0)
        {
            return 0;
        }

        int sourceX = Mathf.Clamp(Mathf.RoundToInt((x / (float)Mathf.Max(1, targetWidth - 1)) * (sourceWidth - 1)), 0, sourceWidth - 1);
        int sourceY = Mathf.Clamp(Mathf.RoundToInt((y / (float)Mathf.Max(1, targetHeight - 1)) * (sourceHeight - 1)), 0, sourceHeight - 1);
        return pixels[sourceY * sourceWidth + sourceX].r;
    }

    private static void ConfigureJouleAnimations()
    {
        Avatar jouleAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(AvatarPath);
        if (jouleAvatar == null || !jouleAvatar.isValid || !jouleAvatar.isHuman)
        {
            throw new InvalidOperationException("El Avatar Humanoid de Joule no es válido: " + AvatarPath);
        }

        Avatar sourceAvatar = GetOrCreateMixamoSourceAvatar();

        foreach (string fileName in NewAnimationFiles)
        {
            string path = AnimationFolder + "/" + fileName;
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError("No se encontró ModelImporter para la animación: " + path);
                continue;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = sourceAvatar;
            importer.importAnimation = true;

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = Path.GetFileNameWithoutExtension(fileName);
                clip.takeName = "mixamo.com";
                clip.loopTime = fileName == "Falling Idle.fbx" || fileName == "Rope Climb.fbx" || fileName == "Swinging.fbx";
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
    }

    private static Avatar GetOrCreateMixamoSourceAvatar()
    {
        Avatar existing = AssetDatabase.LoadAssetAtPath<Avatar>(MixamoSourceAvatarPath);
        if (existing != null && existing.isValid && existing.isHuman)
        {
            return existing;
        }

        Avatar mixamoAvatar = AssetDatabase.LoadAllAssetsAtPath(AnimationFolder + "/Idle.fbx")
            .OfType<Avatar>()
            .FirstOrDefault(avatar => avatar.isValid && avatar.isHuman);
        if (mixamoAvatar == null)
        {
            throw new InvalidOperationException("Idle.fbx no contiene un Avatar Humanoid Mixamo compatible.");
        }

        Avatar copy = UnityEngine.Object.Instantiate(mixamoAvatar);
        copy.name = "JouleMixamoSourceAvatar";
        AssetDatabase.CreateAsset(copy, MixamoSourceAvatarPath);
        AssetDatabase.SaveAssets();
        return copy;
    }

    private static void ConfigureJouleAnimatorController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            throw new InvalidOperationException("No se pudo cargar el AnimatorController: " + ControllerPath);
        }

        EnsureParameter(controller, "VelocidadVertical", AnimatorControllerParameterType.Float);
        EnsureParameter(controller, "MagnetThrow", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "PullRope", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "Overdrive", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "RopeClimb", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "ClimbSpeed", AnimatorControllerParameterType.Float);
        EnsureParameter(controller, "Swinging", AnimatorControllerParameterType.Bool);

        Dictionary<string, AnimationClip> clips = NewAnimationFiles.ToDictionary(
            fileName => Path.GetFileNameWithoutExtension(fileName),
            fileName => LoadAnimationClip(AnimationFolder + "/" + fileName));

        AnimatorStateMachine baseMachine = controller.layers[0].stateMachine;
        AnimatorState falling = GetOrCreateState(baseMachine, "Falling", clips["Falling Idle"]);
        AnimatorState ropeClimb = GetOrCreateState(baseMachine, "RopeClimb", clips["Rope Climb"]);
        AnimatorState swinging = GetOrCreateState(baseMachine, "Swinging", clips["Swinging"]);
        ropeClimb.speedParameterActive = true;
        ropeClimb.speedParameter = "ClimbSpeed";

        AddAnyTransitionIfMissing(baseMachine, falling, transition =>
        {
            transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "EnSuelo");
            transition.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocidadVertical");
        });
        AddAnyTransitionIfMissing(baseMachine, ropeClimb, transition => transition.AddCondition(AnimatorConditionMode.If, 0f, "RopeClimb"));
        AddAnyTransitionIfMissing(baseMachine, swinging, transition => transition.AddCondition(AnimatorConditionMode.If, 0f, "Swinging"));

        AddTransitionIfMissing(falling, FindState(baseMachine, "Idle"), transition =>
        {
            transition.AddCondition(AnimatorConditionMode.If, 0f, "EnSuelo");
            transition.AddCondition(AnimatorConditionMode.Less, 0.1f, "Velocidad");
        });
        AddTransitionIfMissing(falling, FindState(baseMachine, "Running"), transition =>
        {
            transition.AddCondition(AnimatorConditionMode.If, 0f, "EnSuelo");
            transition.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Velocidad");
        });
        AddTransitionIfMissing(ropeClimb, FindState(baseMachine, "Idle"), transition => transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "RopeClimb"));
        AddTransitionIfMissing(swinging, FindState(baseMachine, "Idle"), transition => transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "Swinging"));

        AvatarMask mask = CreateUpperBodyMask();
        AnimatorControllerLayer upperLayer = GetOrCreateLayer(controller, "UpperBody");
        upperLayer.avatarMask = mask;
        upperLayer.defaultWeight = 1f;

        AnimatorStateMachine upperMachine = upperLayer.stateMachine;
        AnimatorState upperDefault = GetOrCreateState(upperMachine, "UpperBodyDefault", null);
        upperMachine.defaultState = upperDefault;
        AnimatorState throwState = GetOrCreateState(upperMachine, "MagnetThrow", clips["Goalie Throw"]);
        AnimatorState obsoletePullState = FindState(upperMachine, "PullingArope");
        if (obsoletePullState != null)
        {
            upperMachine.RemoveState(obsoletePullState);
        }

        AnimatorState pullState = GetOrCreateState(upperMachine, "Pulling A Rope", clips["Pulling A Rope"]);

        AddAnyTransitionIfMissing(upperMachine, throwState, transition => transition.AddCondition(AnimatorConditionMode.If, 0f, "MagnetThrow"));
        AddAnyTransitionIfMissing(upperMachine, pullState, transition => transition.AddCondition(AnimatorConditionMode.If, 0f, "PullRope"));
        AddAnyTransitionIfMissing(upperMachine, pullState, transition => transition.AddCondition(AnimatorConditionMode.If, 0f, "Overdrive"));
        AddExitTransitionIfMissing(throwState, 0.9f, null);
        AddExitTransitionIfMissing(pullState, 0.9f, transition => transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "PullRope"));

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureScene(GameObject glovePrefab, GameObject sentinelPrefab, GameObject turbinePrefab)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject joule = GameObject.Find("Joule");
        if (joule == null)
        {
            throw new InvalidOperationException("No se encontró el objeto Joule en " + ScenePath);
        }

        JouleMagneticController magneticController = joule.GetComponent<JouleMagneticController>();
        if (magneticController == null)
        {
            magneticController = joule.AddComponent<JouleMagneticController>();
        }

        SetObjectReference(magneticController, "glovePrefab", glovePrefab);
        SetObjectReference(magneticController, "ropeMaterial", AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Magnetic/MagneticRope.mat"));
        SetObjectReference(magneticController, "aimCamera", Camera.main);

        if (Camera.main != null)
        {
            JouleCameraFollow cameraFollow = Camera.main.GetComponent<JouleCameraFollow>();
            if (cameraFollow == null)
            {
                cameraFollow = Camera.main.gameObject.AddComponent<JouleCameraFollow>();
            }

            cameraFollow.Target = joule.transform;
        }

        RemoveProvisionalObject("WindTowerEngine_Provisional");
        RemoveProvisionalObject("Sentinel_Provisional");

        if (turbinePrefab != null)
        {
            GameObject turbine = PrefabUtility.InstantiatePrefab(turbinePrefab, scene) as GameObject;
            turbine.name = "WindTowerEngine_Provisional";
            turbine.transform.position = new Vector3(0f, 0f, 8f);
        }

        if (sentinelPrefab != null)
        {
            GameObject sentinel = PrefabUtility.InstantiatePrefab(sentinelPrefab, scene) as GameObject;
            sentinel.name = "Sentinel_Provisional";
            sentinel.transform.position = new Vector3(3f, 1.5f, 5f);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static AvatarMask CreateUpperBodyMask()
    {
        const string path = AnimationFolder + "/JouleUpperBody.mask";
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
        if (mask == null)
        {
            mask = new AvatarMask { name = "JouleUpperBody" };
            AssetDatabase.CreateAsset(mask, path);
        }

        for (AvatarMaskBodyPart index = AvatarMaskBodyPart.Root; index < AvatarMaskBodyPart.LastBodyPart; index++)
        {
            mask.SetHumanoidBodyPartActive(index, false);
        }

        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
        EditorUtility.SetDirty(mask);
        return mask;
    }

    private static AnimatorControllerLayer GetOrCreateLayer(AnimatorController controller, string layerName)
    {
        foreach (AnimatorControllerLayer layer in controller.layers)
        {
            if (layer.name == layerName)
            {
                return layer;
            }
        }

        controller.AddLayer(layerName);
        return controller.layers[controller.layers.Length - 1];
    }

    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        if (controller.parameters.Any(parameter => parameter.name == name))
        {
            return;
        }

        controller.AddParameter(name, type);
    }

    private static AnimatorState GetOrCreateState(AnimatorStateMachine machine, string name, Motion motion)
    {
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state.name == name)
            {
                child.state.motion = motion;
                return child.state;
            }
        }

        AnimatorState state = machine.AddState(name, new Vector3(300f, machine.states.Length * 60f, 0f));
        state.motion = motion;
        return state;
    }

    private static AnimatorState FindState(AnimatorStateMachine machine, string name)
    {
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state.name == name)
            {
                return child.state;
            }
        }

        return null;
    }

    private static void AddAnyTransitionIfMissing(AnimatorStateMachine machine, AnimatorState destination, Action<AnimatorStateTransition> configure)
    {
        if (destination == null || machine.anyStateTransitions.Any(transition => transition.destinationState == destination))
        {
            return;
        }

        AnimatorStateTransition transition = machine.AddAnyStateTransition(destination);
        transition.hasExitTime = false;
        transition.duration = 0.1f;
        configure(transition);
    }

    private static void AddTransitionIfMissing(AnimatorState source, AnimatorState destination, Action<AnimatorStateTransition> configure)
    {
        if (source == null || destination == null || source.transitions.Any(transition => transition.destinationState == destination))
        {
            return;
        }

        AnimatorStateTransition transition = source.AddTransition(destination);
        transition.hasExitTime = false;
        transition.duration = 0.1f;
        configure(transition);
    }

    private static void AddExitTransitionIfMissing(AnimatorState source, float exitTime, Action<AnimatorStateTransition> configure)
    {
        if (source == null || source.transitions.Any(transition => transition.isExit))
        {
            return;
        }

        AnimatorStateTransition transition = source.AddExitTransition();
        transition.hasExitTime = true;
        transition.exitTime = exitTime;
        transition.duration = 0.1f;
        if (configure != null)
        {
            configure(transition);
        }
    }

    private static AnimationClip LoadAnimationClip(string path)
    {
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(candidate => !candidate.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
        if (clip == null)
        {
            throw new InvalidOperationException("No se encontró AnimationClip en " + path);
        }

        return clip;
    }

    private static void ReplaceMaterialByName(GameObject root, string materialName, Material replacement)
    {
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && materials[i].name.IndexOf(materialName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    materials[i] = replacement;
                }
            }

            renderer.sharedMaterials = materials;
        }
    }

    private static Material CreateOrUpdateEmissionMaterial(string path, string name, Color baseColor, Color emissionColor)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(FindUrpLitShader()) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = FindUrpLitShader();
        material.SetColor("_BaseColor", baseColor);
        material.SetColor("_EmissionColor", emissionColor);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Shader FindUrpLitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            throw new InvalidOperationException("No se encontró un shader Lit compatible.");
        }

        return shader;
    }

    private static Material CreateLineMaterial()
    {
        return CreateOrUpdateEmissionMaterial(
            MaterialFolder + "/Magnetic/MagneticRope.mat",
            "MagneticRope",
            new Color(1f, 0.01f, 0.01f, 1f),
            MagneticPolarity.Red.EmissionColor());
    }

    private static void SetTexture(Material material, string property, Texture texture)
    {
        if (material.HasProperty(property))
        {
            material.SetTexture(property, texture);
        }
    }

    private static Texture2D GetTexture(Dictionary<string, Texture2D> textures, string suffix)
    {
        textures.TryGetValue(suffix, out Texture2D texture);
        return texture;
    }

    private static string GetTextureSuffix(string name)
    {
        string[] suffixes = { "_Base_color", "_Normal_DirectX", "_Mixed_AO", "_Metallic", "_Roughness", "_Emissive", "_Opacity" };
        return suffixes.FirstOrDefault(suffix => name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
    }

    private static string FindGroupName(string value, IEnumerable<string> groupNames)
    {
        return groupNames.FirstOrDefault(group => value.Contains(group.ToLowerInvariant()));
    }

    private static void RemoveColliders(GameObject root)
    {
        foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
        {
            UnityEngine.Object.DestroyImmediate(collider);
        }
    }

    private static GameObject SavePrefab(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }

    private static void SetObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetRotorReferences(TurbineController controller, GameObject model)
    {
        var rotors = new List<Transform>();
        foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
        {
            string name = child.name.ToLowerInvariant();
            if (name.Contains("rotor") || name.Contains("blade") || name.Contains("fan") || name.Contains("propeller"))
            {
                rotors.Add(child);
            }
        }

        SerializedObject serialized = new SerializedObject(controller);
        SerializedProperty property = serialized.FindProperty("rotorTransforms");
        property.arraySize = rotors.Count;
        for (int i = 0; i < rotors.Count; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = rotors[i];
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Bounds GetRendererBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return new Bounds(root.transform.position, Vector3.zero);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }

    private static Vector3 DivideByLossyScale(Vector3 value, Vector3 scale)
    {
        return new Vector3(
            value.x / Mathf.Max(0.0001f, scale.x),
            value.y / Mathf.Max(0.0001f, scale.y),
            value.z / Mathf.Max(0.0001f, scale.z));
    }

    private static void RemoveProvisionalObject(string objectName)
    {
        GameObject existing = GameObject.Find(objectName);
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing);
        }
    }

    private static int ValidateGlove()
    {
        int errors = 0;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/MagneticGlove.prefab");
        if (prefab == null)
        {
            Debug.LogError("Falta MagneticGlove.prefab.");
            return 1;
        }

        if (prefab.GetComponentsInChildren<Collider>(true).Length > 0)
        {
            Debug.LogError("MagneticGlove.prefab contiene colliders.");
            errors++;
        }

        int triangles = CountTriangles(GloveModelPath);
        if (triangles >= 40000)
        {
            Debug.LogError("El guante supera 40.000 triángulos: " + triangles);
            errors++;
        }

        return errors;
    }

    private static int ValidateSentinel()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/Sentinel.prefab");
        if (prefab == null)
        {
            Debug.LogError("Falta Sentinel.prefab.");
            return 1;
        }

        int errors = 0;
        foreach (Transform child in prefab.GetComponentsInChildren<Transform>(true))
        {
            if ((child.name == "Object_6" || child.name == "Object_7") && child.gameObject.activeSelf)
            {
                Debug.LogError(child.name + " sigue activo en Sentinel.prefab.");
                errors++;
            }
        }

        if (prefab.GetComponent<SphereCollider>() == null)
        {
            Debug.LogError("Sentinel.prefab no tiene SphereCollider raíz.");
            errors++;
        }

        return errors;
    }

    private static int ValidateTurbineTextures()
    {
        int errors = 0;
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TurbineTextureFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.maxTextureSize > 2048)
            {
                Debug.LogError("Textura de turbina no optimizada: " + path);
                errors++;
            }
        }

        return errors;
    }

    private static int ValidateAnimations()
    {
        int errors = 0;
        Avatar sourceAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(MixamoSourceAvatarPath);
        foreach (string fileName in NewAnimationFiles)
        {
            string path = AnimationFolder + "/" + fileName;
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null || importer.animationType != ModelImporterAnimationType.Human || importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther || importer.sourceAvatar != sourceAvatar)
            {
                Debug.LogError("Animación no retargeteada correctamente: " + path);
                errors++;
            }

            if (!AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Any())
            {
                Debug.LogError("No hay AnimationClip importado en: " + path);
                errors++;
            }
        }

        return errors;
    }

    private static int ValidateAnimatorController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError("Falta JouleAnimator.controller.");
            return 1;
        }

        string[] requiredParameters = { "VelocidadVertical", "MagnetThrow", "PullRope", "Overdrive", "RopeClimb", "ClimbSpeed", "Swinging" };
        int errors = requiredParameters.Count(parameter => controller.parameters.All(existing => existing.name != parameter));
        if (errors > 0)
        {
            Debug.LogError("Faltan parámetros del Animator de Joule.");
        }

        return errors;
    }

    private static int CountTriangles(string assetPath)
    {
        int triangles = 0;
        foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Mesh>())
        {
            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                triangles += (int)mesh.GetIndexCount(subMesh) / 3;
            }
        }

        return triangles;
    }

    [InitializeOnLoadMethod]
    private static void EnsureRopeMaterialExists()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += CreateRopeMaterialIfNeeded;
        }
    }

    private static void CreateRopeMaterialIfNeeded()
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder + "/Magnetic"))
        {
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Magnetic/MagneticRope.mat") == null)
        {
            CreateLineMaterial();
            AssetDatabase.SaveAssets();
        }
    }
}
