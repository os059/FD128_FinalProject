using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RescueBuild
{
    [MenuItem("Potion Shop/Verify Order in Play Mode")]
    private static void VerifyOrder()
    {
        var game = Object.FindFirstObjectByType<PotionShopDemo>();
        if (!EditorApplication.isPlaying || game == null)
            throw new System.InvalidOperationException("Open Interior and enter Play Mode first.");
        game.RunOrderTest();
    }

    [MenuItem("Potion Shop/Prepare Playable Scene")]
    public static void Setup()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Interior.unity");
        var old = GameObject.Find("Potion Shop Game");
        if (old != null) Object.DestroyImmediate(old);
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name.StartsWith("PlaceholderForCollision") ||
                root.name.StartsWith("Interact_toggle") || root.name == "Canvas")
                root.SetActive(false);
        }
        var roof = scene.GetRootGameObjects().FirstOrDefault(x => x.name.StartsWith("roof"));
        if (roof != null) roof.SetActive(true);

        var game = new GameObject("Potion Shop Game").AddComponent<PotionShopDemo>();
        game.view = Camera.main;
        game.spawn = new Vector3(-5.34f, .035f, -2.03f);
        game.cauldron = GameObject.Find("Cauldron").transform;
        game.door = GameObject.Find("door").transform;
        game.brewPoint = new Vector3(-6.15f, 1.04f, -.99f);
        game.doorPoint = new Vector3(-6.24f, 1.02f, -4.03f);
        game.ingredients = new[]
        {
            Item("Bundle of Flowers", -6.27f, 1.09f, 1.12f),
            Item("Celestial Mushroom", -3.43f, .66f, -3.13f),
            Item("Cinnamon Stick", -6.76f, .88f, -2.03f),
            Item("Enchanted Apple", -2.65f, .81f, -.58f),
            Item("Gnarled Carrot", -4.80f, .91f, 1.04f),
            Item("Sweet Berries", -1.98f, .74f, .91f),
            Item("Unicorn Tears", -4.92f, 1.11f, -3.62f)
        };
        game.story = new[]
        {
            Load<Texture2D>("2D Assets/CustomerPanels/(1)start_screen.PNG"),
            Load<Texture2D>("2D Assets/CustomerPanels/(2)opening_slideshow_1.PNG"),
            Load<Texture2D>("2D Assets/CustomerPanels/(3)opening_slideshow_2.PNG"),
            Load<Texture2D>("2D Assets/CustomerPanels/(4)ending_slideshow_1.PNG"),
            Load<Texture2D>("2D Assets/CustomerPanels/(5)end_screen.PNG")
        };
        game.parchment = Load<Texture2D>("2D Assets/Background.PNG");
        game.marker = Load<Texture2D>("2D Assets/Scroll & Interact Toggle/Interact_toggle.PNG");
        game.scroll = Load<Texture2D>("2D Assets/Scroll & Interact Toggle/Scroll_Icon.PNG");
        game.ambience = Load<AudioClip>("Audio/GameAmbiance.mp3");
        game.collect = Load<AudioClip>("Audio/Collected_Success.wav");
        game.brew = Load<AudioClip>("Audio/Cauldron_bubbles.wav");
        game.doorSound = Load<AudioClip>("Audio/Door_close.wav");
        game.paper = Load<AudioClip>("Audio/Paper_rustle.wav");
        const string materialPath = "Assets/Settings/SoftMote.mat";
        game.particleMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (game.particleMaterial == null)
        {
            var shader = Load<Shader>("Settings/SoftMote.shader");
            game.particleMaterial = new Material(shader);
            AssetDatabase.CreateAsset(game.particleMaterial, materialPath);
        }
        EditorSceneManager.SaveScene(scene);
        Debug.Log("POTION SHOP SCENE READY");
    }

    private static PotionShopDemo.Ingredient Item(string name, float x, float y, float z)
    {
        string asset = "2D Assets/Ingredients/" + name + ".PNG";
        return new PotionShopDemo.Ingredient
        {
            name = name, icon = Load<Texture2D>(asset), sprite = Load<Sprite>(asset),
            position = new Vector3(x, y, z)
        };
    }

    private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>("Assets/" + path);

    public static void Inspect()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Interior.unity");
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var bounds = new Bounds(root.transform.position, Vector3.zero);
            if (renderers.Length > 0)
            {
                bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            }
            Debug.Log($"SHOP {root.name} | p={root.transform.position:F3} r={root.transform.eulerAngles:F0} | center={bounds.center:F3} size={bounds.size:F3} | colliders={root.GetComponentsInChildren<Collider>().Length}");
        }
    }

    [MenuItem("Potion Shop/Build Windows Demo")]
    public static void Build()
    {
        var output = System.Environment.GetEnvironmentVariable("TEAM01_BUILD_PATH");
        if (string.IsNullOrEmpty(output))
            output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../outputs/PotionMaker-Windows/PotionMaker.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Interior.unity" }, output,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception($"Windows build result: {report.summary.result}");
        Debug.Log("POTION SHOP WINDOWS BUILD READY: " + output);
    }
}
