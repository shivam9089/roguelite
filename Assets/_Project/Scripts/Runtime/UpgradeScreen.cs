using UnityEngine;
using UnityEngine.InputSystem;

namespace Roguelite
{
    /// <summary>Placeholder IMGUI view for <see cref="UpgradeSystem"/>. Replaced by real UI in the week 5 polish pass.</summary>
    public class UpgradeScreen : MonoBehaviour
    {
        [SerializeField] UpgradeSystem upgradeSystem;

        GUIStyle titleStyle, cardTitleStyle, cardBodyStyle;

        void Update()
        {
            if (!upgradeSystem.IsOffering || Keyboard.current == null) return;
            if (Keyboard.current.digit1Key.wasPressedThisFrame) upgradeSystem.Choose(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame) upgradeSystem.Choose(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame) upgradeSystem.Choose(2);
        }

        void OnGUI()
        {
            if (!upgradeSystem.IsOffering) return;

            titleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            cardTitleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, wordWrap = true };
            cardBodyStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperCenter, wordWrap = true };

            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(0, Screen.height * 0.15f, Screen.width, 60), "Choose an upgrade", titleStyle);

            var offer = upgradeSystem.CurrentOffer;
            const float cardWidth = 260f, cardHeight = 220f, gap = 30f;
            float totalWidth = offer.Count * cardWidth + (offer.Count - 1) * gap;
            float x = (Screen.width - totalWidth) * 0.5f;
            float y = Screen.height * 0.5f - cardHeight * 0.5f;

            for (int i = 0; i < offer.Count; i++)
            {
                var rect = new Rect(x + i * (cardWidth + gap), y, cardWidth, cardHeight);
                upgradeSystem.Stacks.TryGetValue(offer[i], out int owned);
                if (GUI.Button(rect, GUIContent.none)) { upgradeSystem.Choose(i); return; }
                GUI.Label(new Rect(rect.x + 15, rect.y + 20, rect.width - 30, 70), $"[{i + 1}] {offer[i].DisplayName}", cardTitleStyle);
                GUI.Label(new Rect(rect.x + 15, rect.y + 90, rect.width - 30, 90), offer[i].Description, cardBodyStyle);
                if (owned > 0) GUI.Label(new Rect(rect.x + 15, rect.y + cardHeight - 40, rect.width - 30, 30), $"Owned: {owned}", cardBodyStyle);
            }
        }
    }
}
