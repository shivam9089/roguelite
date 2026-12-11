using UnityEngine;

namespace Roguelite
{
    /// <summary>
    /// Smooth top-down follow plus trauma-based screen shake (shake = trauma², sampled from Perlin noise,
    /// as in Squirrel Eiserloh's "Math for Game Programmers: Juicing Your Cameras").
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        static CameraFollow instance;

        [SerializeField] Transform target;
        [SerializeField] Vector3 offset = new(0f, 18f, -10f);
        [SerializeField] float smoothTime = 0.12f;

        [Header("Shake")]
        [SerializeField] float maxShakeOffset = 0.6f;
        [SerializeField] float maxShakeRoll = 2.5f;
        [SerializeField] float traumaDecayPerSecond = 1.6f;
        [SerializeField] float noiseFrequency = 22f;

        Vector3 followPosition, velocity;
        Quaternion baseRotation;
        float noiseSeed;

        public float Trauma { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        /// <summary>Add 0..1 trauma. Respects the player's screen shake setting.</summary>
        public static void Shake(float trauma)
        {
            if (instance == null || !SaveSystem.Data.screenShake) return;
            instance.Trauma = Mathf.Clamp01(instance.Trauma + trauma);
        }

        void Awake()
        {
            instance = this;
            followPosition = transform.position;
            baseRotation = transform.rotation;
            noiseSeed = Random.value * 100f;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void LateUpdate()
        {
            if (target != null)
                followPosition = Vector3.SmoothDamp(followPosition, target.position + offset, ref velocity, smoothTime);

            Trauma = Mathf.Max(0f, Trauma - traumaDecayPerSecond * Time.deltaTime);
            float shake = Trauma * Trauma;
            float t = Time.time * noiseFrequency;

            Vector3 shakeOffset = new Vector3(Noise(0f, t), 0f, Noise(1f, t)) * (maxShakeOffset * shake);
            float roll = Noise(2f, t) * maxShakeRoll * shake;

            transform.SetPositionAndRotation(followPosition + shakeOffset, baseRotation * Quaternion.Euler(0f, 0f, roll));
        }

        float Noise(float channel, float t) => Mathf.PerlinNoise(noiseSeed + channel * 10f, t) * 2f - 1f;
    }
}
