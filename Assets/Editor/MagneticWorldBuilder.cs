using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public static class MagneticWorldBuilder
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string PrefabFolder = "Assets/Prefabs";
    private const string MaterialFolder = "Assets/Materials/Magnetic";
    private const string CityPath = "Assets/Models/City/cyberpunk_city.glb";
    private const string FactoryPath = "Assets/Models/Fabrics/industrial_turbine_assembly_in_factory.glb";
    private const string TurbinePrefabPath = "Assets/Prefabs/WindTowerEngine.prefab";
    private const string SentinelPrefabPath = "Assets/Prefabs/Sentinel.prefab";
    private const float CityTargetFootprint = 500f;

    [MenuItem("Magnetic Overdrive/Build Playable Cyberpunk Level")]
    public static void BuildPlayableLevel()
    {
        ConfigureTurbineAnimator();
        GameObject anchorPrefab = CreateAnchorPrefab();
        GameObject buildPadPrefab = CreateBuildPadPrefab();
        GameObject projectilePrefab = CreateProjectilePrefab();
        AssignSentinelProjectile(projectilePrefab);
        GameObject cityPrefab = CreateCityPrefab();
        GameObject factoryPrefab = CreateFactoryPrefab(buildPadPrefab);
        ConfigureScene(cityPrefab, factoryPrefab, anchorPrefab);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Magnetic Overdrive: nivel jugable cyberpunk generado.");
    }

    [MenuItem("Magnetic Overdrive/Validate Playable Level")]
    public static void ValidatePlayableLevel()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        int errors = 0;
        errors += RequireObject("PlayableLevelRoot");
        errors += RequireObject("GameSystems");
        errors += RequireComponent<JouleMagneticController>("Joule");
        errors += RequireComponent<GameplayInputRouter>("Joule");
        errors += RequireComponent<JouleHealth>("Joule");
        errors += RequireObject("Main Camera");

        int factories = Object.FindObjectsByType<ContaminatedFactory>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
        int sentinels = Object.FindObjectsByType<SentinelEnemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
        int anchors = Object.FindObjectsByType<MagneticAnchor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
        if (factories != 3) { Debug.LogError("Se esperaban 3 fábricas y hay " + factories); errors++; }
        if (sentinels != 6) { Debug.LogError("Se esperaban 6 centinelas y hay " + sentinels); errors++; }
        if (anchors != 14) { Debug.LogError("Se esperaban 14 anclajes y hay " + anchors); errors++; }

        Physics.SyncTransforms();
        GameObject joule = GameObject.Find("Joule");
        if (joule != null)
        {
            if (joule.transform.position.magnitude > 2000f)
            {
                Debug.LogError("Joule esta demasiado lejos del origen: " + joule.transform.position);
                errors++;
            }

            if (Physics.Raycast(joule.transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit groundHit, 20f, ~0, QueryTriggerInteraction.Ignore))
            {
                float groundDistance = joule.transform.position.y - groundHit.point.y;
                if (groundDistance > 2.5f)
                {
                    Debug.LogError("Joule parece estar bajo/lejos del suelo: " + groundDistance.ToString("0.0") + " m");
                    errors++;
                }
            }
            else
            {
                Debug.LogError("No hay suelo bajo Joule en la escena.");
                errors++;
            }

            Vector3 capsuleBottom = joule.transform.position + Vector3.up * 0.45f;
            Vector3 capsuleTop = joule.transform.position + Vector3.up * 1.65f;
            foreach (Collider overlap in Physics.OverlapCapsule(capsuleBottom, capsuleTop, 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!overlap.transform.IsChildOf(joule.transform))
                {
                    Debug.LogError("Joule aparece dentro de geometria: " + overlap.name);
                    errors++;
                    break;
                }
            }
        }

        foreach (SentinelEnemy sentinel in Object.FindObjectsByType<SentinelEnemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            bool insideGeometry = false;
            foreach (Collider overlap in Physics.OverlapSphere(sentinel.transform.position, 1.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!overlap.transform.IsChildOf(sentinel.transform))
                {
                    insideGeometry = true;
                    break;
                }
            }

            if (insideGeometry)
            {
                Debug.LogError("Centinela dentro de geometria: " + sentinel.name);
                errors++;
            }
        }

        GameObject turbinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurbinePrefabPath);
        if (turbinePrefab != null)
        {
            Bounds turbineBounds = GetRendererBounds(turbinePrefab);
            float expectedHeight = turbineBounds.size.y * turbinePrefab.transform.localScale.y;
            if (expectedHeight < 20f)
            {
                Debug.LogError("La turbina es demasiado pequeña: " + expectedHeight.ToString("0.0") + " m");
                errors++;
            }
        }

        Camera mainCamera = Camera.main;
        if (mainCamera != null && mainCamera.farClipPlane < 1500f)
        {
            Debug.LogError("La camara principal tiene far clip demasiado bajo para la ciudad: " + mainCamera.farClipPlane);
            errors++;
        }

        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material == null || material.shader == null)
                {
                    Debug.LogError("Material faltante en " + renderer.name);
                    errors++;
                }
            }
        }

        if (!EditorBuildSettings.scenes.Any(buildScene => buildScene.enabled && buildScene.path == ScenePath))
        {
            Debug.LogError("SampleScene no esta habilitada en Build Settings.");
            errors++;
        }

        if (errors == 0)
        {
            Debug.Log("Magnetic Overdrive: validación de nivel jugable sin errores.");
        }
        else
        {
            Debug.LogError("Magnetic Overdrive: validación de nivel terminó con " + errors + " error(es).");
        }
    }

    private static int RequireObject(string name)
    {
        if (GameObject.Find(name) != null)
        {
            return 0;
        }

        Debug.LogError("Falta objeto de escena: " + name);
        return 1;
    }

    private static int RequireComponent<T>(string objectName) where T : Component
    {
        GameObject gameObject = GameObject.Find(objectName);
        if (gameObject != null && gameObject.GetComponent<T>() != null)
        {
            return 0;
        }

        Debug.LogError("Falta " + typeof(T).Name + " en " + objectName);
        return 1;
    }

    private static void ConfigureTurbineAnimator()
    {
        const string controllerPath = "Assets/Models/Turbine/WindTowerAnimator.controller";
        const string prefabPath = "Assets/Prefabs/WindTowerEngine.prefab";
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Models/Turbine/source/WindTowerEngine_01.fbx")
            .OfType<AnimationClip>()
            .FirstOrDefault(candidate => !candidate.name.StartsWith("__preview__"));
        if (clip == null)
        {
            return;
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        }

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState state = machine.states.Length > 0 ? machine.states[0].state : machine.AddState("RotorLoop");
        state.motion = clip;
        machine.defaultState = state;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
        Transform model = prefabContents.transform.Find("TurbineModel");
        if (model != null)
        {
            Animator animator = model.GetComponent<Animator>();
            if (animator == null)
            {
                animator = model.gameObject.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = controller;
        }

        PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
        PrefabUtility.UnloadPrefabContents(prefabContents);
    }

    private static GameObject CreateCityPrefab()
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CityPath);
        if (modelAsset == null)
        {
            throw new System.InvalidOperationException("No se encontro cyberpunk_city.glb.");
        }

        GameObject root = new GameObject("CyberpunkCity");
        GameObject model = Object.Instantiate(modelAsset);
        model.name = "CityModel";
        model.transform.SetParent(root.transform, false);
        return SavePrefab(root, PrefabFolder + "/CyberpunkCity.prefab");
    }

    private static GameObject CreateAnchorPrefab()
    {
        GameObject root = new GameObject("MagneticAnchor");
        root.AddComponent<MagneticAnchor>();
        SphereCollider collider = root.AddComponent<SphereCollider>();
        collider.radius = 0.55f;

        Material material = CreateEmissionMaterial(MaterialFolder + "/AnchorBeacon.mat", "AnchorBeacon", new Color(0.01f, 0.08f, 0.1f), new Color(0.01f, 5f, 7f));
        LineRenderer ring = root.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = 32;
        ring.startWidth = 0.035f;
        ring.endWidth = 0.035f;
        ring.sharedMaterial = material;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i / (float)ring.positionCount * Mathf.PI * 2f;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * 0.55f, 0f, Mathf.Sin(angle) * 0.55f));
        }

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "AnchorCore";
        core.transform.SetParent(root.transform, false);
        core.transform.localScale = Vector3.one * 0.14f;
        core.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(core.GetComponent<Collider>());
        Light light = new GameObject("AnchorLight").AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.01f, 0.8f, 1f);
        light.range = 3f;
        light.intensity = 2.5f;
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = Vector3.up * 0.2f;
        return SavePrefab(root, PrefabFolder + "/MagneticAnchor.prefab");
    }

    private static GameObject CreateProjectilePrefab()
    {
        GameObject root = new GameObject("SentinelProjectile");
        SphereCollider collider = root.AddComponent<SphereCollider>();
        collider.radius = 0.15f;
        collider.isTrigger = true;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "Visual";
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = Vector3.one * 0.18f;
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.GetComponent<Renderer>().sharedMaterial = CreateEmissionMaterial(MaterialFolder + "/Projectile.mat", "Projectile", new Color(0.05f, 0.005f, 0.005f), new Color(8f, 0.02f, 0.005f));

        Light light = new GameObject("Light").AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.05f, 0.01f);
        light.range = 1.2f;
        light.intensity = 4f;
        light.transform.SetParent(root.transform, false);

        root.AddComponent<EnergyProjectile>();
        return SavePrefab(root, PrefabFolder + "/SentinelProjectile.prefab");
    }

    private static void AssignSentinelProjectile(GameObject projectilePrefab)
    {
        const string path = "Assets/Prefabs/Sentinel.prefab";
        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        SentinelEnemy sentinel = contents.GetComponent<SentinelEnemy>();
        if (sentinel != null)
        {
            SerializedObject serialized = new SerializedObject(sentinel);
            SerializedProperty property = serialized.FindProperty("projectilePrefab");
            if (property != null)
            {
                property.objectReferenceValue = projectilePrefab;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    private static GameObject CreateBuildPadPrefab()
    {
        GameObject root = new GameObject("WindTurbineBuildPad");
        BuildPad pad = root.AddComponent<BuildPad>();
        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(4f, 2f, 4f);
        trigger.center = Vector3.up;

        Material material = CreateEmissionMaterial(MaterialFolder + "/BuildPad.mat", "BuildPad", new Color(0.01f, 0.1f, 0.08f), new Color(0.02f, 5f, 2.5f));
        LineRenderer ring = root.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = 48;
        ring.startWidth = 0.06f;
        ring.endWidth = 0.06f;
        ring.sharedMaterial = material;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i / (float)ring.positionCount * Mathf.PI * 2f;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * 1.8f, 0.05f, Mathf.Sin(angle) * 1.8f));
        }

        Transform buildPoint = new GameObject("BuildPoint").transform;
        buildPoint.SetParent(root.transform, false);
        buildPoint.localPosition = Vector3.zero;
        return SavePrefab(root, PrefabFolder + "/WindTurbineBuildPad.prefab");
    }

    private static GameObject CreateFactoryPrefab(GameObject buildPadPrefab)
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FactoryPath);
        GameObject turbinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurbinePrefabPath);
        if (modelAsset == null || turbinePrefab == null)
        {
            throw new System.InvalidOperationException("Falta el modelo de fabrica o el prefab de turbina.");
        }

        GameObject root = new GameObject("ContaminatedFactory");
        GameObject model = Object.Instantiate(modelAsset);
        model.name = "FactoryModel";
        model.transform.SetParent(root.transform, false);
        Bounds bounds = GetRendererBounds(model);
        float targetHeight = Mathf.Clamp(bounds.size.y, 8f, 28f);
        if (bounds.size.y > 0.001f)
        {
            model.transform.localScale = Vector3.one * (targetHeight / bounds.size.y);
        }

        Bounds scaledBounds = GetRendererBounds(root);
        BoxCollider bodyCollider = root.AddComponent<BoxCollider>();
        bodyCollider.center = root.transform.InverseTransformPoint(scaledBounds.center);
        bodyCollider.size = DivideByScale(scaledBounds.size, root.transform.lossyScale);

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "PollutionCore";
        core.transform.SetParent(root.transform, false);
        core.transform.localPosition = new Vector3(0f, targetHeight * 0.45f, 0f);
        core.transform.localScale = Vector3.one * 0.6f;
        Material coreMaterial = CreateEmissionMaterial(MaterialFolder + "/PollutionCore.mat", "PollutionCore", new Color(0.18f, 0.01f, 0.005f), new Color(8f, 0.02f, 0.005f));
        core.GetComponent<Renderer>().sharedMaterial = coreMaterial;

        Transform padPoint = new GameObject("BuildPadPoint").transform;
        padPoint.SetParent(root.transform, false);
        padPoint.localPosition = new Vector3(0f, Mathf.Max(0f, -scaledBounds.min.y) + 0.05f, 0f);
        ParticleSystem smoke = CreateSmoke(root.transform, new Vector3(0f, targetHeight * 0.8f, 0f));

        ContaminatedFactory factory = root.AddComponent<ContaminatedFactory>();
        factory.Configure(buildPadPrefab, turbinePrefab, padPoint, new[] { smoke });
        return SavePrefab(root, PrefabFolder + "/ContaminatedFactory.prefab");
    }

    private static ParticleSystem CreateSmoke(Transform parent, Vector3 localPosition)
    {
        GameObject smokeObject = new GameObject("ToxicSmoke");
        smokeObject.transform.SetParent(parent, false);
        smokeObject.transform.localPosition = localPosition;
        ParticleSystem particles = smokeObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 2.5f);
        main.startColor = new Color(0.025f, 0.035f, 0.04f, 0.72f);
        main.maxParticles = 100;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystemRenderer particleRenderer = smokeObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = CreateEmissionMaterial(MaterialFolder + "/ToxicSmoke.mat", "ToxicSmoke", new Color(0.02f, 0.025f, 0.03f, 1f), new Color(0f, 0f, 0f, 1f));
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 16f;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.35f;
        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.y = 0.6f;
        particles.Play();
        return particles;
    }

    private static void ConfigureScene(GameObject cityPrefab, GameObject factoryPrefab, GameObject anchorPrefab)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        RemoveIfExists("PlayableLevelRoot");
        RemoveIfExists("WindTowerEngine_Provisional");
        RemoveIfExists("Sentinel_Provisional");
        RemoveIfExists("Enviroment");
        GameObject joule = GameObject.Find("Joule");
        Camera camera = Camera.main;
        if (joule == null || camera == null)
        {
            throw new System.InvalidOperationException("No se encontro Joule o Main Camera en la escena principal.");
        }

        GameObject levelRoot = new GameObject("PlayableLevelRoot");
        GameObject city = PrefabUtility.InstantiatePrefab(cityPrefab, scene) as GameObject;
        city.name = "CyberpunkCity_Main";
        city.transform.SetParent(levelRoot.transform, false);

        Bounds rawBounds = GetRendererBounds(city);
        float rawFootprint = Mathf.Max(rawBounds.size.x, rawBounds.size.z);
        float cityScale = rawFootprint > 1f ? CityTargetFootprint / rawFootprint : 1f;
        city.transform.localScale = Vector3.one * cityScale;
        Physics.SyncTransforms();

        Bounds cityBounds = GetRendererBounds(city);
        AddCityColliders(city);
        AddGroundCollider(city, cityBounds);
        Physics.SyncTransforms();

        float groundY = cityBounds.min.y;
        float width = Mathf.Max(40f, cityBounds.size.x);
        float depth = Mathf.Max(40f, cityBounds.size.z);
        Vector3 start = DeterministicSpawn(cityBounds);
        joule.transform.position = start;
        joule.tag = "Player";
        Debug.Log(string.Format("Magnetic Overdrive: spawn determinista en ({0:0.0}, {1:0.0}, {2:0.0})", start.x, start.y, start.z));

        Rigidbody jouleBody = joule.GetComponent<Rigidbody>();
        if (jouleBody != null)
        {
            jouleBody.interpolation = RigidbodyInterpolation.Interpolate;
            jouleBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        camera.farClipPlane = 2500f;
        camera.nearClipPlane = 0.1f;

        AddOrGet<JouleHealth>(joule);
        AddOrGet<GameplayInputRouter>(joule);
        JouleMagneticController magnetic = AddOrGet<JouleMagneticController>(joule);
        SetReference(magnetic, "glovePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/MagneticGlove.prefab"));
        SetReference(magnetic, "ropeMaterial", AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/MagneticRope.mat"));
        SetReference(magnetic, "aimCamera", camera);

        JouleCameraFollow cameraFollow = camera.GetComponent<JouleCameraFollow>();
        if (cameraFollow == null)
        {
            cameraFollow = camera.gameObject.AddComponent<JouleCameraFollow>();
        }

        cameraFollow.Target = joule.transform;
        SetSerializedFloat(cameraFollow, "maxPitch", 85f);
        SetSerializedFloat(cameraFollow, "minPitch", -60f);
        SetSerializedFloat(magnetic, "aimAssistRadius", 1.2f);
        ConfigurePlayerInput(joule.GetComponent<PlayerInput>());

        GameObject systems = new GameObject("GameSystems");
        systems.transform.SetParent(levelRoot.transform, false);
        systems.AddComponent<GameProgress>();
        systems.AddComponent<GameFlowController>();
        systems.AddComponent<WorldEnvironmentController>();
        systems.AddComponent<GameUIController>();

        GameObject factoryParent = new GameObject("ContaminatedFactories");
        factoryParent.transform.SetParent(levelRoot.transform, false);
        Vector3[] factoryCandidates =
        {
            start + Vector3.forward * 30f,
            start + Vector3.forward * 16f + Vector3.right * 42f,
            start + Vector3.forward * 62f - Vector3.right * 30f
        };

        Vector3[] factoryPositions = new Vector3[factoryCandidates.Length];
        for (int i = 0; i < factoryCandidates.Length; i++)
        {
            Vector3 candidate = ClampInsideXZ(factoryCandidates[i], cityBounds, 45f);
            factoryPositions[i] = SnapToGround(candidate, cityBounds, groundY);
            Debug.Log(string.Format("Magnetic Overdrive: fabrica {0} en ({1:0.0}, {2:0.0}, {3:0.0})", i + 1, factoryPositions[i].x, factoryPositions[i].y, factoryPositions[i].z));
        }

        var factoryInstances = new List<GameObject>();
        for (int i = 0; i < factoryPositions.Length; i++)
        {
            GameObject factory = PrefabUtility.InstantiatePrefab(factoryPrefab, scene) as GameObject;
            factory.name = "ContaminatedFactory_" + (i + 1);
            factory.transform.SetParent(factoryParent.transform, true);
            factory.transform.position = factoryPositions[i];
            factoryInstances.Add(factory);
        }

        Physics.SyncTransforms();
        for (int i = 0; i < factoryInstances.Count; i++)
        {
            CreateFactoryPatrolGroup(factoryInstances[i], i, factoryPositions[i], factoryParent.transform);
        }

        GameObject sentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath);
        GameObject sentinelParent = new GameObject("Sentinels");
        sentinelParent.transform.SetParent(levelRoot.transform, false);
        for (int i = 0; i < factoryInstances.Count; i++)
        {
            Transform[] points = factoryInstances[i].GetComponentsInChildren<Transform>(true)
                .Where(point => point.name.StartsWith("PatrolPoint_"))
                .ToArray();
            for (int sentinelIndex = 0; sentinelIndex < 2; sentinelIndex++)
            {
                GameObject sentinel = PrefabUtility.InstantiatePrefab(sentinelPrefab, scene) as GameObject;
                sentinel.name = "Sentinel_" + (i * 2 + sentinelIndex + 1);
                sentinel.transform.SetParent(sentinelParent.transform, true);
                sentinel.transform.position = points[sentinelIndex * 2].position;
                sentinel.GetComponent<SentinelEnemy>()?.ConfigurePatrolPoints(points);
            }
        }

        GameObject anchorParent = new GameObject("MagneticAnchors");
        anchorParent.transform.SetParent(levelRoot.transform, false);
        List<Vector3> anchorPositions = BuildAnchorPositions(start, factoryPositions, groundY, depth);
        for (int i = 0; i < anchorPositions.Count; i++)
        {
            GameObject anchor = PrefabUtility.InstantiatePrefab(anchorPrefab, scene) as GameObject;
            anchor.name = "MagneticAnchor_" + (i + 1);
            anchor.transform.SetParent(anchorParent.transform, true);
            anchor.transform.position = anchorPositions[i];
        }

        GameObject killPlaneObject = new GameObject("KillPlane");
        killPlaneObject.transform.SetParent(levelRoot.transform, false);
        killPlaneObject.transform.position = new Vector3(cityBounds.center.x, groundY - 25f, cityBounds.center.z);
        BoxCollider killCollider = killPlaneObject.AddComponent<BoxCollider>();
        killCollider.isTrigger = true;
        killCollider.size = new Vector3(width * 2f, 1f, depth * 2f);
        KillPlane killPlane = killPlaneObject.AddComponent<KillPlane>();
        killPlane.Configure(joule.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void AddCityColliders(GameObject city)
    {
        int added = 0;
        foreach (MeshFilter meshFilter in city.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null || meshFilter.GetComponent<Collider>() != null || !IsTriangleOnlyMesh(mesh))
            {
                continue;
            }

            MeshCollider collider = meshFilter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            meshFilter.gameObject.isStatic = true;
            added++;
        }

        Debug.Log("Magnetic Overdrive: MeshColliders añadidos a la ciudad: " + added);
    }

    private static void AddGroundCollider(GameObject city, Bounds bounds)
    {
        GameObject ground = new GameObject("CityGroundCollider");
        ground.transform.SetParent(city.transform, false);
        ground.transform.localPosition = city.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
        BoxCollider groundCollider = ground.AddComponent<BoxCollider>();
        groundCollider.size = DivideByScale(new Vector3(bounds.size.x, 0.3f, bounds.size.z), city.transform.lossyScale);
    }

    private static Vector3 DeterministicSpawn(Bounds bounds)
    {
        float baseX = bounds.center.x;
        float baseZ = bounds.min.z + bounds.size.z * 0.15f;
        float streetMaxY = bounds.min.y + 15f;
        float top = bounds.max.y + 100f;
        float castLength = bounds.size.y + 200f;

        float[] xOffsets = { 0f, 20f, -20f, 40f, -40f, 60f, -60f, 80f, -80f, 100f, -100f };
        float[] zOffsets = { 0f, 20f, 40f, -20f, 60f, 80f, -60f };

        Vector3? best = null;
        float bestY = float.MaxValue;
        foreach (float dz in zOffsets)
        {
            foreach (float dx in xOffsets)
            {
                Vector3 origin = new Vector3(baseX + dx, top, baseZ + dz);
                if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, castLength, ~0, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > 0.5f
                    && hit.point.y >= bounds.min.y + 1f
                    && hit.point.y <= streetMaxY
                    && hit.point.y < bestY)
                {
                    bestY = hit.point.y;
                    best = new Vector3(origin.x, hit.point.y + 0.05f, origin.z);
                }
            }
        }

        if (best.HasValue)
        {
            return best.Value;
        }

        return new Vector3(baseX, bounds.min.y + 7f, baseZ);
    }

    private static Vector3 SnapToGround(Vector3 candidate, Bounds bounds, float fallbackY)
    {
        float top = bounds.max.y + 100f;
        if (Physics.Raycast(new Vector3(candidate.x, top, candidate.z), Vector3.down, out RaycastHit hit, bounds.size.y + 200f, ~0, QueryTriggerInteraction.Ignore))
        {
            return new Vector3(candidate.x, hit.point.y, candidate.z);
        }

        return new Vector3(candidate.x, fallbackY, candidate.z);
    }

    private static Vector3 ClampInsideXZ(Vector3 candidate, Bounds bounds, float margin)
    {
        candidate.x = Mathf.Clamp(candidate.x, bounds.min.x + margin, bounds.max.x - margin);
        candidate.z = Mathf.Clamp(candidate.z, bounds.min.z + margin, bounds.max.z - margin);
        return candidate;
    }

    private static bool IsTriangleOnlyMesh(Mesh mesh)
    {
        if (mesh.vertexCount < 3 || mesh.subMeshCount == 0)
        {
            return false;
        }

        for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
        {
            if (mesh.GetTopology(subMesh) != MeshTopology.Triangles || mesh.GetIndexCount(subMesh) < 3)
            {
                return false;
            }
        }

        return true;
    }

    private static void CreateFactoryPatrolGroup(GameObject factory, int index, Vector3 position, Transform parent)
    {
        float angleOffset = index * 0.7f;
        for (int i = 0; i < 4; i++)
        {
            float angle = angleOffset + i / 4f * Mathf.PI * 2f;
            GameObject point = new GameObject("PatrolPoint_" + i);
            point.transform.SetParent(factory.transform, false);
            point.transform.position = position + new Vector3(Mathf.Cos(angle) * 7f, 3f + (i % 2) * 2f, Mathf.Sin(angle) * 7f);
            ClearPatrolPoint(point.transform, position, 5f);
        }
    }

    private static void ClearPatrolPoint(Transform point, Vector3 anchor, float fallbackHeight)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Vector3 basePosition = point.position;
            basePosition.y = anchor.y + fallbackHeight + attempt * 3f;
            point.position = basePosition;
            if (!Physics.CheckSphere(point.position, 1.1f, ~0, QueryTriggerInteraction.Ignore))
            {
                return;
            }

            Vector3 toAnchor = anchor - point.position;
            toAnchor.y = 0f;
            if (toAnchor.sqrMagnitude > 0.01f)
            {
                point.position += toAnchor.normalized * 1.5f;
            }
        }
    }

    private static List<Vector3> BuildAnchorPositions(Vector3 start, Vector3[] factories, float groundY, float depth)
    {
        var positions = new List<Vector3>();
        Vector3 previous = start + Vector3.up * 5f;
        for (int factoryIndex = 0; factoryIndex < factories.Length; factoryIndex++)
        {
            Vector3 target = factories[factoryIndex] + Vector3.up * (factoryIndex == 2 ? 10f : 7f);
            for (int step = 1; step <= 4; step++)
            {
                float t = step / 4f;
                Vector3 point = Vector3.Lerp(previous, target, t);
                point.y = Mathf.Max(groundY + 5f, point.y + Mathf.Sin(t * Mathf.PI) * 7f);
                positions.Add(point);
            }

            previous = target;
        }

        positions.Add(factories[0] + new Vector3(10f, 9f, 8f));
        positions.Add(factories[1] + new Vector3(-8f, 11f, -8f));
        return positions;
    }

    private static void ConfigurePlayerInput(PlayerInput playerInput)
    {
        SerializedObject serialized = new SerializedObject(playerInput);
        SerializedProperty map = serialized.FindProperty("m_DefaultActionMap");
        if (map != null)
        {
            map.stringValue = "Player";
        }

        SerializedProperty notification = serialized.FindProperty("m_NotificationBehavior");
        if (notification != null)
        {
            notification.intValue = 3;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T AddOrGet<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private static void SetSerializedFloat(UnityEngine.Object target, string propertyName, float value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static Material CreateEmissionMaterial(string path, string name, Color baseColor, Color emission)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = Shader.Find("Universal Render Pipeline/Lit");
        material.SetColor("_BaseColor", baseColor);
        material.SetColor("_EmissionColor", emission);
        material.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject SavePrefab(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static Bounds GetRendererBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return new Bounds(root.transform.position, Vector3.one);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }

    private static Vector3 DivideByScale(Vector3 value, Vector3 scale)
    {
        return new Vector3(value.x / Mathf.Max(0.001f, scale.x), value.y / Mathf.Max(0.001f, scale.y), value.z / Mathf.Max(0.001f, scale.z));
    }

    private static bool HasTriangleTopology(Mesh mesh)
    {
        for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
        {
            if (mesh.GetTopology(subMesh) == MeshTopology.Triangles && mesh.GetIndexCount(subMesh) >= 3)
            {
                return true;
            }
        }

        return false;
    }

    private static void RemoveIfExists(string objectName)
    {
        GameObject existing = GameObject.Find(objectName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }
    }
}
