using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CourierLevelBuilder
{
    private const string Folder = "Assets/Courier/";
    private static Sprite square;
    private static Sprite disc;
    private static Sprite glow;
    private static Sprite triangle;
    private static readonly Color Grass = new Color32(84, 196, 164, 255);
    private static readonly Color Rock = new Color32(24, 64, 70, 255);
    private static readonly Color Gold = new Color32(255, 185, 111, 255);

    [MenuItem("빛씨앗 배달부/레벨 다시 만들기")]
    public static void CreateLevel()
    {
        square = MakeSprite("Square", 0);
        disc = MakeSprite("Disc", 1);
        glow = MakeSprite("Glow", 2);
        triangle = MakeSprite("Triangle", 3);
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name != "Main Camera" && root.name != "Global Light 2D")
                Object.DestroyImmediate(root);

        Camera camera = Camera.main;
        camera.orthographic = true;
        camera.orthographicSize = 5.5f;
        camera.transform.position = new Vector3(8.8f, 3, -10);
        camera.backgroundColor = new Color32(12, 30, 48, 255);
        var game = new GameObject("빛씨앗 배달부 · 게임 관리").AddComponent<LightseedCourierGame>();
        game.gameCamera = camera;
        game.interfaceFont = AssetDatabase.LoadAssetAtPath<Font>(Folder + "NanumGothic-Regular.ttf");
        var stage = new GameObject("숲길 · 발판과 지형").transform;
        Platform(stage, 4.5f, -1, 13, 2);
        Platform(stage, 20.5f, -1, 13, 2);
        Platform(stage, 37.5f, -1, 15, 2);
        Platform(stage, 55, -1, 14, 2);
        Platform(stage, 74.5f, -1, 19, 2);
        Vector3[] ledges = { new(8, 1.8f, 3.5f), new(17, 1.8f, 4), new(24, 3.2f, 3.5f), new(34, 1.6f, 4), new(41, 3, 3.5f), new(52, 1.7f, 3.5f), new(59, 3.2f, 3.5f), new(68, 1.8f, 4), new(74, 3.1f, 3) };
        foreach (Vector3 ledge in ledges)
            Platform(stage, ledge.x, ledge.y - 0.3f, ledge.z, 0.6f);

        CreateBackground(game);
        var props = new GameObject("숲의 식물과 표지").transform;
        var random = new System.Random(42);
        for (int i = 0; i < 48; i++)
        {
            float x = i * 1.7f - 1;
            if (InGap(x))
                continue;
            float height = 0.18f + (float)random.NextDouble() * 0.35f;
            SpriteAt("고사리", triangle, new Vector2(x, height / 2), new Vector2(0.65f, height), new Color32(42, 113, 108, 255), 7, props);
            if (i % 4 == 0)
            {
                SpriteAt("버섯 줄기", square, new Vector2(x, 0.16f), new Vector2(0.07f, 0.32f), new Color32(109, 174, 159, 255), 8, props);
                SpriteAt("버섯", disc, new Vector2(x, 0.33f), new Vector2(0.32f, 0.16f), Gold, 9, props);
                SpriteAt("버섯 빛", glow, new Vector2(x, 0.35f), Vector2.one * 1.2f, new Color(1, 0.62f, 0.28f, 0.24f), 6, props);
            }
        }
        Sign(props, 3.4f, 0, false);
        Sign(props, 38, 0, true);
        game.checkpointLight = SpriteAt("쉼터의 등불", disc, new Vector2(38, 1.05f), Vector2.one * 0.18f, new Color32(96, 150, 157, 255), 14, props);

        var player = new GameObject("배달부 · 플레이어");
        player.transform.position = new Vector3(2, 0.8f, 0);
        game.player = player.AddComponent<Rigidbody2D>();
        game.player.freezeRotation = true;
        game.player.interpolation = RigidbodyInterpolation2D.Interpolate;
        game.player.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        game.playerCollider = player.AddComponent<CapsuleCollider2D>();
        game.playerCollider.size = new Vector2(0.56f, 1.15f);
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Folder + "PlayerPhysics.physicsMaterial2D");
        if (material == null)
        {
            material = new PhysicsMaterial2D("배달부 마찰 없음") { friction = 0, bounciness = 0 };
            AssetDatabase.CreateAsset(material, Folder + "PlayerPhysics.physicsMaterial2D");
        }
        game.playerCollider.sharedMaterial = material;
        var art = new GameObject("배달부 모습").transform;
        art.SetParent(player.transform, false);
        game.playerArt = art;
        SpriteAt("배낭", square, new Vector2(-0.28f, -0.04f), new Vector2(0.32f, 0.43f), new Color32(178, 99, 65, 255), 18, art);
        SpriteAt("외투", square, new Vector2(0, -0.08f), new Vector2(0.43f, 0.46f), Gold, 20, art);
        SpriteAt("얼굴", disc, new Vector2(0.02f, 0.3f), new Vector2(0.48f, 0.46f), new Color32(246, 216, 175, 255), 20, art);
        SpriteAt("모자", disc, new Vector2(-0.015f, 0.43f), new Vector2(0.55f, 0.28f), new Color32(42, 95, 102, 255), 21, art);
        SpriteAt("모자챙", square, new Vector2(0.14f, 0.37f), new Vector2(0.5f, 0.08f), new Color32(42, 95, 102, 255), 22, art);
        SpriteAt("눈", square, new Vector2(0.17f, 0.26f), new Vector2(0.045f, 0.07f), new Color32(24, 42, 51, 255), 22, art);
        SpriteAt("목도리", square, new Vector2(-0.18f, 0.12f), new Vector2(0.48f, 0.12f), new Color32(244, 119, 85, 255), 23, art);
        game.leftLeg = SpriteAt("왼쪽 장화", square, new Vector2(-0.12f, -0.42f), new Vector2(0.16f, 0.27f), new Color32(27, 47, 59, 255), 19, art).transform;
        game.rightLeg = SpriteAt("오른쪽 장화", square, new Vector2(0.13f, -0.42f), new Vector2(0.16f, 0.27f), new Color32(27, 47, 59, 255), 19, art).transform;

        Vector2[] seedPositions = { new(5, 1), new(8.5f, 2.8f), new(17.5f, 2.8f), new(24, 4.2f), new(31.5f, 1), new(34, 2.6f), new(41, 4), new(49.5f, 1), new(52, 2.7f), new(59, 4.2f), new(68, 2.8f), new(73.5f, 1) };
        var seedRoot = new GameObject("수집할 빛씨앗 12개").transform;
        var seedObjects = new List<Transform>();
        foreach (Vector2 position in seedPositions)
        {
            var seed = new GameObject("빛씨앗").transform;
            seed.SetParent(seedRoot, false);
            seed.position = position;
            SpriteAt("빛 결정", square, Vector2.zero, new Vector2(0.26f, 0.26f), new Color32(170, 255, 210, 255), 14, seed).transform.localRotation = Quaternion.Euler(0, 0, 45);
            SpriteAt("빛 번짐", glow, Vector2.zero, Vector2.one * 1.4f, new Color(0.36f, 1, 0.72f, 0.56f), 13, seed);
            seedObjects.Add(seed);
        }
        game.seeds = seedObjects.ToArray();

        var hazardRoot = new GameObject("가시와 숲의 정령").transform;
        var hazards = new List<Collider2D>();
        foreach (float x in new[] { 20.5f, 43, 56, 70.5f })
        {
            var spike = new GameObject("가시").transform;
            spike.SetParent(hazardRoot, false);
            spike.position = new Vector2(x, 0.2f);
            for (int i = 0; i < 3; i++)
                SpriteAt("가시 끝", triangle, new Vector2((i - 1) * 0.34f, 0), new Vector2(0.34f, 0.42f), new Color32(193, 119, 151, 255), 12, spike);
            var box = spike.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.85f, 0.32f);
            box.isTrigger = true;
            hazards.Add(box);
        }
        game.spikes = hazards.ToArray();
        game.patrolRanges = new[] { new Vector2(22, 25), new Vector2(32.4f, 35), new Vector2(65.8f, 68) };
        var enemies = new List<Transform>();
        foreach (Vector2 range in game.patrolRanges)
        {
            var enemy = new GameObject("숲의 정령").transform;
            enemy.SetParent(hazardRoot, false);
            enemy.position = new Vector2(range.x, 0.36f);
            var enemyArt = new GameObject("정령 모습").transform;
            enemyArt.SetParent(enemy, false);
            SpriteAt("정령 몸", disc, Vector2.zero, new Vector2(0.8f, 0.7f), new Color32(161, 125, 176, 255), 12, enemyArt);
            SpriteAt("정령 빛", glow, Vector2.zero, Vector2.one * 1.7f, new Color(0.6f, 0.4f, 0.8f, 0.2f), 11, enemyArt);
            SpriteAt("왼쪽 눈", square, new Vector2(-0.13f, 0.04f), new Vector2(0.06f, 0.11f), new Color32(31, 43, 65, 255), 13, enemyArt);
            SpriteAt("오른쪽 눈", square, new Vector2(0.13f, 0.04f), new Vector2(0.06f, 0.11f), new Color32(31, 43, 65, 255), 13, enemyArt);
            enemies.Add(enemy);
        }
        game.enemies = enemies.ToArray();

        var goal = new GameObject("도착 · 빛씨앗 보관소").transform;
        goal.SetParent(props, false);
        goal.position = new Vector2(79, 0);
        game.goal = goal;
        SpriteAt("보관소의 빛", glow, new Vector2(0, 1.45f), new Vector2(6, 6), new Color(1, 0.69f, 0.32f, 0.4f), 4, goal);
        SpriteAt("보관소 지붕", triangle, new Vector2(0, 2.6f), new Vector2(3.4f, 1.45f), new Color32(53, 102, 105, 255), 9, goal);
        SpriteAt("보관소 몸체", square, new Vector2(0, 1), new Vector2(2.4f, 2), new Color32(36, 73, 79, 255), 8, goal);
        SpriteAt("빛의 문", square, new Vector2(0, 0.88f), new Vector2(1.05f, 1.76f), Gold, 9, goal);
        SpriteAt("문의 중심", square, new Vector2(0, 0.88f), new Vector2(0.76f, 1.48f), new Color32(255, 223, 161, 255), 10, goal);

        var layers = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        layers.FindProperty("layers").GetArrayElementAtIndex(6).stringValue = "Ground";
        layers.ApplyModifiedPropertiesWithoutUndo();
        PlayerSettings.productName = "빛씨앗 배달부";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true) };
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Courier level created with 12 seeds, 4 hazards, 3 enemies, checkpoint, and goal.");
    }

    public static void Build()
    {
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/SampleScene.unity" }, "Build/LightseedCourier.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("Courier build result: " + report.summary.result);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    private static void Platform(Transform parent, float x, float y, float width, float height)
    {
        var root = new GameObject("발판").transform;
        root.SetParent(parent, false);
        root.position = new Vector2(x, y);
        root.gameObject.layer = 6;
        root.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(width, height);
        SpriteAt("이끼 낀 바위", square, Vector2.zero, new Vector2(width, height), Rock, 5, root);
        SpriteAt("풀 가장자리", square, new Vector2(0, height / 2 - 0.05f), new Vector2(width, 0.13f), Grass, 6, root);
        SpriteAt("바위 음영", square, new Vector2(0, -height * 0.22f), new Vector2(width, height * 0.3f), new Color32(20, 51, 61, 255), 6, root);
        for (float dx = -width / 2 + 0.4f; dx < width / 2; dx += 1.1f)
        {
            SpriteAt("늘어진 이끼", square, new Vector2(dx, height / 2 - 0.18f), new Vector2(0.14f, 0.32f), new Color32(55, 139, 125, 255), 7, root);
            SpriteAt("바위 결", square, new Vector2(dx, -0.12f), new Vector2(0.38f, 0.05f), new Color32(39, 83, 85, 255), 7, root);
        }
    }

    private static void CreateBackground(LightseedCourierGame game)
    {
        game.backgroundLayers = new Transform[3];
        var random = new System.Random(21);
        Color[] colors = { new Color32(23, 49, 64, 255), new Color32(27, 63, 75, 255), new Color32(27, 79, 83, 255) };
        for (int layer = 0; layer < 3; layer++)
        {
            var root = new GameObject("원경 숲 · " + (layer + 1)).transform;
            game.backgroundLayers[layer] = root;
            for (int i = 0; i < 46; i++)
            {
                float x = -35 + i * 3.6f;
                float height = 4 + (float)random.NextDouble() * 5;
                SpriteAt("나무 기둥", square, new Vector2(x, height / 2 - 1.5f), new Vector2(0.28f + layer * 0.12f, height), colors[layer], -20 + layer * 3, root);
                SpriteAt("나무 수관", disc, new Vector2(x, height - 1.5f), new Vector2(5.4f, 3.5f), colors[layer], -21 + layer * 3, root);
                SpriteAt("가지", square, new Vector2(x + 0.5f, height * 0.65f - 1), new Vector2(1.8f, 0.16f), colors[layer], -20 + layer * 3, root).transform.localRotation = Quaternion.Euler(0, 0, 32);
            }
        }
        var distant = game.backgroundLayers[0];
        SpriteAt("달빛 번짐", glow, new Vector2(7, 7), new Vector2(6, 6), new Color(0.57f, 0.91f, 0.81f, 0.3f), -28, distant);
        SpriteAt("숲 위의 달", disc, new Vector2(7, 7), Vector2.one * 1.3f, new Color32(185, 225, 202, 255), -27, distant);
        for (int i = 0; i < 150; i++)
        {
            float x = -30 + (float)random.NextDouble() * 160;
            float y = 0.7f + (float)random.NextDouble() * 9;
            SpriteAt("반딧불", disc, new Vector2(x, y), Vector2.one * (i % 5 == 0 ? 0.055f : 0.028f), new Color(0.65f, 0.9f, 0.76f, 0.35f), -7, game.backgroundLayers[1]);
        }
    }

    private static void Sign(Transform parent, float x, float y, bool checkpoint)
    {
        SpriteAt("표지 기둥", square, new Vector2(x, y + 0.5f), new Vector2(0.12f, 1), new Color32(129, 118, 94, 255), 8, parent);
        SpriteAt(checkpoint ? "쉼터 표지" : "진행 방향", square, new Vector2(x, y + 0.95f), new Vector2(0.82f, 0.38f), new Color32(151, 145, 111, 255), 9, parent);
        SpriteAt("오른쪽 화살표", triangle, new Vector2(x + 0.1f, y + 0.95f), new Vector2(0.22f, 0.26f), Gold, 10, parent).transform.localRotation = Quaternion.Euler(0, 0, -90);
    }

    private static bool InGap(float x) => (x > 11 && x < 14) || (x > 27 && x < 30) || (x > 45 && x < 48) || (x > 62 && x < 65);

    private static SpriteRenderer SpriteAt(string name, Sprite sprite, Vector2 position, Vector2 size, Color color, int order, Transform parent)
    {
        var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.transform.localPosition = position;
        renderer.transform.localScale = new Vector3(size.x, size.y, 1);
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static Sprite MakeSprite(string name, int shape)
    {
        const int resolution = 64;
        var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        var pixels = new Color[resolution * resolution];
        for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                float nx = (x + 0.5f) / resolution * 2 - 1;
                float ny = (y + 0.5f) / resolution * 2 - 1;
                float radius = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = 1;
                if (shape == 1)
                    alpha = Mathf.Clamp01((1 - radius) * 32);
                if (shape == 2)
                    alpha = Mathf.Pow(Mathf.Clamp01(1 - radius), 2);
                if (shape == 3)
                    alpha = Mathf.Clamp01(((1 - ny) / 2 - Mathf.Abs(nx)) * 64);
                pixels[y * resolution + x] = new Color(1, 1, 1, alpha);
            }
        texture.SetPixels(pixels);
        texture.Apply();
        string path = Folder + name + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = resolution;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
