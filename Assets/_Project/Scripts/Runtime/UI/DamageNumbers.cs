using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Roguelite
{
    /// <summary>Floating damage numbers drawn with UI Toolkit: world position projected onto the HUD panel each frame.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DamageNumbers : MonoBehaviour
    {
        [SerializeField] float lifetime = 0.6f;
        [SerializeField] float riseHeight = 1.4f;
        [SerializeField] int maxNumbers = 60;

        class Number
        {
            public Label Label;
            public Vector3 WorldPosition;
            public float Age;
        }

        readonly List<Number> active = new();
        readonly Stack<Number> free = new();

        // Damage values repeat constantly; caching their strings avoids an allocation per hit.
        static readonly Dictionary<int, string> TextCache = new();
        VisualElement layer;
        Camera cam;

        public int ActiveCount => active.Count;
        public VisualElement Layer => layer;

        void Start()
        {
            cam = Camera.main;
            layer = GetComponent<UIDocument>().rootVisualElement.Q("damage-layer");
        }

        void OnEnable() => Health.AnyDamaged += OnDamaged;
        void OnDisable() => Health.AnyDamaged -= OnDamaged;

        void OnDamaged(Health health, float amount)
        {
            if (layer == null) return;
            if (active.Count >= maxNumbers) Recycle(0);

            var number = free.Count > 0 ? free.Pop() : new Number { Label = CreateLabel() };
            int value = Mathf.RoundToInt(amount);
            if (!TextCache.TryGetValue(value, out string text)) TextCache[value] = text = value.ToString();
            number.Label.text = text;
            number.Label.EnableInClassList("damage-number--player", health.Team == Team.Player);
            number.Label.style.display = DisplayStyle.Flex;

            // Small random spread so rapid hits don't stack on one pixel.
            var jitter = new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.3f, 0.3f));
            number.WorldPosition = health.transform.position + Vector3.up * 2.2f + jitter;
            number.Age = 0f;
            active.Add(number);
        }

        Label CreateLabel()
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList("damage-number");
            layer.Add(label);
            return label;
        }

        void LateUpdate()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var n = active[i];
                n.Age += Time.deltaTime;
                float t = n.Age / lifetime;
                if (t >= 1f) { Recycle(i); continue; }

                Vector3 world = n.WorldPosition + Vector3.up * (riseHeight * EaseOut(t));
                // Project via viewport (0-1) and scale to the full-screen layer, so it is correct for any
                // resolution, panel scale mode or render target (RuntimePanelUtils relies on Screen size).
                Vector3 viewport = cam.WorldToViewportPoint(world);
                n.Label.style.left = viewport.x * layer.layout.width;
                n.Label.style.top = (1f - viewport.y) * layer.layout.height;
                n.Label.visible = viewport.z > 0f;
                n.Label.style.opacity = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                float pop = t < 0.15f ? Mathf.Lerp(1.6f, 1f, t / 0.15f) : 1f;
                n.Label.style.scale = new Scale(new Vector2(pop, pop));
            }
        }

        void Recycle(int index)
        {
            var number = active[index];
            number.Label.style.display = DisplayStyle.None;
            free.Push(number);
            active.RemoveAt(index);
        }

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
