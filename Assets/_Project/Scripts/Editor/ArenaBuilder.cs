using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguelite.EditorTools
{
    /// <summary>
    /// Builds the prototype arena (materials, prefabs, scene) entirely from code so the setup is
    /// reproducible. Menu: Roguelite > Build Arena Scene. CLI: -executeMethod Roguelite.EditorTools.ArenaBuilder.BuildFromCommandLine
    /// </summary>
    public static class ArenaBuilder
    {
        const string Root = "Assets/_Project";
        const string MaterialsDir = Root + "/Materials";
        const string PrefabsDir = Root + "/Prefabs";
        const string ScenesDir = Root + "/Scenes";
        public const string ScenePath = ScenesDir + "/Arena.unity";
        const float ArenaHalfSize = 15f;

        [MenuItem("Roguelite/Build Arena Scene")]
        public static void Build()
        {
            foreach (var dir in new[] { MaterialsDir, PrefabsDir, ScenesDir })
                Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();

            var groundMat = CreateMaterial("Ground", new Color(0.18f, 0.2f, 0.24f));
            var wallMat = CreateMaterial("Wall", new Color(0.32f, 0.34f, 0.4f));
            var playerMat = CreateMaterial("Player", new Color(0.2f, 0.8f, 1f));
            var enemyMat = CreateMaterial("Enemy", new Color(0.95f, 0.25f, 0.3f));
            var accentMat = CreateMaterial("Accent", new Color(0.1f, 0.1f, 0.12f));
            var bulletMat = CreateMaterial("Bullet", new Color(1f, 0.85f, 0.3f), emission: new Color(4f, 3f, 0.8f));

            BuildBulletPrefab(bulletMat);
            BuildEnemyPrefab(enemyMat, accentMat);

            // NewScene unloads unused assets, which invalidates in-memory references, so load everything after it.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bulletPrefab = LoadPrefab("Bullet");
            var enemyPrefab = LoadPrefab("Enemy_Chaser");
            groundMat = LoadMaterial("Ground");
            wallMat = LoadMaterial("Wall");
            playerMat = LoadMaterial("Player");
            accentMat = LoadMaterial("Accent");

            // Lighting
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.45f);

            // Arena
            var arena = new GameObject("Arena").transform;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(arena);
            ground.transform.localScale = new Vector3(ArenaHalfSize * 0.2f, 1f, ArenaHalfSize * 0.2f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;
            ground.isStatic = true;

            for (int i = 0; i < 4; i++)
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = $"Wall {i}";
                wall.transform.SetParent(arena);
                bool alongX = i < 2;
                float sign = i % 2 == 0 ? 1f : -1f;
                wall.transform.position = alongX ? new Vector3(0f, 1f, sign * (ArenaHalfSize + 0.5f)) : new Vector3(sign * (ArenaHalfSize + 0.5f), 1f, 0f);
                wall.transform.localScale = alongX ? new Vector3(ArenaHalfSize * 2f + 2f, 2f, 1f) : new Vector3(1f, 2f, ArenaHalfSize * 2f);
                wall.GetComponent<Renderer>().sharedMaterial = wallMat;
                wall.isStatic = true;
            }

            // A few pillars for cover / visual interest
            foreach (var pos in new[] { new Vector3(-6f, 1f, 5f), new Vector3(7f, 1f, -4f), new Vector3(-4f, 1f, -7f), new Vector3(5f, 1f, 7f) })
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = "Pillar";
                pillar.transform.SetParent(arena);
                pillar.transform.position = pos;
                pillar.transform.localScale = new Vector3(1.5f, 2f, 1.5f);
                pillar.GetComponent<Renderer>().sharedMaterial = wallMat;
                pillar.isStatic = true;
            }

            // Pools
            var pools = new GameObject("Pools").transform;
            var bulletPool = CreatePool("Bullet Pool", pools, bulletPrefab, 60);
            var enemyPool = CreatePool("Enemy Pool", pools, enemyPrefab, 40);

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.1f);
            camGo.AddComponent<AudioListener>();
            var camOffset = new Vector3(0f, 18f, -10f);
            camGo.transform.position = camOffset;
            camGo.transform.rotation = Quaternion.LookRotation(-camOffset);

            // Player
            var player = BuildPlayer(playerMat, accentMat, bulletPool, cam);
            var playerHealth = player.GetComponent<Health>();

            var follow = camGo.AddComponent<CameraFollow>();
            Set(follow, "target", player.transform);
            Set(follow, "offset", camOffset);

            // Game systems
            var systems = new GameObject("Game");
            var spawner = systems.AddComponent<EnemySpawner>();
            Set(spawner, "enemyPool", enemyPool);
            Set(spawner, "player", playerHealth);
            Set(spawner, "arenaHalfSize", ArenaHalfSize - 1.5f);
            var session = systems.AddComponent<GameSession>();
            Set(session, "player", playerHealth);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArenaBuilder] Built {ScenePath}");
        }

        public static void BuildFromCommandLine()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static GameObject BuildPlayer(Material bodyMat, Material accentMat, PrefabPool bulletPool, Camera cam)
        {
            var player = new GameObject("Player");
            var cc = player.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f);
            cc.height = 2f;
            cc.radius = 0.45f;

            AddVisual(player.transform, PrimitiveType.Capsule, bodyMat, new Vector3(0f, 1f, 0f), new Vector3(0.9f, 1f, 0.9f));
            AddVisual(player.transform, PrimitiveType.Cube, accentMat, new Vector3(0f, 1.1f, 0.55f), new Vector3(0.25f, 0.25f, 0.6f)); // gun

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(player.transform, false);
            muzzle.localPosition = new Vector3(0f, 1.1f, 0.95f);

            var health = player.AddComponent<Health>();
            Set(health, "team", (int)Team.Player);
            Set(health, "maxHealth", 100f);
            Set(health, "invulnerableTime", 0.5f);
            player.AddComponent<HitFlash>();

            var weapon = player.AddComponent<Weapon>();
            Set(weapon, "projectilePool", bulletPool);
            Set(weapon, "muzzle", muzzle);
            Set(weapon, "team", (int)Team.Player);

            var controller = player.AddComponent<PlayerController>();
            Set(controller, "weapon", weapon);
            Set(controller, "aimCamera", cam);
            return player;
        }

        static void BuildBulletPrefab(Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Bullet";
            go.transform.localScale = Vector3.one * 0.3f;
            go.GetComponent<Collider>().isTrigger = true;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            go.AddComponent<Poolable>();
            go.AddComponent<Projectile>();
            SavePrefab(go, "Bullet");
        }

        static void BuildEnemyPrefab(Material bodyMat, Material accentMat)
        {
            var go = new GameObject("Enemy_Chaser");
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1f, 0f);
            col.height = 2f;
            col.radius = 0.5f;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            AddVisual(go.transform, PrimitiveType.Capsule, bodyMat, new Vector3(0f, 1f, 0f), Vector3.one);
            AddVisual(go.transform, PrimitiveType.Cube, accentMat, new Vector3(0f, 1.4f, 0.45f), new Vector3(0.6f, 0.15f, 0.15f)); // "eyes" show facing

            var health = go.AddComponent<Health>();
            Set(health, "team", (int)Team.Enemy);
            Set(health, "maxHealth", 30f);
            go.AddComponent<Poolable>();
            go.AddComponent<HitFlash>();
            go.AddComponent<EnemyChaser>();
            SavePrefab(go, "Enemy_Chaser");
        }

        static Poolable LoadPrefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{name}.prefab").GetComponent<Poolable>();

        static Material LoadMaterial(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{name}.mat");

        static PrefabPool CreatePool(string name, Transform parent, Poolable prefab, int prewarm)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var pool = go.AddComponent<PrefabPool>();
            Set(pool, "prefab", prefab);
            Set(pool, "prewarm", prewarm);
            return pool;
        }

        static void AddVisual(Transform parent, PrimitiveType type, Material mat, Vector3 localPos, Vector3 localScale)
        {
            var visual = GameObject.CreatePrimitive(type);
            visual.name = $"Visual_{type}";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = localPos;
            visual.transform.localScale = localScale;
            visual.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void SavePrefab(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabsDir}/{name}.prefab");
            Object.DestroyImmediate(go);
        }

        static Material CreateMaterial(string name, Color color, Color? emission = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.3f);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Assigns a serialized (possibly private) field, the code equivalent of dragging in the Inspector.</summary>
        static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field) ?? throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            switch (value)
            {
                case Object o: prop.objectReferenceValue = o; break;
                case float f: prop.floatValue = f; break;
                case int i when prop.propertyType == SerializedPropertyType.Enum: prop.enumValueIndex = i; break;
                case int i: prop.intValue = i; break;
                case bool b: prop.boolValue = b; break;
                case Vector3 v: prop.vector3Value = v; break;
                default: throw new ArgumentException($"Unsupported value type {value?.GetType()}");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
