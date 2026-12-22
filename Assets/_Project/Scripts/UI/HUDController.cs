using GameTrial.Core;
using GameTrial.Quest;
using GameTrial.Stats;
using GameTrial.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameTrial.UI
{
    /// <summary>
    /// Bottom-left vitals, top-left hotbar, top-right objective tracker, and minimap hook.
    /// </summary>
    public sealed class HUDController : MonoBehaviour
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] ObjectiveManager objectives;
        [SerializeField] DayNightController dayNight;
        [SerializeField] TMP_Text levelLabel;
        [SerializeField] TMP_Text hpLabel;
        [SerializeField] TMP_Text staminaLabel;
        [SerializeField] Image expFill;
        [SerializeField] Image hpFill;
        [SerializeField] Image staminaFill;
        [SerializeField] RawImage minimapImage;
        [SerializeField] Camera minimapCamera;
        [SerializeField] RenderTexture minimapTexture;
        [SerializeField] TMP_Text objectiveTitle;
        [SerializeField] TMP_Text objectiveBody;
        [SerializeField] Image portraitSlot;
        [SerializeField] Image[] hotbarSlots;
        [SerializeField] Image[] hotbarHighlights;
        [SerializeField] TMP_Text timeOfDayLabel;
        [SerializeField] Color hotbarIdle = new Color(0.12f, 0.14f, 0.2f, 0.85f);
        [SerializeField] Color hotbarSelected = new Color(0.95f, 0.78f, 0.35f, 0.95f);

        int _selectedHotbar;

        public void Configure(
            PlayerStats playerStats,
            ObjectiveManager objectiveManager,
            DayNightController timeController,
            TMP_Text level,
            TMP_Text hp,
            TMP_Text stamina,
            Image exp,
            Image hpBar,
            Image staminaBar,
            RawImage minimap,
            Camera mapCamera,
            RenderTexture mapTexture,
            TMP_Text title,
            TMP_Text body,
            Image portrait,
            Image[] slots,
            Image[] highlights,
            TMP_Text timeLabel)
        {
            stats = playerStats;
            objectives = objectiveManager;
            dayNight = timeController;
            levelLabel = level;
            hpLabel = hp;
            staminaLabel = stamina;
            expFill = exp;
            hpFill = hpBar;
            staminaFill = staminaBar;
            minimapImage = minimap;
            minimapCamera = mapCamera;
            minimapTexture = mapTexture;
            objectiveTitle = title;
            objectiveBody = body;
            portraitSlot = portrait;
            hotbarSlots = slots;
            hotbarHighlights = highlights;
            timeOfDayLabel = timeLabel;
            BindMinimap();
            RefreshAll();
        }

        void OnEnable()
        {
            if (stats != null)
            {
                stats.StatsChanged += RefreshVitals;
                stats.LeveledUp += HandleLevelUp;
            }

            if (objectives != null)
            {
                objectives.ObjectiveChanged += RefreshObjective;
            }
        }

        void Start()
        {
            BindMinimap();
            RefreshAll();
            SelectHotbar(0);
        }

        void OnDisable()
        {
            if (stats != null)
            {
                stats.StatsChanged -= RefreshVitals;
                stats.LeveledUp -= HandleLevelUp;
            }

            if (objectives != null)
            {
                objectives.ObjectiveChanged -= RefreshObjective;
            }
        }

        void Update()
        {
            RefreshVitals();
            RefreshTimeOfDay();

            if (GameInput.Instance != null && GameInput.Instance.HotbarPressedIndex >= 0)
            {
                SelectHotbar(GameInput.Instance.HotbarPressedIndex);
            }
        }

        void BindMinimap()
        {
            if (minimapCamera != null && minimapTexture != null)
            {
                minimapCamera.targetTexture = minimapTexture;
            }

            if (minimapImage != null && minimapTexture != null)
            {
                minimapImage.texture = minimapTexture;
            }
        }

        void RefreshAll()
        {
            RefreshVitals();
            RefreshObjective();
            RefreshTimeOfDay();
        }

        void RefreshVitals()
        {
            if (stats == null)
            {
                return;
            }

            if (levelLabel != null)
            {
                levelLabel.text = "Lv " + stats.Level;
            }

            if (hpLabel != null)
            {
                hpLabel.text = Mathf.CeilToInt(stats.Health) + " / " + Mathf.CeilToInt(stats.MaxHealth);
            }

            if (staminaLabel != null)
            {
                staminaLabel.text = "STA " + Mathf.CeilToInt(stats.Stamina);
            }

            SetFill(expFill, stats.ExperienceNormalized);
            SetFill(hpFill, stats.HealthNormalized);
            SetFill(staminaFill, stats.StaminaNormalized);
        }

        void RefreshObjective()
        {
            if (objectives == null)
            {
                return;
            }

            if (objectiveTitle != null)
            {
                objectiveTitle.text = objectives.Objective != null ? objectives.Objective.title : "Objective";
            }

            if (objectiveBody != null)
            {
                objectiveBody.text = objectives.ActiveText;
            }
        }

        void RefreshTimeOfDay()
        {
            if (timeOfDayLabel == null || dayNight == null)
            {
                return;
            }

            timeOfDayLabel.text = dayNight.CurrentPeriod + "  [T]";
        }

        void HandleLevelUp(int newLevel)
        {
            RefreshVitals();
        }

        void SelectHotbar(int index)
        {
            _selectedHotbar = Mathf.Clamp(index, 0, 9);
            if (hotbarHighlights == null)
            {
                return;
            }

            for (int i = 0; i < hotbarHighlights.Length; i++)
            {
                if (hotbarHighlights[i] != null)
                {
                    hotbarHighlights[i].enabled = i == _selectedHotbar;
                    hotbarHighlights[i].color = hotbarSelected;
                }

                if (hotbarSlots != null && i < hotbarSlots.Length && hotbarSlots[i] != null)
                {
                    hotbarSlots[i].color = i == _selectedHotbar ? Color.Lerp(hotbarIdle, hotbarSelected, 0.35f) : hotbarIdle;
                }
            }
        }

        static void SetFill(Image image, float normalized)
        {
            if (image == null)
            {
                return;
            }

            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillAmount = Mathf.Clamp01(normalized);
        }
    }
}
