using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor utility that generates a complete Cozy Mini Garden greenhouse scene without modifying Main.unity.
/// </summary>
public static class CozyGardenSetup
{
    private const string GeneratedMatFolder = "Assets/Materials/Generated";
    private const string TargetScenePath = "Assets/Scenes/CozyGardenBase.unity";
    private const string CharacterFbxPath = "Assets/Character/character.fbx";
    private const string IdleFbxPath = "Assets/Character/Ch02_nonPBR@Idle.fbx";
    private const string WalkFbxPath = "Assets/Character/Ch02_nonPBR@Walking.fbx";
    private const string GardenerControllerPath = "Assets/Character/GardenerController.controller";
    private const string WaterClipPath = "Assets/Character/GardenerWater.anim";
    private const string WaveClipPath = "Assets/Character/GardenerWave.anim";

    // Builds the greenhouse scene from the Unity Tools menu and saves it to CozyGardenBase.unity.
    [MenuItem("Tools/Build Cozy Mini Garden Base Scene")]
    public static void BuildBaseScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsureFolder(GeneratedMatFolder);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material sillMat = GetOrCreateUrpLitMaterial("CheckerSill.mat", Color.white, 0.22f);
        Material hillMat = GetOrCreateUrpLitMaterial("BezierHill.mat", new Color(0.30f, 0.56f, 0.24f), 0.12f);
        Material soilMat = GetOrCreateUrpLitMaterial("BoxSoilBase.mat", new Color(0.32f, 0.22f, 0.14f), 0.10f);
        Material waterMat = GetOrCreateWaterMaterial("GardenStream.mat");
        Material stoneMat = GetOrCreateRealisticStoneMaterial("WetRiverStone.mat");
        Material glassMat = GetOrCreateShaderMaterial("GlassCoverFresnel.mat", "CozyGarden/GlassFresnel", "Universal Render Pipeline/Lit");
        Material frameMat = GetOrCreateUrpLitMaterial("GreenhouseFrame.mat", new Color(0.24f, 0.36f, 0.27f), 0.28f);
        Material woodMat = GetOrCreateUrpLitMaterial("WindmillWood.mat", new Color(0.54f, 0.36f, 0.22f), 0.18f);
        Material bladeMat = GetOrCreateUrpLitMaterial("WindmillBlades.mat", new Color(0.92f, 0.86f, 0.72f), 0.15f);
        Material lanternMat = GetOrCreateEmissiveMaterial("LanternBulb.mat", new Color(1f, 0.85f, 0.55f), 2.5f);
        Material fireflyCoreMat = GetOrCreateEmissiveMaterial("BezierFireflyCore.mat", new Color(1f, 0.94f, 0.40f), 4.0f);

        Material rainParticleMat = GetOrCreateParticleMaterial("RainParticle_URP.mat", new Color(0.45f, 0.78f, 1.0f, 0.85f));
        Material fireflyParticleMat = GetOrCreateParticleMaterial("FireflyParticle_URP.mat", new Color(1.0f, 0.94f, 0.38f, 0.95f));
        Material waterDropMat = GetOrCreateParticleMaterial("WaterDropParticle_URP.mat", new Color(0.25f, 0.68f, 1.0f, 0.92f));

        // 1. Windowsill table with procedural checkerboard texture (natural warm stone tones)
        GameObject windowsill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        windowsill.name = "Windowsill";
        windowsill.transform.position = new Vector3(0f, -0.3f, 0f);
        windowsill.transform.localScale = new Vector3(14f, 0.5f, 8.5f);
        windowsill.GetComponent<Renderer>().sharedMaterial = sillMat;
        ProceduralCheckerboard checker = windowsill.AddComponent<ProceduralCheckerboard>();
        checker.colorA = new Color(0.80f, 0.75f, 0.66f, 1f);
        checker.colorB = new Color(0.56f, 0.50f, 0.42f, 1f);
        checker.filterMode = FilterMode.Bilinear;
        checker.tiling = new Vector2(3f, 2f);

        // 2. Framed pitched-roof Greenhouse with outward-opening front roof lid
        GameObject gardenBox = new GameObject("GardenBox");
        gardenBox.transform.position = Vector3.zero;
        Transform lidPivot = BuildGreenhouseStructure(gardenBox.transform, glassMat, frameMat, soilMat);

        // 3. Procedural 4x4 Bezier hill mesh
        GameObject hill = new GameObject("ProceduralHill");
        hill.transform.SetParent(gardenBox.transform);
        hill.transform.position = new Vector3(0f, 0.02f, 0f);
        ProceduralHillMesh hillScript = hill.AddComponent<ProceduralHillMesh>();
        hill.GetComponent<Renderer>().sharedMaterial = hillMat;
        hillScript.BuildMesh();

        // 4. Tiny stream with scrolling UV water
        GameObject stream = GameObject.CreatePrimitive(PrimitiveType.Plane);
        stream.name = "GardenStream";
        stream.transform.SetParent(gardenBox.transform);
        stream.transform.position = new Vector3(0.2f, 0.16f, -0.95f);
        stream.transform.localScale = new Vector3(0.88f, 1f, 0.16f);
        stream.GetComponent<Renderer>().sharedMaterial = waterMat;
        stream.AddComponent<ScrollingWaterUV>();

        // 5. Hierarchical Windmill (Base -> Hub -> Blades)
        GameObject windmill = CreateWindmillHierarchy(gardenBox.transform, new Vector3(-3.1f, 0.18f, 1.05f), woodMat, bladeMat);

        // 6. Lighting rig (Directional sunlight + Point lantern + Spot light with shadows)
        CreateLightingRig(gardenBox.transform, lanternMat);

        // 7. Properly shaded URP particle systems (blue rain & warm glowing ambient fireflies)
        CreateParticleSystem("Fireflies", gardenBox.transform, new Vector3(0f, 1.6f, 0f), new Color(1f, 0.94f, 0.38f, 0.95f), 0.09f, 10f, 0.25f, fireflyParticleMat, false);
        CreateParticleSystem("Rain", gardenBox.transform, new Vector3(0f, 5.2f, 0f), new Color(0.45f, 0.78f, 1f, 0.85f), 0.06f, 55f, 6.2f, rainParticleMat, true);

        // 8. Glowing Firefly flying along a curved cubic Bezier path
        CreateBezierFirefly(gardenBox.transform, fireflyCoreMat, fireflyParticleMat);

        // 9. Colorful flowers with PlantCare components for the Gardener to tend
        CreateFlowers(gardenBox.transform);

        // 10. Static, sculpted realistic river stones
        CreateStaticRealisticStones(gardenBox.transform, stoneMat);

        // 11. Keyboard-controlled Gardener character with Animator Controller, watering can & blue droplet particles
        bool usedHumanoid = CreateGardener(gardenBox.transform, waterDropMat);

        // 12. Camera with GardenCameraController
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.76f, 0.86f, 0.94f);
        camObj.AddComponent<AudioListener>();
        GardenCameraController camCtrl = camObj.AddComponent<GardenCameraController>();
        camCtrl.target = gardenBox.transform;
        camCtrl.distance = 11.0f;
        camObj.transform.position = new Vector3(5.2f, 5.4f, -8.8f);
        camObj.transform.LookAt(gardenBox.transform.position + Vector3.up * 1.1f);

        // 13. UI Canvas + EventSystem wired to GardenUIManager (lidOpenAngle = +70 opens UP & OUTWARD)
        CreateGardenUI(camCtrl, lidPivot);

        EditorSceneManager.SaveScene(scene, TargetScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeGameObject = windmill;
        Debug.Log($"[CozyGardenSetup] Built greenhouse scene at {TargetScenePath}. Gardener rig: {(usedHumanoid ? "Existing Humanoid (character.fbx)" : "Primitive Placeholder")}.");
    }

    // Constructs a framed miniature greenhouse with a pitched roof and outward-opening hinged front glass lid.
    private static Transform BuildGreenhouseStructure(Transform parent, Material glassMat, Material frameMat, Material soilMat)
    {
        float halfW = 5.05f;
        float halfD = 2.55f;
        float eaveY = 2.65f;
        float ridgeY = 4.10f;
        float roofRise = ridgeY - eaveY;
        float slopeLen = Mathf.Sqrt(halfD * halfD + roofRise * roofRise);
        float slopeAngleDeg = Mathf.Atan2(roofRise, halfD) * Mathf.Rad2Deg;

        // Soil floor
        GameObject floorBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floorBase.name = "BoxFloor";
        floorBase.transform.SetParent(parent);
        floorBase.transform.position = new Vector3(0f, -0.02f, 0f);
        floorBase.transform.localScale = new Vector3(10.15f, 0.08f, 5.15f);
        floorBase.GetComponent<Renderer>().sharedMaterial = soilMat;

        // Glass walls (no colliders on walls so mouse raycasts reach stones/plants inside cleanly)
        CreateGlassPanel("Wall_Front", parent, new Vector3(0f, eaveY * 0.5f, -halfD), new Vector3(halfW * 2f, eaveY, 0.05f), Quaternion.identity, glassMat);
        CreateGlassPanel("Wall_Back", parent, new Vector3(0f, eaveY * 0.5f, halfD), new Vector3(halfW * 2f, eaveY, 0.05f), Quaternion.identity, glassMat);
        CreateGlassPanel("Wall_Left", parent, new Vector3(-halfW, eaveY * 0.5f, 0f), new Vector3(0.05f, eaveY, halfD * 2f), Quaternion.identity, glassMat);
        CreateGlassPanel("Wall_Right", parent, new Vector3(halfW, eaveY * 0.5f, 0f), new Vector3(0.05f, eaveY, halfD * 2f), Quaternion.identity, glassMat);

        // Wooden/green frame root
        GameObject frameRoot = new GameObject("GreenhouseFrame");
        frameRoot.transform.SetParent(parent);

        float postT = 0.14f;
        // Corner posts
        CreateFrameBar("Post_FL", frameRoot.transform, new Vector3(-halfW, eaveY * 0.5f, -halfD), new Vector3(postT, eaveY, postT), Quaternion.identity, frameMat);
        CreateFrameBar("Post_FR", frameRoot.transform, new Vector3(halfW, eaveY * 0.5f, -halfD), new Vector3(postT, eaveY, postT), Quaternion.identity, frameMat);
        CreateFrameBar("Post_BL", frameRoot.transform, new Vector3(-halfW, eaveY * 0.5f, halfD), new Vector3(postT, eaveY, postT), Quaternion.identity, frameMat);
        CreateFrameBar("Post_BR", frameRoot.transform, new Vector3(halfW, eaveY * 0.5f, halfD), new Vector3(postT, eaveY, postT), Quaternion.identity, frameMat);

        // Bottom base sill rails
        CreateFrameBar("Base_Front", frameRoot.transform, new Vector3(0f, 0.08f, -halfD), new Vector3(halfW * 2f + postT, 0.16f, 0.18f), Quaternion.identity, frameMat);
        CreateFrameBar("Base_Back", frameRoot.transform, new Vector3(0f, 0.08f, halfD), new Vector3(halfW * 2f + postT, 0.16f, 0.18f), Quaternion.identity, frameMat);
        CreateFrameBar("Base_Left", frameRoot.transform, new Vector3(-halfW, 0.08f, 0f), new Vector3(0.18f, 0.16f, halfD * 2f + postT), Quaternion.identity, frameMat);
        CreateFrameBar("Base_Right", frameRoot.transform, new Vector3(halfW, 0.08f, 0f), new Vector3(0.18f, 0.16f, halfD * 2f + postT), Quaternion.identity, frameMat);

        // Top eave beams
        CreateFrameBar("Eave_Front", frameRoot.transform, new Vector3(0f, eaveY, -halfD), new Vector3(halfW * 2f + postT, postT, postT), Quaternion.identity, frameMat);
        CreateFrameBar("Eave_Back", frameRoot.transform, new Vector3(0f, eaveY, halfD), new Vector3(halfW * 2f + postT, postT, postT), Quaternion.identity, frameMat);
        CreateFrameBar("Eave_Left", frameRoot.transform, new Vector3(-halfW, eaveY, 0f), new Vector3(postT, postT, halfD * 2f + postT), Quaternion.identity, frameMat);
        CreateFrameBar("Eave_Right", frameRoot.transform, new Vector3(halfW, eaveY, 0f), new Vector3(postT, postT, halfD * 2f + postT), Quaternion.identity, frameMat);

        // Ridge beam across the top peak
        CreateFrameBar("RidgeBeam", frameRoot.transform, new Vector3(0f, ridgeY, 0f), new Vector3(halfW * 2f + postT, 0.16f, 0.16f), Quaternion.identity, frameMat);

        // Vertical wall mullions (window panes look)
        float[] frontMullions = { -2.5f, 0f, 2.5f };
        for (int i = 0; i < frontMullions.Length; i++)
        {
            CreateFrameBar($"Mullion_F_{i}", frameRoot.transform, new Vector3(frontMullions[i], eaveY * 0.5f, -halfD), new Vector3(0.08f, eaveY, 0.08f), Quaternion.identity, frameMat);
            CreateFrameBar($"Mullion_B_{i}", frameRoot.transform, new Vector3(frontMullions[i], eaveY * 0.5f, halfD), new Vector3(0.08f, eaveY, 0.08f), Quaternion.identity, frameMat);
        }

        // Mid-height horizontal window rail on sides
        CreateFrameBar("Rail_Left", frameRoot.transform, new Vector3(-halfW, 1.35f, 0f), new Vector3(0.08f, 0.08f, halfD * 2f), Quaternion.identity, frameMat);
        CreateFrameBar("Rail_Right", frameRoot.transform, new Vector3(halfW, 1.35f, 0f), new Vector3(0.08f, 0.08f, halfD * 2f), Quaternion.identity, frameMat);

        // Side gable rafters + ridge king posts
        foreach (float x in new[] { -halfW, -2.5f, 0f, 2.5f, halfW })
        {
            float rafterThick = Mathf.Approximately(Mathf.Abs(x), halfW) ? 0.12f : 0.07f;
            CreateFrameBar($"Rafter_Back_{x}", frameRoot.transform, new Vector3(x, (eaveY + ridgeY) * 0.5f, halfD * 0.5f), new Vector3(rafterThick, 0.09f, slopeLen), Quaternion.Euler(slopeAngleDeg, 0f, 0f), frameMat);
            if (Mathf.Approximately(Mathf.Abs(x), halfW))
            {
                CreateFrameBar($"Rafter_Front_{x}", frameRoot.transform, new Vector3(x, (eaveY + ridgeY) * 0.5f, -halfD * 0.5f), new Vector3(rafterThick, 0.09f, slopeLen), Quaternion.Euler(-slopeAngleDeg, 0f, 0f), frameMat);
                CreateFrameBar($"KingPost_{x}", frameRoot.transform, new Vector3(x, (eaveY + ridgeY) * 0.5f, 0f), new Vector3(0.10f, roofRise, 0.10f), Quaternion.identity, frameMat);
            }
        }

        // Back sloped roof glass panel (fixed)
        CreateGlassPanel("Roof_Back_Glass", parent, new Vector3(0f, (eaveY + ridgeY) * 0.5f, halfD * 0.5f), new Vector3(halfW * 2f, 0.05f, slopeLen), Quaternion.Euler(slopeAngleDeg, 0f, 0f), glassMat);

        // Front sloped roof glass panel hinged at the ridge (rotates +70 deg around +X to open UP & OUTWARD)
        GameObject lidPivot = new GameObject("GlassLidPivot");
        lidPivot.transform.SetParent(parent);
        lidPivot.transform.position = new Vector3(0f, ridgeY, 0f);
        lidPivot.transform.localRotation = Quaternion.identity;

        GameObject frontGlass = CreateGlassPanel("GlassLid", lidPivot.transform, new Vector3(0f, -roofRise * 0.5f, -halfD * 0.5f), new Vector3(halfW * 2f, 0.05f, slopeLen), Quaternion.Euler(-slopeAngleDeg, 0f, 0f), glassMat);
        frontGlass.transform.localPosition = new Vector3(0f, -roofRise * 0.5f, -halfD * 0.5f);
        frontGlass.transform.localRotation = Quaternion.Euler(-slopeAngleDeg, 0f, 0f);

        // Trim bar along bottom edge of the opening lid so it's clearly visible when opening
        GameObject lidHandle = CreateFrameBar("LidEdgeTrim", lidPivot.transform, Vector3.zero, new Vector3(halfW * 2f, 0.10f, 0.10f), Quaternion.identity, frameMat);
        lidHandle.transform.localPosition = new Vector3(0f, -roofRise, -halfD);

        return lidPivot.transform;
    }

    // Creates a glass panel without a blocking collider so interior interactions work seamlessly.
    private static GameObject CreateGlassPanel(string name, Transform parent, Vector3 position, Vector3 scale, Quaternion rotation, Material mat)
    {
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = name;
        panel.transform.SetParent(parent);
        panel.transform.position = position;
        panel.transform.rotation = rotation;
        panel.transform.localScale = scale;
        panel.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(panel.GetComponent<Collider>());
        return panel;
    }

    // Creates a wooden/metal greenhouse frame strut without blocking raycasts.
    private static GameObject CreateFrameBar(string name, Transform parent, Vector3 position, Vector3 scale, Quaternion rotation, Material mat)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = name;
        bar.transform.SetParent(parent);
        bar.transform.position = position;
        bar.transform.rotation = rotation;
        bar.transform.localScale = scale;
        bar.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(bar.GetComponent<Collider>());
        return bar;
    }

    // Ensures a project asset folder exists before saving generated assets into it.
    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath))
            return;

        string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
        string folderName = Path.GetFileName(assetPath);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, folderName);
    }

    // Creates or loads a standard URP Lit material with a base color and smoothness.
    private static Material GetOrCreateUrpLitMaterial(string fileName, Color color, float smoothness)
    {
        string path = $"{GeneratedMatFolder}/{fileName}";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // Creates or loads a transparent URP Particles/Unlit material so particles never render pink.
    private static Material GetOrCreateParticleMaterial(string fileName, Color color)
    {
        string path = $"{GeneratedMatFolder}/{fileName}";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            if (existing.HasProperty("_BaseColor")) existing.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        string dotPath = $"{GeneratedMatFolder}/SoftParticleDot.png";
        Texture2D dotTex = AssetDatabase.LoadAssetAtPath<Texture2D>(dotPath);
        if (dotTex == null)
        {
            int size = 64;
            dotTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - (size - 1) * 0.5f) / (size * 0.5f);
                    float dy = (y - (size - 1) * 0.5f) / (size * 0.5f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha;
                    dotTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            dotTex.Apply();
            File.WriteAllBytes(dotPath, dotTex.EncodeToPNG());
            AssetDatabase.ImportAsset(dotPath);
            dotTex = AssetDatabase.LoadAssetAtPath<Texture2D>(dotPath);
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");

        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", dotTex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);     // Alpha blend
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // Creates or loads a scrolling water material with a simple procedural ripple texture.
    private static Material GetOrCreateWaterMaterial(string fileName)
    {
        string path = $"{GeneratedMatFolder}/{fileName}";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        string texPath = $"{GeneratedMatFolder}/StreamPattern.png";
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float wave = Mathf.Sin(x * 0.25f) * 0.5f + Mathf.Cos(y * 0.35f) * 0.5f;
                    float foam = Mathf.SmoothStep(0.3f, 0.9f, wave * 0.5f + 0.5f);
                    Color c = Color.Lerp(new Color(0.18f, 0.56f, 0.78f, 1f), new Color(0.62f, 0.88f, 0.98f, 1f), foam);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // Creates or loads a material using a custom shader name with a safe fallback shader.
    private static Material GetOrCreateShaderMaterial(string fileName, string shaderName, string fallbackShader)
    {
        string path = $"{GeneratedMatFolder}/{fileName}";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find(shaderName);
        if (shader == null)
            shader = Shader.Find(fallbackShader);

        Material mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // Creates or loads an emissive URP Lit material for glowing lantern/firefly bulbs.
    private static Material GetOrCreateEmissiveMaterial(string fileName, Color color, float intensity)
    {
        string path = $"{GeneratedMatFolder}/{fileName}";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * intensity);
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // Builds the Base -> Hub -> Blades windmill hierarchy and attaches WindmillSpinner.
    private static GameObject CreateWindmillHierarchy(Transform parent, Vector3 position, Material woodMat, Material bladeMat)
    {
        GameObject windmill = new GameObject("Windmill");
        windmill.transform.SetParent(parent);
        windmill.transform.position = position;

        GameObject baseObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseObj.name = "Base";
        baseObj.transform.SetParent(windmill.transform);
        baseObj.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        baseObj.transform.localScale = new Vector3(0.72f, 0.85f, 0.72f);
        baseObj.GetComponent<Renderer>().sharedMaterial = woodMat;

        GameObject hub = new GameObject("Hub");
        hub.transform.SetParent(baseObj.transform);
        hub.transform.localPosition = new Vector3(0f, 0.72f, -0.58f);

        GameObject hubCap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hubCap.name = "HubCap";
        hubCap.transform.SetParent(hub.transform);
        hubCap.transform.localPosition = Vector3.zero;
        hubCap.transform.localScale = Vector3.one * 0.35f;
        hubCap.GetComponent<Renderer>().sharedMaterial = woodMat;

        GameObject blades = new GameObject("Blades");
        blades.transform.SetParent(hub.transform);
        blades.transform.localPosition = Vector3.zero;

        for (int i = 0; i < 4; i++)
        {
            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = $"Blade_{i + 1}";
            blade.transform.SetParent(blades.transform);
            blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
            blade.transform.localPosition = blade.transform.localRotation * new Vector3(0f, 0.68f, 0f);
            blade.transform.localScale = new Vector3(0.22f, 1.05f, 0.05f);
            blade.GetComponent<Renderer>().sharedMaterial = bladeMat;
        }

        WindmillSpinner spinner = windmill.AddComponent<WindmillSpinner>();
        spinner.hub = hub.transform;
        spinner.blades = blades.transform;
        spinner.degreesPerSecond = 90f;

        return windmill;
    }

    // Creates Directional sunlight, Point lantern light, and shadow-casting Spot light.
    private static void CreateLightingRig(Transform gardenParent, Material lanternMat)
    {
        GameObject lightsRoot = new GameObject("Lights");

        GameObject dirLightObj = new GameObject("Directional Light (Sun)");
        dirLightObj.transform.SetParent(lightsRoot.transform);
        dirLightObj.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        Light dirLight = dirLightObj.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = new Color(1f, 0.96f, 0.88f);
        dirLight.intensity = 1.25f;
        dirLight.shadows = LightShadows.Soft;

        GameObject lanternPost = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lanternPost.name = "Lantern";
        lanternPost.transform.SetParent(gardenParent);
        lanternPost.transform.position = new Vector3(3.1f, 1.05f, 1.25f);
        lanternPost.transform.localScale = Vector3.one * 0.28f;
        lanternPost.GetComponent<Renderer>().sharedMaterial = lanternMat;

        GameObject pointLightObj = new GameObject("Point Light (Lantern)");
        pointLightObj.transform.SetParent(lanternPost.transform);
        pointLightObj.transform.localPosition = Vector3.zero;
        Light pointLight = pointLightObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = new Color(1f, 0.78f, 0.42f);
        pointLight.intensity = 3.2f;
        pointLight.range = 6.5f;

        GameObject spotLightObj = new GameObject("Spot Light (Garden)");
        spotLightObj.transform.SetParent(lightsRoot.transform);
        spotLightObj.transform.position = new Vector3(0f, 6.8f, -2.5f);
        spotLightObj.transform.LookAt(gardenParent.position + Vector3.up * 0.6f);
        Light spotLight = spotLightObj.AddComponent<Light>();
        spotLight.type = LightType.Spot;
        spotLight.color = new Color(1f, 0.95f, 0.82f);
        spotLight.intensity = 20f;
        spotLight.range = 15f;
        spotLight.spotAngle = 60f;
        spotLight.shadows = LightShadows.Soft;
    }

    // Creates a particle system with an explicit URP particle material so it never renders magenta.
    private static void CreateParticleSystem(string name, Transform parent, Vector3 pos, Color color, float size, float rate, float speed, Material mat, bool isRain)
    {
        GameObject psObj = new GameObject(name);
        psObj.transform.SetParent(parent);
        psObj.transform.position = pos;

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        ParticleSystemRenderer psRend = psObj.GetComponent<ParticleSystemRenderer>();
        psRend.sharedMaterial = mat;
        psRend.renderMode = isRain ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
        if (isRain) psRend.lengthScale = 3.5f;

        var main = ps.main;
        main.startColor = color;
        main.startSize = size;
        main.startSpeed = speed;
        main.startLifetime = isRain ? 0.95f : 3.5f;
        main.maxParticles = isRain ? 220 : 30;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = isRain ? new Vector3(11.0f, 0.1f, 6.0f) : new Vector3(8.5f, 1.8f, 4.0f);

        if (isRain)
            psObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    // Creates a realistic miniature glowing firefly with head, thorax, pulsing tail, antennae, and fluttering wings along a Bezier curve.
    private static void CreateBezierFirefly(Transform parent, Material coreMat, Material glowParticleMat)
    {
        GameObject pathRoot = new GameObject("BezierFireflyPath");
        pathRoot.transform.SetParent(parent);

        Transform p0 = CreateControlPoint("P0", pathRoot.transform, new Vector3(-3.4f, 1.5f, -1.2f));
        Transform p1 = CreateControlPoint("P1", pathRoot.transform, new Vector3(-1.2f, 2.5f, 1.8f));
        Transform p2 = CreateControlPoint("P2", pathRoot.transform, new Vector3(2.2f, 2.2f, -1.6f));
        Transform p3 = CreateControlPoint("P3", pathRoot.transform, new Vector3(3.4f, 1.4f, 0.9f));

        Material bodyMat = GetOrCreateUrpLitMaterial("FireflyBody.mat", new Color(0.14f, 0.10f, 0.07f), 0.35f);
        Material wingMat = GetOrCreateShaderMaterial("FireflyWing.mat", "CozyGarden/GlassFresnel", "Universal Render Pipeline/Lit");
        if (wingMat.HasProperty("_BaseColor")) wingMat.SetColor("_BaseColor", new Color(0.95f, 0.98f, 0.85f, 0.38f));
        if (wingMat.HasProperty("_RimColor")) wingMat.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.65f, 0.85f));
        EditorUtility.SetDirty(wingMat);

        GameObject firefly = new GameObject("BezierFirefly");
        firefly.transform.SetParent(pathRoot.transform);
        firefly.transform.position = p0.position;

        // Thorax (center dark body)
        GameObject thorax = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        thorax.name = "Thorax";
        thorax.transform.SetParent(firefly.transform, false);
        thorax.transform.localPosition = Vector3.zero;
        thorax.transform.localScale = new Vector3(0.11f, 0.09f, 0.14f);
        thorax.GetComponent<Renderer>().sharedMaterial = bodyMat;
        Object.DestroyImmediate(thorax.GetComponent<Collider>());

        // Head
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(firefly.transform, false);
        head.transform.localPosition = new Vector3(0f, 0.01f, 0.09f);
        head.transform.localScale = new Vector3(0.08f, 0.075f, 0.08f);
        head.GetComponent<Renderer>().sharedMaterial = bodyMat;
        Object.DestroyImmediate(head.GetComponent<Collider>());

        // Tiny glowing yellow-green abdomen (tail)
        GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        tail.name = "GlowingTail";
        tail.transform.SetParent(firefly.transform, false);
        tail.transform.localPosition = new Vector3(0f, -0.01f, -0.12f);
        tail.transform.localScale = new Vector3(0.10f, 0.09f, 0.16f);
        tail.GetComponent<Renderer>().sharedMaterial = coreMat;
        Object.DestroyImmediate(tail.GetComponent<Collider>());

        // Two tiny antennae
        for (int a = 0; a < 2; a++)
        {
            float side = a == 0 ? -1f : 1f;
            GameObject antenna = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            antenna.name = $"Antenna_{a + 1}";
            antenna.transform.SetParent(head.transform, false);
            antenna.transform.localPosition = new Vector3(side * 0.25f, 0.35f, 0.45f);
            antenna.transform.localRotation = Quaternion.Euler(55f, side * 18f, 0f);
            antenna.transform.localScale = new Vector3(0.08f, 0.50f, 0.08f);
            antenna.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.DestroyImmediate(antenna.GetComponent<Collider>());
        }

        // Translucent fluttering wings
        GameObject leftWingPivot = new GameObject("LeftWingPivot");
        leftWingPivot.transform.SetParent(firefly.transform, false);
        leftWingPivot.transform.localPosition = new Vector3(-0.04f, 0.04f, 0.01f);
        GameObject leftWing = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leftWing.name = "LeftWing";
        leftWing.transform.SetParent(leftWingPivot.transform, false);
        leftWing.transform.localPosition = new Vector3(-0.14f, 0.01f, -0.05f);
        leftWing.transform.localRotation = Quaternion.Euler(8f, 22f, 8f);
        leftWing.transform.localScale = new Vector3(0.28f, 0.012f, 0.11f);
        leftWing.GetComponent<Renderer>().sharedMaterial = wingMat;
        Object.DestroyImmediate(leftWing.GetComponent<Collider>());

        GameObject rightWingPivot = new GameObject("RightWingPivot");
        rightWingPivot.transform.SetParent(firefly.transform, false);
        rightWingPivot.transform.localPosition = new Vector3(0.04f, 0.04f, 0.01f);
        GameObject rightWing = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rightWing.name = "RightWing";
        rightWing.transform.SetParent(rightWingPivot.transform, false);
        rightWing.transform.localPosition = new Vector3(0.14f, 0.01f, -0.05f);
        rightWing.transform.localRotation = Quaternion.Euler(8f, -22f, -8f);
        rightWing.transform.localScale = new Vector3(0.28f, 0.012f, 0.11f);
        rightWing.GetComponent<Renderer>().sharedMaterial = wingMat;
        Object.DestroyImmediate(rightWing.GetComponent<Collider>());

        // Warm soft glow light on the tail
        GameObject lightObj = new GameObject("FireflyGlowLight");
        lightObj.transform.SetParent(tail.transform, false);
        lightObj.transform.localPosition = Vector3.zero;
        Light glow = lightObj.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.94f, 0.35f);
        glow.intensity = 1.6f;
        glow.range = 3.0f;

        FireflyWingFlap wingFlap = firefly.AddComponent<FireflyWingFlap>();
        wingFlap.leftWing = leftWingPivot.transform;
        wingFlap.rightWing = rightWingPivot.transform;
        wingFlap.glowLight = glow;

        // Subtle warm sparkle trail
        GameObject trailObj = new GameObject("FireflySparkles");
        trailObj.transform.SetParent(tail.transform, false);
        trailObj.transform.localPosition = Vector3.zero;
        ParticleSystem trail = trailObj.AddComponent<ParticleSystem>();
        trailObj.GetComponent<ParticleSystemRenderer>().sharedMaterial = glowParticleMat;
        var main = trail.main;
        main.startColor = new Color(1f, 0.95f, 0.45f, 0.85f);
        main.startSize = 0.055f;
        main.startLifetime = 0.65f;
        main.startSpeed = 0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = trail.emission;
        emission.rateOverTime = 10f;

        FireflyPath path = firefly.AddComponent<FireflyPath>();
        path.p0 = p0;
        path.p1 = p1;
        path.p2 = p2;
        path.p3 = p3;
        path.duration = 7.5f;
        path.turnSpeed = 6f;
    }

    // Creates a named Transform control point for the Bezier firefly curve.
    private static Transform CreateControlPoint(string name, Transform parent, Vector3 pos)
    {
        GameObject cp = new GameObject(name);
        cp.transform.SetParent(parent);
        cp.transform.position = pos;
        return cp.transform;
    }

    // Spawns colorful flowers with PlantCare components around the greenhouse floor.
    private static void CreateFlowers(Transform parent)
    {
        GameObject flowersRoot = new GameObject("Flowers");
        flowersRoot.transform.SetParent(parent);

        Material stemMat = GetOrCreateUrpLitMaterial("FlowerStem.mat", new Color(0.22f, 0.52f, 0.20f), 0.15f);
        Material centerMat = GetOrCreateUrpLitMaterial("FlowerCenter.mat", new Color(1f, 0.82f, 0.20f), 0.25f);

        Vector3[] positions =
        {
            new Vector3(-2.1f, 0.28f, -0.4f),
            new Vector3(-1.3f, 0.36f, 0.9f),
            new Vector3(0.1f, 0.34f, 1.15f),
            new Vector3(1.5f, 0.36f, 0.85f),
            new Vector3(2.4f, 0.26f, -0.35f),
            new Vector3(-0.7f, 0.26f, -1.55f)
        };

        Color[] petalColors =
        {
            new Color(0.95f, 0.42f, 0.62f), // Pink
            new Color(0.72f, 0.48f, 0.96f), // Lavender
            new Color(1.00f, 0.78f, 0.22f), // Buttercup
            new Color(0.98f, 0.50f, 0.35f), // Coral
            new Color(0.45f, 0.72f, 0.98f), // Sky blue
            new Color(1.00f, 0.64f, 0.76f)  // Peach
        };

        float[] startingMoisture = { 0.25f, 0.62f, 0.40f, 0.75f, 0.32f, 0.80f };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject flower = new GameObject($"Flower_{i + 1}");
            flower.transform.SetParent(flowersRoot.transform);
            flower.transform.position = positions[i];

            GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = "Stem";
            stem.transform.SetParent(flower.transform);
            stem.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            stem.transform.localScale = new Vector3(0.045f, 0.28f, 0.045f);
            stem.GetComponent<Renderer>().sharedMaterial = stemMat;
            Object.DestroyImmediate(stem.GetComponent<Collider>());

            // Add two small green leaves on the stem for a fuller, natural look
            for (int l = 0; l < 2; l++)
            {
                GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                leaf.name = $"Leaf_{l + 1}";
                leaf.transform.SetParent(flower.transform);
                float side = (l == 0) ? -1f : 1f;
                leaf.transform.localPosition = new Vector3(side * 0.11f, 0.20f + l * 0.08f, 0f);
                leaf.transform.localRotation = Quaternion.Euler(0f, 0f, side * -38f);
                leaf.transform.localScale = new Vector3(0.18f, 0.03f, 0.08f);
                leaf.GetComponent<Renderer>().sharedMaterial = stemMat;
                Object.DestroyImmediate(leaf.GetComponent<Collider>());
            }

            GameObject petals = new GameObject("Petals");
            petals.transform.SetParent(flower.transform);
            petals.transform.localPosition = new Vector3(0f, 0.58f, 0f);

            Material petalMat = GetOrCreateUrpLitMaterial($"FlowerPetal_{i + 1}.mat", petalColors[i], 0.25f);
            Renderer firstPetalRend = null;
            for (int p = 0; p < 6; p++)
            {
                float angle = p * 60f * Mathf.Deg2Rad;
                GameObject petal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                petal.name = $"Petal_{p + 1}";
                petal.transform.SetParent(petals.transform);
                petal.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.15f, 0f, Mathf.Sin(angle) * 0.15f);
                petal.transform.localRotation = Quaternion.Euler(0f, -p * 60f, 12f);
                petal.transform.localScale = new Vector3(0.17f, 0.06f, 0.12f);
                Renderer r = petal.GetComponent<Renderer>();
                r.sharedMaterial = petalMat;
                if (firstPetalRend == null) firstPetalRend = r;
                Object.DestroyImmediate(petal.GetComponent<Collider>());
            }

            GameObject center = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            center.name = "Center";
            center.transform.SetParent(petals.transform);
            center.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            center.transform.localScale = Vector3.one * 0.14f;
            center.GetComponent<Renderer>().sharedMaterial = centerMat;
            Object.DestroyImmediate(center.GetComponent<Collider>());

            PlantCare care = flower.AddComponent<PlantCare>();
            care.moisture = startingMoisture[i];
            care.healthyPetalColor = petalColors[i];
            care.petalRenderer = firstPetalRend;
        }
    }

    // Creates or loads a realistic speckled river stone material using our custom Blinn-Phong shader.
    private static Material GetOrCreateRealisticStoneMaterial(string fileName)
    {
        string path = $"{GeneratedMatFolder}/{fileName}";
        string texPath = $"{GeneratedMatFolder}/RiverStoneAlbedo.png";

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            int size = 256;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float baseNoise = Mathf.PerlinNoise(u * 6f + 1.3f, v * 6f + 4.7f);
                    float fineNoise = Mathf.PerlinNoise(u * 26f + 12.1f, v * 26f + 3.4f);
                    float speck = Mathf.PerlinNoise(u * 64f, v * 64f);

                    float tone = Mathf.Lerp(0.32f, 0.62f, baseNoise * 0.65f + fineNoise * 0.35f);
                    if (speck > 0.78f) tone *= 0.68f;
                    else if (speck < 0.20f) tone *= 1.16f;

                    // Subtle warm-grey / slate river rock color variation
                    Color c = new Color(tone * 0.96f, tone * 0.98f, tone * 1.00f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("CozyGarden/WetRiverStone_BlinnPhong");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.86f, 0.85f, 0.82f, 1f));
        if (mat.HasProperty("_Shininess")) mat.SetFloat("_Shininess", 72f);
        if (mat.HasProperty("_Wetness")) mat.SetFloat("_Wetness", 0.95f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Spawns static, sculpted organic river stones with natural color variations and no Rigidbodies.
    private static void CreateStaticRealisticStones(Transform parent, Material stoneMat)
    {
        GameObject stonesRoot = new GameObject("RiverStones");
        stonesRoot.transform.SetParent(parent);

        Vector3[] positions =
        {
            new Vector3(-1.45f, 0.16f, -0.58f),
            new Vector3(-0.35f, 0.13f, -1.28f),
            new Vector3(1.15f, 0.17f, -0.28f),
            new Vector3(2.05f, 0.15f, -1.15f),
            new Vector3(0.58f, 0.18f, 0.62f),
            new Vector3(-0.85f, 0.14f, -0.82f),
            new Vector3(1.65f, 0.13f, -0.78f),
            new Vector3(-2.65f, 0.16f, -1.30f)
        };

        Vector3[] scales =
        {
            new Vector3(0.54f, 0.24f, 0.42f),
            new Vector3(0.40f, 0.20f, 0.34f),
            new Vector3(0.62f, 0.28f, 0.46f),
            new Vector3(0.48f, 0.22f, 0.38f),
            new Vector3(0.56f, 0.25f, 0.40f),
            new Vector3(0.32f, 0.16f, 0.26f),
            new Vector3(0.36f, 0.18f, 0.30f),
            new Vector3(0.58f, 0.24f, 0.44f)
        };

        Color[] stoneTints =
        {
            new Color(0.76f, 0.75f, 0.72f),
            new Color(0.62f, 0.64f, 0.66f),
            new Color(0.72f, 0.68f, 0.62f),
            new Color(0.58f, 0.60f, 0.56f),
            new Color(0.68f, 0.70f, 0.72f),
            new Color(0.80f, 0.78f, 0.73f),
            new Color(0.60f, 0.58f, 0.55f),
            new Color(0.66f, 0.69f, 0.64f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject stone = new GameObject($"RiverStone_{i + 1}");
            stone.transform.SetParent(stonesRoot.transform);
            stone.transform.position = positions[i];
            stone.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
            stone.transform.localScale = scales[i];
            stone.isStatic = true;

            Mesh mesh = CreateSculptedStoneMesh(i + 1);
            MeshFilter mf = stone.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = stone.AddComponent<MeshRenderer>();
            Material variant = new Material(stoneMat) { name = $"RiverStoneVariant_{i + 1}" };
            if (variant.HasProperty("_BaseColor"))
                variant.SetColor("_BaseColor", stoneTints[i % stoneTints.Length]);
            string varPath = $"{GeneratedMatFolder}/RiverStoneVariant_{i + 1}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(varPath) != null)
                AssetDatabase.DeleteAsset(varPath);
            AssetDatabase.CreateAsset(variant, varPath);
            mr.sharedMaterial = variant;

            MeshCollider col = stone.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
        }
    }

    // Procedurally generates a realistic, organically bumpy river stone mesh with a flat resting bottom.
    private static Mesh CreateSculptedStoneMesh(int seed)
    {
        string meshPath = $"{GeneratedMatFolder}/SculptedStone_{seed}.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existing != null) return existing;

        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh source = temp.GetComponent<MeshFilter>().sharedMesh;
        Mesh mesh = Object.Instantiate(source);
        mesh.name = $"SculptedStone_{seed}";
        Object.DestroyImmediate(temp);

        Vector3[] verts = mesh.vertices;
        float ox = seed * 3.17f;
        float oy = seed * 5.71f;
        float oz = seed * 2.43f;

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];
            float n1 = Mathf.PerlinNoise(v.x * 1.8f + ox, v.z * 1.8f + oz);
            float n2 = Mathf.PerlinNoise(v.y * 2.4f + oy, v.x * 2.4f + ox);
            float disp = 0.78f + (n1 * 0.6f + n2 * 0.4f) * 0.44f;
            v *= disp;

            // Flatten the bottom slightly so the stone rests naturally in the soil.
            if (v.y < -0.22f)
                v.y = Mathf.Lerp(v.y, -0.24f, 0.75f);

            verts[i] = v;
        }

        mesh.vertices = verts;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, meshPath);
        return mesh;
    }

    // Spawns the Gardener character (existing Mixamo humanoid if found, otherwise primitive fallback) with AI and watering can.
    private static bool CreateGardener(Transform parent, Material waterDropMat)
    {
        GameObject charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFbxPath);
        GameObject gardener;
        Transform handMount;
        Transform rightArmFallback = null;
        bool usedHumanoid = false;

        if (charPrefab != null)
        {
            gardener = (GameObject)PrefabUtility.InstantiatePrefab(charPrefab);
            gardener.name = "Gardener";
            gardener.transform.SetParent(parent);
            gardener.transform.position = new Vector3(0.0f, 0.36f, -0.15f);
            gardener.transform.localScale = Vector3.one * 0.96f;
            usedHumanoid = true;

            Animator anim = gardener.GetComponent<Animator>();
            if (anim == null) anim = gardener.AddComponent<Animator>();
            anim.applyRootMotion = false;
            anim.runtimeAnimatorController = CreateOrLoadGardenerAnimator();

            // Ensure realistic imported Mixamo body/hair materials stay properly assigned
            Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Character/Ch02_body.mat");
            Material hairMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Character/Ch02_hair.mat");
            foreach (Renderer r in gardener.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLowerInvariant();
                if (rn.Contains("hair") && hairMat != null)
                    r.sharedMaterial = hairMat;
                else if (bodyMat != null && (r.sharedMaterial == null || r.sharedMaterial.name.Contains("Default")))
                    r.sharedMaterial = bodyMat;
            }

            handMount = FindChildRecursive(gardener.transform, "mixamorig:RightHand");
            if (handMount == null)
                handMount = FindChildRecursive(gardener.transform, "RightHand");
            if (handMount == null)
                handMount = gardener.transform;
        }
        else
        {
            gardener = BuildPrimitiveGardener(parent, out rightArmFallback);
            Animator anim = gardener.AddComponent<Animator>();
            anim.runtimeAnimatorController = CreateOrLoadGardenerAnimator();
            handMount = rightArmFallback != null ? rightArmFallback : gardener.transform;
        }

        // Small realistic metallic watering can + blue-droplet particle system (emits ONLY while watering)
        ParticleSystem droplets = AttachWateringCan(handMount, usedHumanoid, waterDropMat);

        GardenerPlayerController playerCtrl = gardener.AddComponent<GardenerPlayerController>();
        playerCtrl.animator = gardener.GetComponent<Animator>();
        playerCtrl.waterDroplets = droplets;
        playerCtrl.fallbackFloorHeight = 0.12f;
        playerCtrl.footOffset = 0.02f;
        playerCtrl.moveSpeed = 2.0f;
        playerCtrl.waterRange = 1.6f;
        playerCtrl.waterDuration = 2.5f;

        return usedHumanoid;
    }

    // Builds a stylized primitive Gardener placeholder if no humanoid FBX is present.
    private static GameObject BuildPrimitiveGardener(Transform parent, out Transform rightArmPivot)
    {
        GameObject root = new GameObject("Gardener");
        root.transform.SetParent(parent);
        root.transform.position = new Vector3(0.0f, 0.22f, -0.15f);

        Material shirtMat = GetOrCreateUrpLitMaterial("GardenerShirt.mat", new Color(0.28f, 0.56f, 0.34f), 0.15f);
        Material skinMat = GetOrCreateUrpLitMaterial("GardenerSkin.mat", new Color(0.95f, 0.80f, 0.66f), 0.18f);
        Material hatMat = GetOrCreateUrpLitMaterial("GardenerStrawHat.mat", new Color(0.90f, 0.78f, 0.42f), 0.12f);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(root.transform);
        body.transform.localPosition = new Vector3(0f, 0.58f, 0f);
        body.transform.localScale = new Vector3(0.42f, 0.58f, 0.36f);
        body.GetComponent<Renderer>().sharedMaterial = shirtMat;

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(root.transform);
        head.transform.localPosition = new Vector3(0f, 1.32f, 0f);
        head.transform.localScale = Vector3.one * 0.36f;
        head.GetComponent<Renderer>().sharedMaterial = skinMat;

        GameObject hatBrim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hatBrim.name = "StrawHatBrim";
        hatBrim.transform.SetParent(head.transform);
        hatBrim.transform.localPosition = new Vector3(0f, 0.36f, 0f);
        hatBrim.transform.localScale = new Vector3(1.55f, 0.08f, 1.55f);
        hatBrim.GetComponent<Renderer>().sharedMaterial = hatMat;

        GameObject hatTop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hatTop.name = "StrawHatTop";
        hatTop.transform.SetParent(head.transform);
        hatTop.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        hatTop.transform.localScale = new Vector3(0.95f, 0.30f, 0.95f);
        hatTop.GetComponent<Renderer>().sharedMaterial = hatMat;

        GameObject leftArm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        leftArm.name = "LeftArm";
        leftArm.transform.SetParent(root.transform);
        leftArm.transform.localPosition = new Vector3(-0.30f, 0.80f, 0f);
        leftArm.transform.localScale = new Vector3(0.14f, 0.32f, 0.14f);
        leftArm.GetComponent<Renderer>().sharedMaterial = shirtMat;

        GameObject rightArm = new GameObject("RightArm");
        rightArm.transform.SetParent(root.transform);
        rightArm.transform.localPosition = new Vector3(0.30f, 0.98f, 0f);

        GameObject rightArmMesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        rightArmMesh.name = "RightArmMesh";
        rightArmMesh.transform.SetParent(rightArm.transform);
        rightArmMesh.transform.localPosition = new Vector3(0f, -0.18f, 0f);
        rightArmMesh.transform.localScale = new Vector3(0.14f, 0.32f, 0.14f);
        rightArmMesh.GetComponent<Renderer>().sharedMaterial = shirtMat;

        rightArmPivot = rightArm.transform;
        return root;
    }

    // Attaches a small watering can and blue-droplet particle system to the Gardener's hand.
    private static ParticleSystem AttachWateringCan(Transform handMount, bool isHumanoid, Material waterDropMat)
    {
        Material canMat = GetOrCreateUrpLitMaterial("WateringCanMat.mat", new Color(0.20f, 0.62f, 0.58f), 0.45f);

        GameObject can = new GameObject("WateringCan");
        can.transform.SetParent(handMount, false);
        if (isHumanoid)
        {
            can.transform.localPosition = new Vector3(0.05f, 0.08f, 0.08f);
            can.transform.localRotation = Quaternion.Euler(20f, 0f, -15f);
            can.transform.localScale = Vector3.one * 0.85f;
        }
        else
        {
            can.transform.localPosition = new Vector3(0.02f, -0.34f, 0.18f);
            can.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
        }

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "CanBody";
        body.transform.SetParent(can.transform, false);
        body.transform.localScale = new Vector3(0.18f, 0.14f, 0.18f);
        body.GetComponent<Renderer>().sharedMaterial = canMat;
        Object.DestroyImmediate(body.GetComponent<Collider>());

        GameObject spout = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        spout.name = "CanSpout";
        spout.transform.SetParent(can.transform, false);
        spout.transform.localPosition = new Vector3(0f, 0.04f, 0.16f);
        spout.transform.localRotation = Quaternion.Euler(62f, 0f, 0f);
        spout.transform.localScale = new Vector3(0.045f, 0.16f, 0.045f);
        spout.GetComponent<Renderer>().sharedMaterial = canMat;
        Object.DestroyImmediate(spout.GetComponent<Collider>());

        GameObject dropObj = new GameObject("WaterDroplets");
        dropObj.transform.SetParent(can.transform, false);
        dropObj.transform.localPosition = new Vector3(0f, 0.11f, 0.30f);
        dropObj.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);

        ParticleSystem ps = dropObj.AddComponent<ParticleSystem>();
        ParticleSystemRenderer rend = dropObj.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = waterDropMat;

        var main = ps.main;
        main.startColor = new Color(0.25f, 0.72f, 1.0f, 0.95f);
        main.startSize = 0.055f;
        main.startSpeed = 1.6f;
        main.startLifetime = 0.55f;
        main.gravityModifier = 0.85f;
        main.maxParticles = 60;
        main.playOnAwake = false;

        var emission = ps.emission;
        emission.rateOverTime = 28f;
        emission.enabled = false;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 14f;
        shape.radius = 0.03f;

        return ps;
    }

    // Creates or loads GardenerController with an Idle/Walk Blend Tree (Speed) plus Water and Wave triggers.
    private static AnimatorController CreateOrLoadGardenerAnimator()
    {
        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(GardenerControllerPath);
        if (existing != null)
            AssetDatabase.DeleteAsset(GardenerControllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(GardenerControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Water", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Wave", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimationClip idleClip = LoadFirstClipFromFbx(IdleFbxPath);
        AnimationClip walkClip = LoadFirstClipFromFbx(WalkFbxPath);
        AnimationClip waterClip = CreateOrReplaceKeyframeClip(WaterClipPath, false);
        AnimationClip waveClip = CreateOrReplaceKeyframeClip(WaveClipPath, true);

        // 1D Blend Tree for Idle -> Walk driven by Speed
        AnimatorState locoState = sm.AddState("Locomotion");
        BlendTree tree = new BlendTree { name = "IdleWalkBlend", blendParameter = "Speed", blendType = BlendTreeType.Simple1D };
        AssetDatabase.AddObjectToAsset(tree, controller);
        tree.AddChild(idleClip != null ? idleClip : waterClip, 0f);
        tree.AddChild(walkClip != null ? walkClip : waterClip, 1f);
        locoState.motion = tree;
        sm.defaultState = locoState;

        // Water state
        AnimatorState waterState = sm.AddState("Water");
        waterState.motion = waterClip;
        AnimatorStateTransition toWater = sm.AddAnyStateTransition(waterState);
        toWater.hasExitTime = false;
        toWater.duration = 0.12f;
        toWater.AddCondition(AnimatorConditionMode.If, 0f, "Water");

        AnimatorStateTransition waterToLoco = waterState.AddTransition(locoState);
        waterToLoco.hasExitTime = true;
        waterToLoco.exitTime = 0.95f;
        waterToLoco.duration = 0.15f;

        // Wave state
        AnimatorState waveState = sm.AddState("Wave");
        waveState.motion = waveClip;
        AnimatorStateTransition toWave = sm.AddAnyStateTransition(waveState);
        toWave.hasExitTime = false;
        toWave.duration = 0.12f;
        toWave.AddCondition(AnimatorConditionMode.If, 0f, "Wave");

        AnimatorStateTransition waveToLoco = waveState.AddTransition(locoState);
        waveToLoco.hasExitTime = true;
        waveToLoco.exitTime = 0.95f;
        waveToLoco.duration = 0.15f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    // Creates a neutral AnimationClip for Water or Wave; actual arm posing is driven cleanly on humanoid bones in LateUpdate.
    private static AnimationClip CreateOrReplaceKeyframeClip(string assetPath, bool isWave)
    {
        AnimationClip oldClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        if (oldClip != null)
            AssetDatabase.DeleteAsset(assetPath);

        AnimationClip clip = new AnimationClip { name = isWave ? "GardenerWave" : "GardenerWater" };
        // Keep the root transform completely upright so the character never tilts or dives.
        AssetDatabase.CreateAsset(clip, assetPath);
        return clip;
    }

    // Loads the first non-preview AnimationClip inside an imported FBX file.
    private static AnimationClip LoadFirstClipFromFbx(string fbxPath)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        }
        return null;
    }

    // Recursively searches a Transform hierarchy by exact child name.
    private static Transform FindChildRecursive(Transform root, string targetName)
    {
        if (root.name == targetName) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildRecursive(root.GetChild(i), targetName);
            if (found != null) return found;
        }
        return null;
    }

    // Creates the UI Canvas, EventSystem, and persistently wired buttons for GardenUIManager.
    private static void CreateGardenUI(GardenCameraController camCtrl, Transform glassLidPivot)
    {
        GameObject eventSystemObj = new GameObject("EventSystem");
        eventSystemObj.AddComponent<EventSystem>();
        eventSystemObj.AddComponent<InputSystemUIInputModule>();

        GameObject canvasObj = new GameObject("GardenUI");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        GardenUIManager uiManager = canvasObj.AddComponent<GardenUIManager>();
        uiManager.cameraController = camCtrl;
        uiManager.glassLidPivot = glassLidPivot;
        uiManager.lidOpenAngle = 70f;
        uiManager.startMenuOpen = false;

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Button camButton = CreateUIButton(canvasObj.transform, "ToggleCameraButton", "View: Orbit (Persp)", new Vector2(120f, -35f), new Vector2(200f, 38f), defaultFont);
        UnityEventTools.AddPersistentListener(camButton.onClick, uiManager.ToggleCameraView);
        uiManager.cameraModeLabel = camButton.GetComponentInChildren<Text>();

        Button lidButton = CreateUIButton(canvasObj.transform, "ToggleLidButton", "Open Glass Lid", new Vector2(120f, -82f), new Vector2(200f, 38f), defaultFont);
        UnityEventTools.AddPersistentListener(lidButton.onClick, uiManager.ToggleGlassLid);
        uiManager.lidButtonLabel = lidButton.GetComponentInChildren<Text>();

        Button resetButton = CreateUIButton(canvasObj.transform, "ResetButton", "Reset Garden", new Vector2(120f, -129f), new Vector2(200f, 38f), defaultFont);
        UnityEventTools.AddPersistentListener(resetButton.onClick, uiManager.ResetGarden);

        GameObject startPanel = new GameObject("StartMenuPanel");
        startPanel.transform.SetParent(canvasObj.transform, false);
        Image panelImg = startPanel.AddComponent<Image>();
        panelImg.color = new Color(0.08f, 0.12f, 0.10f, 0.72f);
        RectTransform panelRect = startPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Button startButton = CreateUIButton(startPanel.transform, "StartButton", "Enter Cozy Mini Garden", Vector2.zero, new Vector2(280f, 52f), defaultFont);
        RectTransform startBtnRect = startButton.GetComponent<RectTransform>();
        startBtnRect.anchorMin = new Vector2(0.5f, 0.5f);
        startBtnRect.anchorMax = new Vector2(0.5f, 0.5f);
        startBtnRect.pivot = new Vector2(0.5f, 0.5f);
        startBtnRect.anchoredPosition = Vector2.zero;
        UnityEventTools.AddPersistentListener(startButton.onClick, uiManager.StartGarden);

        // Bottom-left subtle keyboard controls hint
        GameObject hintObj = new GameObject("ControlsHint");
        hintObj.transform.SetParent(canvasObj.transform, false);
        Text hintTxt = hintObj.AddComponent<Text>();
        hintTxt.text = "WASD / Arrows: Move Gardener  |  E / Space: Water  |  Q: Wave  |  Right-Drag: Orbit  |  P: Top-Down";
        hintTxt.font = defaultFont;
        hintTxt.fontSize = 14;
        hintTxt.color = new Color(1f, 1f, 1f, 0.92f);
        hintTxt.alignment = TextAnchor.LowerLeft;
        RectTransform hintRect = hintTxt.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot = new Vector2(0f, 0f);
        hintRect.anchoredPosition = new Vector2(18f, 14f);
        hintRect.sizeDelta = new Vector2(-36f, 28f);

        startPanel.SetActive(false);
        uiManager.startMenuPanel = startPanel;
    }

    // Helper that constructs a styled top-left anchored UI Button with a Text label.
    private static Button CreateUIButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, Font font)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.18f, 0.28f, 0.22f, 0.90f);

        Button btn = btnObj.AddComponent<Button>();
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPos;

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(btnObj.transform, false);
        Text txt = txtObj.AddComponent<Text>();
        txt.text = label;
        txt.font = font;
        txt.fontSize = 15;
        txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;

        RectTransform txtRect = txt.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        return btn;
    }
}
