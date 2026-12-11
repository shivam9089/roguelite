using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguelite.EditorTools
{
    /// <summary>
    /// Builds the arena from code so setup is reproducible.
    /// - Scene + NavMesh are always regenerated.
    /// - Materials, prefabs and data (waves, upgrades) are only created if missing, so Inspector tweaks survive.
    ///   Use "Rebuild Everything" to regenerate them too.
    /// CLI: -executeMethod Roguelite.EditorTools.ArenaBuilder.BuildFromCommandLine [-forceAll]
    /// </summary>
    public static class ArenaBuilder
    {
        const string Root = "Assets/_Project";
        const string MaterialsDir = Root + "/Materials";
        const string PrefabsDir = Root + "/Prefabs";
        const string ScenesDir = Root + "/Scenes";
        const string DataDir = Root + "/Data";
        const string UpgradesDir = DataDir + "/Upgrades";
        public const string ScenePath = ScenesDir + "/Arena.unity";
        const string NavMeshPath = ScenesDir + "/Arena_NavMesh.asset";
        const string WavesPath = DataDir + "/WaveSequence.asset";
        const float ArenaHalfSize = 15f;

        [MenuItem("Roguelite/Build Arena Scene")]
        public static void BuildScene() => Build(forceAll: false);

        [MenuItem("Roguelite/Rebuild Everything (overwrites prefabs and data)")]
        public static void BuildAll() => Build(forceAll: true);

        public static void BuildFromCommandLine()
        {
            try
            {
                Build(Array.IndexOf(Environment.GetCommandLineArgs(), "-forceAll") >= 0);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Build(bool forceAll)
        {
            foreach (var dir in new[] { MaterialsDir, PrefabsDir, ScenesDir, UpgradesDir })
                Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();

            // ---------- Materials ----------
            CreateMaterial("Ground", new Color(0.18f, 0.2f, 0.24f), forceAll);
            CreateMaterial("Wall", new Color(0.32f, 0.34f, 0.4f), forceAll);
            CreateMaterial("Player", new Color(0.2f, 0.8f, 1f), forceAll);
            CreateMaterial("Accent", new Color(0.1f, 0.1f, 0.12f), forceAll);
            CreateMaterial("Enemy_Chaser", new Color(0.95f, 0.25f, 0.3f), forceAll);
            CreateMaterial("Enemy_Ranged", new Color(0.7f, 0.35f, 0.95f), forceAll);
            CreateMaterial("Enemy_Tank", new Color(0.95f, 0.55f, 0.15f), forceAll);
            CreateMaterial("Bullet", new Color(1f, 0.85f, 0.3f), forceAll, emission: new Color(4f, 3f, 0.8f));
            CreateMaterial("EnemyBullet", new Color(0.9f, 0.3f, 1f), forceAll, emission: new Color(3f, 0.6f, 4f));

            // ---------- Prefabs ----------
            if (forceAll || !PrefabExists("Bullet")) BuildBulletPrefab("Bullet", Mat("Bullet"), 0.3f);
            if (forceAll || !PrefabExists("EnemyBullet")) BuildBulletPrefab("EnemyBullet", Mat("EnemyBullet"), 0.45f);

            if (forceAll || !PrefabExists("Enemy_Chaser"))
                BuildEnemyPrefab(new EnemySpec("Enemy_Chaser", Mat("Enemy_Chaser")) { Health = 30f, Speed = 3.8f, ContactDamage = 10f });
            if (forceAll || !PrefabExists("Enemy_Ranged"))
                BuildEnemyPrefab(new EnemySpec("Enemy_Ranged", Mat("Enemy_Ranged"))
                {
                    Health = 20f, Speed = 3.2f, ContactDamage = 5f, BodyScale = new Vector3(0.8f, 1f, 0.8f), Radius = 0.4f,
                    ProjectilePrefab = LoadPrefab("EnemyBullet"),
                });
            if (forceAll || !PrefabExists("Enemy_Tank"))
                BuildEnemyPrefab(new EnemySpec("Enemy_Tank", Mat("Enemy_Tank"))
                {
                    Health = 150f, Speed = 2.2f, ContactDamage = 25f, ContactRange = 1.6f,
                    BodyScale = new Vector3(1.6f, 1.3f, 1.6f), Radius = 0.8f,
                });

            // NewScene unloads unused assets, invalidating in-memory references, so load everything after it.
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Data ----------
            var waves = AssetDatabase.LoadAssetAtPath<WaveSequence>(WavesPath);
            if (forceAll || waves == null) waves = CreateWaveSequence();
            var upgrades = CreateUpgrades(forceAll);

            // ---------- Scene ----------
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.45f);

            var arena = BuildArena();

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.1f);
            camGo.AddComponent<AudioListener>();
            var camOffset = new Vector3(0f, 18f, -10f);
            camGo.transform.position = camOffset;
            camGo.transform.rotation = Quaternion.LookRotation(-camOffset);

            var player = BuildPlayer(cam);
            var playerHealth = player.GetComponent<Health>();

            var follow = camGo.AddComponent<CameraFollow>();
            Set(follow, "target", player.transform);
            Set(follow, "offset", camOffset);

            var game = new GameObject("Game");
            var director = game.AddComponent<WaveDirector>();
            Set(director, "sequence", waves);
            Set(director, "player", playerHealth);
            Set(director, "arenaHalfSize", ArenaHalfSize - 1.5f);

            var upgradeSystem = game.AddComponent<UpgradeSystem>();
            Set(upgradeSystem, "waveDirector", director);
            Set(upgradeSystem, "playerStats", player.GetComponent<PlayerStats>());
            SetList(upgradeSystem, "upgrades", upgrades);
            Set(game.AddComponent<UpgradeScreen>(), "upgradeSystem", upgradeSystem);

            var session = game.AddComponent<GameSession>();
            Set(session, "player", playerHealth);
            Set(session, "waveDirector", director);

            BakeNavMesh(arena);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArenaBuilder] Built {ScenePath} (forceAll={forceAll})");
        }

        // ---------------------------------------------------------------- Scene pieces

        static GameObject BuildArena()
        {
            var arena = new GameObject("Arena");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(arena.transform);
            ground.transform.localScale = new Vector3(ArenaHalfSize * 0.2f, 1f, ArenaHalfSize * 0.2f);
            ground.GetComponent<Renderer>().sharedMaterial = Mat("Ground");
            ground.isStatic = true;

            for (int i = 0; i < 4; i++)
            {
                bool alongX = i < 2;
                float sign = i % 2 == 0 ? 1f : -1f;
                var pos = alongX ? new Vector3(0f, 1f, sign * (ArenaHalfSize + 0.5f)) : new Vector3(sign * (ArenaHalfSize + 0.5f), 1f, 0f);
                var scale = alongX ? new Vector3(ArenaHalfSize * 2f + 2f, 2f, 1f) : new Vector3(1f, 2f, ArenaHalfSize * 2f);
                AddBlock(arena.transform, $"Wall {i}", pos, scale);
            }

            foreach (var pos in new[] { new Vector3(-6f, 1f, 5f), new Vector3(7f, 1f, -4f), new Vector3(-4f, 1f, -7f), new Vector3(5f, 1f, 7f) })
                AddBlock(arena.transform, "Pillar", pos, new Vector3(1.5f, 2f, 1.5f));
            AddBlock(arena.transform, "Cover", new Vector3(0f, 1f, -10f), new Vector3(6f, 2f, 1f));
            AddBlock(arena.transform, "Cover", new Vector3(0f, 1f, 11f), new Vector3(6f, 2f, 1f));
            return arena;
        }

        static void AddBlock(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent);
            block.transform.position = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = Mat("Wall");
            block.isStatic = true;
        }

        static void BakeNavMesh(GameObject arena)
        {
            var surface = arena.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
        }

        static GameObject BuildPlayer(Camera cam)
        {
            var player = new GameObject("Player");
            var cc = player.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f);
            cc.height = 2f;
            cc.radius = 0.45f;

            AddVisual(player.transform, PrimitiveType.Capsule, Mat("Player"), new Vector3(0f, 1f, 0f), new Vector3(0.9f, 1f, 0.9f));
            AddVisual(player.transform, PrimitiveType.Cube, Mat("Accent"), new Vector3(0f, 1.1f, 0.55f), new Vector3(0.25f, 0.25f, 0.6f));
            var muzzle = AddMuzzle(player.transform, new Vector3(0f, 1.1f, 0.95f));

            var health = player.AddComponent<Health>();
            Set(health, "team", (int)Team.Player);
            Set(health, "maxHealth", 100f);
            Set(health, "invulnerableTime", 0.5f);
            player.AddComponent<HitFlash>();
            var stats = player.AddComponent<PlayerStats>();

            var weapon = player.AddComponent<Weapon>();
            Set(weapon, "projectilePrefab", LoadPrefab("Bullet"));
            Set(weapon, "muzzle", muzzle);
            Set(weapon, "team", (int)Team.Player);
            Set(weapon, "stats", stats);

            var controller = player.AddComponent<PlayerController>();
            Set(controller, "weapon", weapon);
            Set(controller, "aimCamera", cam);
            return player;
        }

        // ---------------------------------------------------------------- Prefabs

        class EnemySpec
        {
            public readonly string Name;
            public readonly Material Body;
            public float Health = 30f, Speed = 3.5f, ContactDamage = 10f, ContactRange = 1.1f, Radius = 0.5f;
            public Vector3 BodyScale = Vector3.one;
            public Poolable ProjectilePrefab; // set = ranged enemy

            public EnemySpec(string name, Material body) { Name = name; Body = body; }
        }

        static void BuildEnemyPrefab(EnemySpec spec)
        {
            float height = 2f * spec.BodyScale.y;
            var go = new GameObject(spec.Name);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.height = height;
            col.radius = spec.Radius;

            var agent = go.AddComponent<NavMeshAgent>();
            agent.speed = spec.Speed;
            agent.acceleration = 30f;
            agent.angularSpeed = 720f;
            agent.radius = spec.Radius;
            agent.height = height;
            agent.stoppingDistance = spec.ProjectilePrefab != null ? 0f : spec.ContactRange * 0.6f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;

            AddVisual(go.transform, PrimitiveType.Capsule, spec.Body, new Vector3(0f, height * 0.5f, 0f), spec.BodyScale);
            AddVisual(go.transform, PrimitiveType.Cube, Mat("Accent"), new Vector3(0f, height * 0.7f, spec.Radius * 0.9f), new Vector3(spec.Radius * 1.2f, 0.15f, 0.15f)); // eyes

            var health = go.AddComponent<Health>();
            Set(health, "team", (int)Team.Enemy);
            Set(health, "maxHealth", spec.Health);
            go.AddComponent<Poolable>();
            go.AddComponent<HitFlash>();
            var enemy = go.AddComponent<Enemy>();
            Set(enemy, "contactDamage", spec.ContactDamage);
            Set(enemy, "contactRange", spec.ContactRange);

            if (spec.ProjectilePrefab != null)
            {
                AddVisual(go.transform, PrimitiveType.Cube, Mat("Accent"), new Vector3(0f, 1.1f, 0.5f), new Vector3(0.2f, 0.2f, 0.5f));
                var weapon = go.AddComponent<Weapon>();
                Set(weapon, "projectilePrefab", spec.ProjectilePrefab);
                Set(weapon, "muzzle", AddMuzzle(go.transform, new Vector3(0f, 1.1f, 0.85f)));
                Set(weapon, "team", (int)Team.Enemy);
                Set(weapon, "fireRate", 0.8f);
                Set(weapon, "damage", 12f);
                Set(weapon, "projectileSpeed", 13f);
                Set(weapon, "spreadDegrees", 2f);
                Set(enemy, "weapon", weapon);
            }

            SavePrefab(go, spec.Name);
        }

        static void BuildBulletPrefab(string name, Material mat, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<Collider>().isTrigger = true;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            go.AddComponent<Poolable>();
            Set(go.AddComponent<Projectile>(), "lifetime", 2f);
            SavePrefab(go, name);
        }

        // ---------------------------------------------------------------- Data

        static WaveSequence CreateWaveSequence()
        {
            Poolable chaser = LoadPrefab("Enemy_Chaser"), ranged = LoadPrefab("Enemy_Ranged"), tank = LoadPrefab("Enemy_Tank");
            static SpawnGroup G(Poolable prefab, int count, float interval, float delay = 0f) =>
                new() { enemyPrefab = prefab, count = count, interval = interval, delay = delay };
            static Wave W(params SpawnGroup[] groups) => new() { groups = new List<SpawnGroup>(groups) };

            var sequence = ScriptableObject.CreateInstance<WaveSequence>();
            sequence.waves = new List<Wave>
            {
                W(G(chaser, 6, 1.0f)),
                W(G(chaser, 10, 0.8f)),
                W(G(chaser, 8, 0.9f), G(ranged, 2, 3f, 2f)),
                W(G(chaser, 12, 0.6f), G(ranged, 3, 2.5f, 1f)),
                W(G(tank, 1, 1f), G(chaser, 12, 0.6f, 2f)),
                W(G(chaser, 15, 0.5f), G(ranged, 4, 2f, 2f), G(tank, 1, 1f, 5f)),
                W(G(chaser, 18, 0.45f), G(ranged, 5, 1.8f, 1f), G(tank, 2, 6f, 3f)),
                W(G(chaser, 22, 0.4f), G(ranged, 6, 1.5f, 1f), G(tank, 3, 5f, 2f)),
            };
            return SaveAsset(sequence, WavesPath);
        }

        static UpgradeDefinition[] CreateUpgrades(bool forceAll)
        {
            var specs = new (string file, string name, string desc, StatType stat, float amount, float weight, int maxStacks)[]
            {
                ("Damage", "Sharpened Rounds", "+25% damage", StatType.Damage, 0.25f, 1f, 0),
                ("FireRate", "Rapid Fire", "+20% fire rate", StatType.FireRate, 0.2f, 1f, 0),
                ("MoveSpeed", "Swift Boots", "+12% move speed", StatType.MoveSpeed, 0.12f, 1f, 5),
                ("MaxHealth", "Vitality", "+25 max HP and heal 25", StatType.MaxHealth, 25f, 1f, 0),
                ("DashCooldown", "Quick Step", "Dash cooldown 20% shorter", StatType.DashCooldown, 0.2f, 0.8f, 3),
                ("SplitShot", "Split Shot", "+1 projectile per shot", StatType.ExtraProjectiles, 1f, 0.6f, 4),
                ("Piercing", "Piercing Rounds", "Bullets pass through +1 enemy", StatType.Pierce, 1f, 0.6f, 3),
                ("Heal", "Field Medic", "Heal 40 HP", StatType.Heal, 40f, 0.8f, 0),
            };

            var result = new UpgradeDefinition[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                string path = $"{UpgradesDir}/{s.file}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
                if (existing != null && !forceAll) { result[i] = existing; continue; }

                var upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
                Set(upgrade, "displayName", s.name);
                Set(upgrade, "description", s.desc);
                Set(upgrade, "stat", (int)s.stat);
                Set(upgrade, "amount", s.amount);
                Set(upgrade, "weight", s.weight);
                Set(upgrade, "maxStacks", s.maxStacks);
                result[i] = SaveAsset(upgrade, path);
            }
            return result;
        }

        // ---------------------------------------------------------------- Helpers

        static Transform AddMuzzle(Transform parent, Vector3 localPosition)
        {
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(parent, false);
            muzzle.localPosition = localPosition;
            return muzzle;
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

        static bool PrefabExists(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{name}.prefab") != null;

        static Poolable LoadPrefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{name}.prefab").GetComponent<Poolable>();

        static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{name}.mat");

        static void SavePrefab(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabsDir}/{name}.prefab");
            Object.DestroyImmediate(go);
        }

        static T SaveAsset<T>(T asset, string path) where T : Object
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void CreateMaterial(string name, Color color, bool force, Color? emission = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && !force) return;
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
                case string s: prop.stringValue = s; break;
                case Vector3 v: prop.vector3Value = v; break;
                default: throw new ArgumentException($"Unsupported value type {value?.GetType()}");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetList(Object target, string field, IReadOnlyList<Object> values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field) ?? throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            prop.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
