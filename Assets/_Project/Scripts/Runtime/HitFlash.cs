using UnityEngine;

namespace Roguelite
{
    /// <summary>Flashes all child renderers white when the attached Health is damaged.</summary>
    [RequireComponent(typeof(Health))]
    public class HitFlash : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] Color flashColor = Color.white;
        [SerializeField] float duration = 0.08f;

        Renderer[] renderers;
        MaterialPropertyBlock block;
        float flashUntil;
        bool flashing;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            GetComponent<Health>().Damaged += _ => { flashUntil = Time.time + duration; SetFlash(true); };
        }

        void OnDisable() => SetFlash(false);

        void Update()
        {
            if (flashing && Time.time >= flashUntil) SetFlash(false);
        }

        void SetFlash(bool on)
        {
            flashing = on;
            foreach (var r in renderers)
            {
                if (on) { block.SetColor(BaseColorId, flashColor); r.SetPropertyBlock(block); }
                else r.SetPropertyBlock(null);
            }
        }
    }
}
