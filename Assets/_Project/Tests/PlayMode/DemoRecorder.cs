using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Roguelite.Tests
{
    /// <summary>
    /// Not a test: a bot plays ~16 s of real waves while every frame is captured to Screenshots/demo/.
    /// Time.captureFramerate makes game time advance exactly 1/30 s per frame, so the footage is smooth
    /// however slowly frames are written. Tools/make_demo.sh turns the frames into a GIF and an MP4.
    /// </summary>
    [Explicit]
    public class DemoRecorder
    {
        const int Fps = 30;
        const float Seconds = 18f;

        [TearDown]
        public void Restore()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator RecordDemo()
        {
            const string dir = "Screenshots/demo";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);

            yield return SceneManager.LoadSceneAsync("Arena");
            CaptureUtil.RouteToTexture(1280, 720);
            Time.captureFramerate = Fps;
            yield return null;

            var player = Object.FindAnyObjectByType<PlayerController>();
            player.enabled = false; // the bot drives the character instead of input
            var controller = player.GetComponent<CharacterController>();
            var health = player.GetComponent<Health>();
            health.IsInvulnerable = true;
            var stats = player.GetComponent<PlayerStats>();
            stats.Apply(StatType.ExtraProjectiles, 1f);
            var weapon = player.GetComponent<Weapon>();
            var upgrades = Object.FindAnyObjectByType<UpgradeSystem>();

#if UNITY_EDITOR
            Poolable Load(string n) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{n}.prefab").GetComponent<Poolable>();
            var mix = new[] { Load("Enemy_Chaser"), Load("Enemy_Chaser"), Load("Enemy_Chaser"), Load("Enemy_Chaser"), Load("Enemy_Ranged"), Load("Enemy_Ranged"), Load("Enemy_Tank") };
#else
            Poolable[] mix = null;
#endif
            // Real waves keep running (so the upgrade screen appears); extra enemies keep the footage busy.
            void TopUp()
            {
                while (Enemy.Active.Count < 15)
                {
                    float a = Random.value * Mathf.PI * 2f;
                    var pos = new Vector3(Mathf.Cos(a) * 11f, 0f, Mathf.Sin(a) * 9f);
                    PoolRegistry.Spawn<Enemy>(mix[Random.Range(0, mix.Length)], pos, Quaternion.identity).Init(health);
                }
            }

            int frame = 0, offerFrames = 0;
            float angle = 0f;
            while (frame < Seconds * Fps)
            {
                if (upgrades.IsOffering)
                {
                    // Show the cards for a moment, then pick one (game is paused: timeScale 0).
                    if (++offerFrames > Fps * 1.2f) { upgrades.Choose(Random.Range(0, upgrades.CurrentOffer.Count)); offerFrames = 0; }
                }
                else
                {
                    if (frame > Fps * 2 && frame < Fps * 12 && frame % 10 == 0) TopUp(); // after the "WAVE 1" banner
                    if (frame == Fps * 13)
                    {
                        // Clear the arena so wave 1 completes and the upgrade cards appear in the footage.
                        foreach (var e in Enemy.Active.ToArray()) e.GetComponent<Health>().TakeDamage(9999f);
                    }
                    BotStep(player.transform, controller, weapon, ref angle);
                }

                yield return null;
                CaptureUtil.Save($"{dir}/frame_{frame++:0000}.png");
            }
        }

        /// <summary>Circle-strafe around the arena centre while aiming at the nearest enemy.</summary>
        static void BotStep(Transform player, CharacterController controller, Weapon weapon, ref float angle)
        {
            float dt = 1f / Fps;
            angle += dt * 0.55f;
            var goal = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 5f;
            var move = Vector3.ClampMagnitude(goal - player.position, 1f) * 6f;
            move.y = -2f;
            controller.Move(move * dt);

            Enemy nearest = null;
            float best = float.MaxValue;
            foreach (var e in Enemy.Active)
            {
                float d = (e.transform.position - player.position).sqrMagnitude;
                if (d < best) { best = d; nearest = e; }
            }
            if (nearest == null || best > 9f * 9f) return; // let crowds close in before shooting

            var aim = nearest.transform.position - player.position;
            aim.y = 0f;
            player.rotation = Quaternion.RotateTowards(player.rotation, Quaternion.LookRotation(aim), 720f * dt);
            weapon.TryFire();
        }
    }
}
