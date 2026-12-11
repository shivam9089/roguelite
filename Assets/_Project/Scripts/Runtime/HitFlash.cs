using UnityEngine;

namespace Roguelite
{
    /// <summary>
    /// Drives the ToonLit shader's _FlashAmount on all child renderers when Health is damaged,
    /// fading out smoothly. Uses a MaterialPropertyBlock so materials aren't duplicated.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class HitFlash : MonoBehaviour
    {
        static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

        [SerializeField] float duration = 0.12f;

        Renderer[] renderers;
        MaterialPropertyBlock block;
        float amount;

        public float CurrentAmount => amount;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            GetComponent<Health>().Damaged += _ => amount = 1f;
        }

        void OnDisable()
        {
            amount = 0f;
            Apply();
        }

        void Update()
        {
            if (amount <= 0f) return;
            amount = Mathf.Max(0f, amount - Time.deltaTime / duration);
            Apply();
        }

        void Apply()
        {
            block.SetFloat(FlashAmountId, amount);
            foreach (var r in renderers) r.SetPropertyBlock(block);
        }
    }
}
