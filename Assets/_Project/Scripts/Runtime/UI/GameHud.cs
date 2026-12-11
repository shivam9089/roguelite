using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Roguelite
{
    /// <summary>UI Toolkit view for the arena: HUD, wave banner, upgrade cards, pause and game over screens.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class GameHud : MonoBehaviour
    {
        [SerializeField] GameSession session;
        [SerializeField] WaveDirector waveDirector;
        [SerializeField] UpgradeSystem upgradeSystem;
        [SerializeField] PlayerController player;

        /// <summary>Upgrades this unlikely (or less) get the gold "rare" card style.</summary>
        const float RareWeight = 0.6f;

        Health playerHealth;
        VisualElement root, healthFill, dashFill, upgradePanel, upgradeCards, pausePanel, gameOverPanel;
        Label healthText, waveLabel, killsLabel, timeLabel, waveBanner, waveBannerSub, gameOverStats, gameOverBest, newBestLabel;
        Slider volumeSlider;

        public VisualElement Root => root;

        void Start()
        {
            playerHealth = player.GetComponent<Health>();
            root = GetComponent<UIDocument>().rootVisualElement;

            healthFill = root.Q("health-fill");
            healthText = root.Q<Label>("health-text");
            dashFill = root.Q("dash-fill");
            waveLabel = root.Q<Label>("wave-label");
            killsLabel = root.Q<Label>("kills-label");
            timeLabel = root.Q<Label>("time-label");
            waveBanner = root.Q<Label>("wave-banner");
            waveBannerSub = root.Q<Label>("wave-banner-sub");
            upgradePanel = root.Q("upgrade-panel");
            upgradeCards = root.Q("upgrade-cards");
            pausePanel = root.Q("pause-panel");
            gameOverPanel = root.Q("gameover-panel");
            gameOverStats = root.Q<Label>("gameover-stats");
            gameOverBest = root.Q<Label>("gameover-best");
            newBestLabel = root.Q<Label>("new-best");
            volumeSlider = root.Q<Slider>("volume-slider");

            Bind("resume-button", session.TogglePause);
            Bind("pause-restart-button", session.Restart);
            Bind("pause-menu-button", session.QuitToMenu);
            Bind("gameover-restart-button", session.Restart);
            Bind("gameover-menu-button", session.QuitToMenu);

            volumeSlider.value = AudioManager.Volume;
            volumeSlider.RegisterValueChangedCallback(e => AudioManager.Volume = e.newValue);
            var shakeToggle = root.Q<Toggle>("shake-toggle");
            shakeToggle.value = SaveSystem.Data.screenShake;
            shakeToggle.RegisterValueChangedCallback(e => SaveSystem.Data.screenShake = e.newValue);

            upgradeSystem.OfferChanged += RefreshUpgrades;
            session.PauseChanged += OnPauseChanged;
            session.GameOver += ShowGameOver;
            RefreshUpgrades();
        }

        void OnDestroy()
        {
            upgradeSystem.OfferChanged -= RefreshUpgrades;
            session.PauseChanged -= OnPauseChanged;
            session.GameOver -= ShowGameOver;
        }

        void Bind(string buttonName, System.Action action)
        {
            root.Q<Button>(buttonName).clicked += () =>
            {
                AudioManager.Play(SoundId.UiClick);
                action();
            };
        }

        void Update()
        {
            if (root == null) return;

            float hpPercent = playerHealth.Max > 0f ? playerHealth.Current / playerHealth.Max : 0f;
            healthFill.style.width = Length.Percent(hpPercent * 100f);
            healthFill.EnableInClassList("health-fill--low", hpPercent < 0.3f);
            healthText.text = $"{Mathf.CeilToInt(playerHealth.Current)} / {Mathf.CeilToInt(playerHealth.Max)}";

            float dashReady = player.DashCooldownTotal > 0f ? 1f - player.DashCooldownRemaining / player.DashCooldownTotal : 1f;
            dashFill.style.width = Length.Percent(dashReady * 100f);
            dashFill.EnableInClassList("dash-fill--ready", dashReady >= 1f);

            waveLabel.text = $"WAVE {waveDirector.WaveNumber}";
            killsLabel.text = $"{session.Kills} kills";
            timeLabel.text = FormatTime(session.TimeSurvived);

            bool showBanner = waveDirector.IntermissionRemaining > 0f && !session.IsGameOver;
            SetVisible(waveBanner, showBanner);
            SetVisible(waveBannerSub, showBanner);
            if (showBanner)
            {
                waveBanner.text = $"WAVE {waveDirector.WaveNumber}";
                waveBannerSub.text = $"starting in {waveDirector.IntermissionRemaining:0.0}";
            }

            if (upgradeSystem.IsOffering && Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) upgradeSystem.Choose(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) upgradeSystem.Choose(1);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) upgradeSystem.Choose(2);
            }
        }

        void RefreshUpgrades()
        {
            SetVisible(upgradePanel, upgradeSystem.IsOffering);
            upgradeCards.Clear();
            var offer = upgradeSystem.CurrentOffer;
            for (int i = 0; i < offer.Count; i++)
            {
                int index = i;
                var upgrade = offer[i];
                upgradeSystem.Stacks.TryGetValue(upgrade, out int owned);

                var card = new Button(() => upgradeSystem.Choose(index)) { name = $"upgrade-card-{i}" };
                card.AddToClassList("card");
                bool rare = upgrade.Weight <= RareWeight;
                if (rare) card.AddToClassList("card--rare");
                card.Add(Label($"{i + 1}", "card__key"));
                card.Add(Label(upgrade.DisplayName, "card__title"));
                card.Add(Label(upgrade.Description, "card__body"));
                card.Add(Label(owned > 0 ? $"Owned: {owned}" : rare ? "RARE" : " ", "card__footer"));
                upgradeCards.Add(card);
            }
        }

        void OnPauseChanged(bool paused)
        {
            SetVisible(pausePanel, paused);
            if (paused) volumeSlider.value = AudioManager.Volume;
        }

        void ShowGameOver()
        {
            SetVisible(gameOverPanel, true);
            var save = SaveSystem.Data;
            gameOverStats.text = $"Wave {session.WaveReached}   ·   {session.Kills} kills   ·   {FormatTime(session.TimeSurvived)}";
            gameOverBest.text = $"Best: wave {save.bestWave}, {save.bestKills} kills   ·   Runs: {save.totalRuns}";
            SetVisible(newBestLabel, session.IsNewBest);
        }

        static Label Label(string text, string cssClass)
        {
            var label = new Label(text);
            label.AddToClassList(cssClass);
            return label;
        }

        static void SetVisible(VisualElement element, bool visible) => element.EnableInClassList("hidden", !visible);

        static string FormatTime(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";
    }
}
