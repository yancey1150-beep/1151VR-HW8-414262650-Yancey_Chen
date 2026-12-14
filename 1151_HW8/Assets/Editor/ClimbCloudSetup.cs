using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ClimbCloudSetup
{
    private const string SpritesDir = "Assets/Sprites";
    private const string AnimationsDir = "Assets/Animations";
    private const string PrefabsDir = "Assets/Prefabs";
    private const string ScenesDir = "Assets/Scenes";

    private const string GameScenePath = ScenesDir + "/GameScene.unity";
    private const string ClearScenePath = ScenesDir + "/ClearScene.unity";
    private const string WalkClipPath = AnimationsDir + "/Walk.anim";
    private const string IdleClipPath = AnimationsDir + "/Idle.anim";
    private const string ControllerPath = AnimationsDir + "/CatAnimator.controller";
    private const string CloudPrefabPath = PrefabsDir + "/Cloud.prefab";

    private const string SessionAttemptKey = "ClimbCloud_HW8_AutoBuildAttempted";

    static ClimbCloudSetup()
    {
        if (Application.isBatchMode) return;
        if (SessionState.GetBool(SessionAttemptKey, false)) return;

        if (!File.Exists(GameScenePath) || !File.Exists(ClearScenePath))
        {
            SessionState.SetBool(SessionAttemptKey, true);
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                    (!File.Exists(GameScenePath) || !File.Exists(ClearScenePath)))
                {
                    BuildAll();
                }
            };
        }
    }

    [MenuItem("Tools/ClimbCloud/Rebuild Game")]
    public static void BuildAll()
    {
        EnsureFolder("Assets", "Sprites");
        EnsureFolder("Assets", "Animations");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Scenes");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 1. Configure sprite import settings (Pixels Per Unit calibrated for localScale = (1, 1, 1))
        Sprite catWalk1 = ImportSprite(SpritesDir + "/cat_walk1.png", 160f);
        Sprite catWalk2 = ImportSprite(SpritesDir + "/cat_walk2.png", 160f);
        Sprite catWalk3 = ImportSprite(SpritesDir + "/cat_walk3.png", 160f);
        Sprite cloudSprite = ImportSprite(SpritesDir + "/cloud.png", 135f);
        Sprite flagSprite = ImportSprite(SpritesDir + "/flag.png", 135f);
        Sprite bgSprite = ImportSprite(SpritesDir + "/background.png", 50f);
        Sprite clearBannerSprite = ImportSprite(SpritesDir + "/clear_banner.png", 160f);

        if (catWalk1 == null || catWalk2 == null || catWalk3 == null ||
            cloudSprite == null || flagSprite == null || bgSprite == null)
        {
            Debug.LogError("[ClimbCloudSetup] Missing one or more required sprites in Assets/Sprites/.");
            return;
        }

        // 2. Build Idle & Walk Animation Clips and Animator Controller
        AnimationClip idleClip = CreateSpriteClip(
            IdleClipPath,
            new[] { catWalk1 },
            new[] { 0f }
        );

        AnimationClip walkClip = CreateSpriteClip(
            WalkClipPath,
            new[] { catWalk1, catWalk2, catWalk3, catWalk2, catWalk1 },
            new[] { 0f, 0.12f, 0.24f, 0.36f, 0.48f }
        );

        AnimatorController controller = CreateCatAnimatorController(idleClip, walkClip);

        // 3. Build Cloud Prefab (SpriteRenderer + Static Rigidbody2D + BoxCollider2D + one-way PlatformEffector2D)
        GameObject cloudPrefab = CreateCloudPrefab(cloudSprite);

        // 4. Build ClearScene and GameScene
        BuildClearScene(bgSprite, cloudSprite, catWalk1, flagSprite, clearBannerSprite);
        BuildGameScene(bgSprite, cloudPrefab, catWalk1, flagSprite, controller);

        // 5. Register scenes in Build Settings (GameScene = 0, ClearScene = 1)
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(GameScenePath, true),
            new EditorBuildSettingsScene(ClearScenePath, true)
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ClimbCloudSetup] Successfully built GameScene, ClearScene, animations, cloud prefab, and build settings.");
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string full = parent + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(full))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static Sprite ImportSprite(string path, float pixelsPerUnit)
    {
        if (!File.Exists(path)) return null;

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            bool changed =
                importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                !Mathf.Approximately(importer.spritePixelsToUnits, pixelsPerUnit) ||
                !importer.alphaIsTransparency ||
                importer.mipmapEnabled ||
                importer.filterMode != FilterMode.Bilinear;

            if (changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsToUnits = pixelsPerUnit;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static AnimationClip CreateSpriteClip(string path, Sprite[] sprites, float[] times)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        AnimationClip clip = new AnimationClip
        {
            frameRate = 60f
        };

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = times[i],
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimatorController CreateCatAnimatorController(AnimationClip idleClip, AnimationClip walkClip)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle", new Vector3(260, 120, 0));
        idleState.motion = idleClip;

        AnimatorState walkState = sm.AddState("Walk", new Vector3(520, 120, 0));
        walkState.motion = walkClip;

        sm.defaultState = idleState;

        AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        toWalk.hasExitTime = false;
        toWalk.duration = 0f;

        AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        toIdle.hasExitTime = false;
        toIdle.duration = 0f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static GameObject CreateCloudPrefab(Sprite cloudSprite)
    {
        GameObject temp = new GameObject("cloud");
        SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
        sr.sprite = cloudSprite;
        sr.sortingOrder = 0;

        Rigidbody2D rb = temp.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;

        BoxCollider2D box = temp.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1.92f, 0.36f);
        box.offset = new Vector2(0f, 0.08f);
        box.usedByEffector = true;

        PlatformEffector2D effector = temp.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.useOneWayGrouping = true;
        effector.surfaceArc = 160f;
        effector.useColliderMask = false;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, CloudPrefabPath);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    private static GameObject CreateMainCamera(Color bgColor)
    {
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(0f, 0f, -10f);

        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bgColor;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 1000f;

        camObj.AddComponent<AudioListener>();
        camObj.AddComponent<UniversalAdditionalCameraData>();
        return camObj;
    }

    private static void CreateGlobalLight()
    {
        GameObject lightObj = new GameObject("Global Light 2D");
        Light2D light2D = lightObj.AddComponent<Light2D>();
        light2D.lightType = Light2D.LightType.Global;
        light2D.intensity = 1f;
        light2D.color = Color.white;
    }

    private static void CreateOverlayText(string canvasName, string textValue, int fontSize, float bottomOffset, Color textColor, Color outlineColor)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) return;

        GameObject canvasObj = new GameObject(canvasName);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject textObj = new GameObject("Label");
        textObj.transform.SetParent(canvasObj.transform, false);

        Text label = textObj.AddComponent<Text>();
        label.font = font;
        label.text = textValue;
        label.fontSize = fontSize;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = textColor;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        Outline outline = textObj.AddComponent<Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(3f, -3f);

        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, bottomOffset);
    }

    private static void BuildGameScene(
        Sprite bgSprite,
        GameObject cloudPrefab,
        Sprite catSprite,
        Sprite flagSprite,
        AnimatorController catController)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camObj = CreateMainCamera(new Color(0.48f, 0.78f, 0.98f));
        CameraController camController = camObj.AddComponent<CameraController>();
        CreateGlobalLight();

        // Sky background covering vertical climb across both 9:16 portrait and 16:9 landscape
        GameObject bgObj = new GameObject("background");
        bgObj.transform.position = new Vector3(0f, 8.5f, 0f);
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = bgSprite;
        bgSr.sortingOrder = -10;

        // Cloud platforms arranged bottom-to-summit (max jump height ~3.57 units, vertical steps 2.2-2.4 units)
        GameObject cloudsParent = new GameObject("Clouds");
        (Vector2 pos, float scaleX)[] cloudLayout =
        {
            (new Vector2( 0.0f, -3.2f), 1.55f), // Start cloud
            (new Vector2( 1.4f, -1.0f), 1.00f),
            (new Vector2(-1.1f,  1.3f), 1.00f),
            (new Vector2( 1.2f,  3.6f), 1.00f),
            (new Vector2(-1.2f,  5.9f), 1.00f),
            (new Vector2( 0.7f,  8.2f), 1.00f),
            (new Vector2(-1.4f, 10.5f), 1.00f),
            (new Vector2( 1.0f, 12.9f), 1.00f),
            (new Vector2(-1.1f, 15.2f), 1.00f),
            (new Vector2( 0.2f, 17.5f), 1.45f)  // Summit cloud
        };

        for (int i = 0; i < cloudLayout.Length; i++)
        {
            GameObject cloud = (GameObject)PrefabUtility.InstantiatePrefab(cloudPrefab, scene);
            cloud.name = i == 0 ? "cloud_start" : (i == cloudLayout.Length - 1 ? "cloud_goal" : $"cloud_{i}");
            cloud.transform.SetParent(cloudsParent.transform);
            cloud.transform.position = new Vector3(cloudLayout[i].pos.x, cloudLayout[i].pos.y, 0f);
            cloud.transform.localScale = new Vector3(cloudLayout[i].scaleX, 1f, 1f);
        }

        // Goal flag on summit cloud (Trigger collider)
        GameObject flagObj = new GameObject("flag");
        flagObj.tag = "Finish";
        flagObj.transform.position = new Vector3(0.45f, 18.62f, 0f);
        SpriteRenderer flagSr = flagObj.AddComponent<SpriteRenderer>();
        flagSr.sprite = flagSprite;
        flagSr.sortingOrder = 1;

        BoxCollider2D flagCollider = flagObj.AddComponent<BoxCollider2D>();
        flagCollider.isTrigger = true;
        flagCollider.size = new Vector2(0.95f, 1.65f);
        flagCollider.offset = new Vector2(0.05f, 0.0f);

        // Player cat with Rigidbody2D (Gravity Scale = 3) + CircleCollider2D + Animator + PlayerController
        GameObject catObj = new GameObject("cat");
        catObj.tag = "Player";
        catObj.transform.position = new Vector3(0f, -2.42f, 0f);
        catObj.transform.localScale = Vector3.one;

        SpriteRenderer catSr = catObj.AddComponent<SpriteRenderer>();
        catSr.sprite = catSprite;
        catSr.sortingOrder = 2;

        Rigidbody2D catRb = catObj.AddComponent<Rigidbody2D>();
        catRb.bodyType = RigidbodyType2D.Dynamic;
        catRb.mass = 1f;
        catRb.gravityScale = 3f;
        catRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        catRb.constraints = RigidbodyConstraints2D.FreezeRotation;

        CircleCollider2D catCollider = catObj.AddComponent<CircleCollider2D>();
        catCollider.radius = 0.36f;
        catCollider.offset = new Vector2(0f, -0.10f);

        Animator catAnimator = catObj.AddComponent<Animator>();
        catAnimator.runtimeAnimatorController = catController;

        catObj.AddComponent<PlayerController>();

        // Wire CameraController.player in the Inspector
        SerializedObject camSo = new SerializedObject(camController);
        camSo.FindProperty("player").objectReferenceValue = catObj.transform;
        camSo.FindProperty("minY").floatValue = 0f;
        camSo.ApplyModifiedPropertiesWithoutUndo();

        // Subtle controls caption pinned to bottom edge
        CreateOverlayText(
            "HUDCanvas",
            "Left / Right Arrow: Move    |    Space: Jump",
            36,
            64f,
            new Color(1f, 1f, 1f, 0.92f),
            new Color(0.18f, 0.30f, 0.45f, 0.78f)
        );

        EditorSceneManager.SaveScene(scene, GameScenePath);
    }

    private static void BuildClearScene(
        Sprite bgSprite,
        Sprite cloudSprite,
        Sprite catSprite,
        Sprite flagSprite,
        Sprite clearBannerSprite)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateMainCamera(new Color(0.32f, 0.64f, 0.92f));
        CreateGlobalLight();

        // Background positioned in the bright sunlit blue band
        GameObject bgObj = new GameObject("background");
        bgObj.transform.position = new Vector3(0f, 3.5f, 0f);
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = bgSprite;
        bgSr.sortingOrder = -10;

        // Clear banner title
        if (clearBannerSprite != null)
        {
            GameObject bannerObj = new GameObject("ClearBanner");
            bannerObj.transform.position = new Vector3(0f, 2.3f, 0f);
            SpriteRenderer bannerSr = bannerObj.AddComponent<SpriteRenderer>();
            bannerSr.sprite = clearBannerSprite;
            bannerSr.sortingOrder = 3;
        }

        // Celebratory cloud podium with cat & flag
        GameObject cloudObj = new GameObject("cloud_podium");
        cloudObj.transform.position = new Vector3(0f, -1.65f, 0f);
        cloudObj.transform.localScale = new Vector3(1.75f, 1.15f, 1f);
        SpriteRenderer cloudSr = cloudObj.AddComponent<SpriteRenderer>();
        cloudSr.sprite = cloudSprite;
        cloudSr.sortingOrder = 0;

        GameObject catObj = new GameObject("cat");
        catObj.transform.position = new Vector3(-0.62f, -0.78f, 0f);
        catObj.transform.localScale = new Vector3(1.3f, 1.3f, 1f);
        SpriteRenderer catSr = catObj.AddComponent<SpriteRenderer>();
        catSr.sprite = catSprite;
        catSr.sortingOrder = 2;

        GameObject flagObj = new GameObject("flag");
        flagObj.transform.position = new Vector3(0.68f, -0.45f, 0f);
        flagObj.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
        SpriteRenderer flagSr = flagObj.AddComponent<SpriteRenderer>();
        flagSr.sprite = flagSprite;
        flagSr.sortingOrder = 1;

        // Director script handling click-anywhere restart
        GameObject directorObj = new GameObject("ClearDirector");
        directorObj.AddComponent<ClearDirector>();

        CreateOverlayText(
            "ClearCanvas",
            "Click anywhere to play again",
            48,
            260f,
            Color.white,
            new Color(0.28f, 0.18f, 0.08f, 0.9f)
        );

        EditorSceneManager.SaveScene(scene, ClearScenePath);
    }
}
