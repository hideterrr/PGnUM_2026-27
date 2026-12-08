using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace ArcticPenguin2D.Editor
{
    public static class ArcticGameSetup
    {
        private const string PrefabDir = "Assets/Prefabs";
        private const string ProcessedDir = "Assets/Sprites/Processed";
        private const string GroundTexPath = "Assets/Sprites/Gra3_Mapa.jpg";

        [MenuItem("Arctic Game/Setup Scene & Prefabs")]
        public static void SetupAll()
        {
            AssetDatabase.Refresh();
            ConfigureSprites();

            if (!AssetDatabase.IsValidFolder(PrefabDir))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            Sprite groundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GroundTexPath);
            Sprite penguinSprite = LoadProcessedSprite("Penguin.png");
            Sprite fishSprite = LoadProcessedSprite("GoldenFish.png");
            Sprite seaLionSprite = LoadProcessedSprite("SeaLionHole.png");
            Sprite boulderSprite = LoadProcessedSprite("IceBoulder.png");
            Sprite treeSprite = LoadProcessedSprite("SnowTree.png");
            Sprite fenceSprite = LoadProcessedSprite("WoodenFence.png");
            Sprite bushSprite = LoadProcessedSprite("SnowBush.png");
            Sprite heartSprite = LoadProcessedSprite("Heart.png");

            GameObject boulderPrefab = CreateObstaclePrefab("Obstacle_IceBoulder", boulderSprite, useBox: false, 0.78f, Vector2.zero);
            GameObject treePrefab = CreateObstaclePrefab("Obstacle_SnowTree", treeSprite, useBox: false, 0.78f, Vector2.zero);
            GameObject fencePrefab = CreateObstaclePrefab("Obstacle_WoodenFence", fenceSprite, useBox: true, 0f, new Vector2(1.75f, 0.85f));
            GameObject bushPrefab = CreateTriggerPrefab<SlowZone>("SlowZone_SnowBush", bushSprite, 0, 0.85f, 0.95f);
            GameObject hazardPrefab = CreateTriggerPrefab<HazardSeaLion>("Hazard_SeaLionHole", seaLionSprite, 1, 0.6f, 1.0f);
            GameObject fishPrefab = CreateTriggerPrefab<CollectibleFish>("Collectible_GoldenFish", fishSprite, 3, 0.7f, 0.65f);

            SetupScene(groundSprite, penguinSprite, heartSprite, fishSprite,
                new[] { boulderPrefab, treePrefab, fencePrefab },
                bushPrefab, hazardPrefab, fishPrefab);

            AssetDatabase.SaveAssets();
            Debug.Log("[ArcticGameSetup] Scene & Prefabs configured successfully!");
        }

        private static void ConfigureSprites()
        {
            // Configure seamless snow ground
            if (AssetImporter.GetAtPath(GroundTexPath) is TextureImporter groundImp)
            {
                groundImp.textureType = TextureImporterType.Sprite;
                groundImp.spriteImportMode = SpriteImportMode.Single;
                groundImp.wrapMode = TextureWrapMode.Repeat;
                groundImp.spritePixelsPerUnit = 256f;
                var settings = new TextureImporterSettings();
                groundImp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                groundImp.SetTextureSettings(settings);
                groundImp.SaveAndReimport();
            }

            string[] pngs = Directory.GetFiles(ProcessedDir, "*.png");
            foreach (string path in pngs)
            {
                string assetPath = path.Replace("\\", "/");
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter imp)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.alphaIsTransparency = true;
                    imp.spritePixelsPerUnit = assetPath.EndsWith("Heart.png") ? 100f : 256f;
                    imp.SaveAndReimport();
                }
            }
        }

        private static Sprite LoadProcessedSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{ProcessedDir}/{fileName}");
        }

        private static GameObject CreateObstaclePrefab(string name, Sprite sprite, bool useBox, float radius, Vector2 boxSize)
        {
            GameObject go = new GameObject(name);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 2;

            if (useBox)
            {
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.size = boxSize;
            }
            else
            {
                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = radius;
            }

            string path = $"{PrefabDir}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateTriggerPrefab<T>(string name, Sprite sprite, int sortingOrder, float radius, float scale) where T : Component
        {
            GameObject go = new GameObject(name);
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = radius;

            go.AddComponent<T>();

            string path = $"{PrefabDir}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void SetupScene(
            Sprite groundSprite,
            Sprite penguinSprite,
            Sprite heartSprite,
            Sprite fishSprite,
            GameObject[] obstaclePrefabs,
            GameObject slowZonePrefab,
            GameObject hazardPrefab,
            GameObject fishPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

            // Remove old placeholder objects if present
            string[] toRemove = { "Gra3_Mapa_0", "Player", "LevelGenerator", "GameManager", "GameHUD", "EventSystem" };
            foreach (string objName in toRemove)
            {
                GameObject existing = GameObject.Find(objName);
                if (existing != null) Object.DestroyImmediate(existing);
            }

            // Main Camera
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 6.0f;
            mainCam.backgroundColor = new Color(0.84f, 0.92f, 0.98f, 1f);
            mainCam.transform.position = new Vector3(0f, 0f, -10f);

            CameraFollow2D camFollow = mainCam.GetComponent<CameraFollow2D>();
            if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<CameraFollow2D>();

            // Player
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.localScale = Vector3.one * 0.72f;
            SpriteRenderer playerSr = playerGo.AddComponent<SpriteRenderer>();
            playerSr.sprite = penguinSprite;
            playerSr.sortingOrder = 5;

            Rigidbody2D rb = playerGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            CircleCollider2D playerCol = playerGo.AddComponent<CircleCollider2D>();
            playerCol.radius = 0.52f;

            PlayerController2D playerCtrl = playerGo.AddComponent<PlayerController2D>();

            // LevelGenerator
            GameObject genGo = new GameObject("LevelGenerator");
            LevelGenerator levelGen = genGo.AddComponent<LevelGenerator>();
            SerializedObject genSo = new SerializedObject(levelGen);
            genSo.FindProperty("groundSprite").objectReferenceValue = groundSprite;
            SerializedProperty obsProp = genSo.FindProperty("obstaclePrefabs");
            obsProp.arraySize = obstaclePrefabs.Length;
            for (int i = 0; i < obstaclePrefabs.Length; i++)
            {
                obsProp.GetArrayElementAtIndex(i).objectReferenceValue = obstaclePrefabs[i];
            }
            genSo.FindProperty("slowZonePrefab").objectReferenceValue = slowZonePrefab;
            genSo.FindProperty("hazardPrefab").objectReferenceValue = hazardPrefab;
            genSo.FindProperty("fishPrefab").objectReferenceValue = fishPrefab;
            genSo.ApplyModifiedPropertiesWithoutUndo();

            // GameHUD
            GameObject hudGo = new GameObject("GameHUD");
            GameHUD hud = hudGo.AddComponent<GameHUD>();

            // EventSystem for UI with InputSystemUIInputModule
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // GameManager
            GameObject gmGo = new GameObject("GameManager");
            GameManager gm = gmGo.AddComponent<GameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("levelGenerator").objectReferenceValue = levelGen;
            gmSo.FindProperty("player").objectReferenceValue = playerCtrl;
            gmSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
            gmSo.FindProperty("hud").objectReferenceValue = hud;
            gmSo.FindProperty("heartSprite").objectReferenceValue = heartSprite;
            gmSo.FindProperty("fishSprite").objectReferenceValue = fishSprite;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
