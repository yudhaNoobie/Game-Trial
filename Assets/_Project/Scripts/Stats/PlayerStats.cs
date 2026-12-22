using System;
using UnityEngine;

namespace GameTrial.Stats
{
    /// <summary>
    /// Level, experience, segmented HP, and stamina with change events for the HUD.
    /// </summary>
    public sealed class PlayerStats : MonoBehaviour
    {
        [SerializeField] int level = 1;
        [SerializeField] int experience;
        [SerializeField] int experienceToNext = 100;
        [SerializeField] float maxHealth = 100f;
        [SerializeField] float health = 72f;
        [SerializeField] float maxStamina = 100f;
        [SerializeField] float stamina = 100f;
        [SerializeField] float staminaDrainPerSecond = 22f;
        [SerializeField] float staminaRegenPerSecond = 16f;
        [SerializeField] float staminaRegenDelay = 0.6f;
        [SerializeField] int healthSegments = 10;
        [SerializeField] int staminaSegments = 10;
        [SerializeField] int points;

        float _regenCooldown;

        public int Level => level;
        public int Experience => experience;
        public int ExperienceToNext => experienceToNext;
        public float Health => health;
        public float MaxHealth => maxHealth;
        public float Stamina => stamina;
        public float MaxStamina => maxStamina;
        public int HealthSegments => healthSegments;
        public int StaminaSegments => staminaSegments;
        public float HealthNormalized => maxHealth <= 0f ? 0f : Mathf.Clamp01(health / maxHealth);
        public float StaminaNormalized => maxStamina <= 0f ? 0f : Mathf.Clamp01(stamina / maxStamina);
        public float ExperienceNormalized => experienceToNext <= 0 ? 0f : Mathf.Clamp01(experience / (float)experienceToNext);
        public bool HasStamina => stamina > 1f;
        public int Points => points;

        public event Action StatsChanged;
        public event Action<int> LeveledUp;

        void Awake()
        {
            health = Mathf.Clamp(health, 0f, maxHealth);
            stamina = Mathf.Clamp(stamina, 0f, maxStamina);
            RecalculateExperienceRequirement();
        }

        void Update()
        {
            if (_regenCooldown > 0f)
            {
                _regenCooldown -= Time.deltaTime;
                return;
            }

            if (stamina < maxStamina)
            {
                stamina = Mathf.Min(maxStamina, stamina + staminaRegenPerSecond * Time.deltaTime);
                StatsChanged?.Invoke();
            }
        }

        public bool TrySpendStamina(float deltaTime)
        {
            float cost = staminaDrainPerSecond * deltaTime;
            if (stamina < cost)
            {
                return false;
            }

            stamina = Mathf.Max(0f, stamina - cost);
            _regenCooldown = staminaRegenDelay;
            StatsChanged?.Invoke();
            return stamina > 0f;
        }

        public void RestoreHealth(float amount)
        {
            health = Mathf.Clamp(health + Mathf.Max(0f, amount), 0f, maxHealth);
            StatsChanged?.Invoke();
        }

        public void RestoreFullHealth()
        {
            health = maxHealth;
            StatsChanged?.Invoke();
        }

        public void ApplyDamage(float amount)
        {
            health = Mathf.Clamp(health - Mathf.Max(0f, amount), 0f, maxHealth);
            StatsChanged?.Invoke();
        }

        public void AddPoints(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            points += amount;
            StatsChanged?.Invoke();
        }

        public void AddExperience(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            experience += amount;
            while (experience >= experienceToNext)
            {
                experience -= experienceToNext;
                level += 1;
                RecalculateExperienceRequirement();
                maxHealth += 8f;
                health = maxHealth;
                maxStamina += 4f;
                stamina = maxStamina;
                LeveledUp?.Invoke(level);
            }

            StatsChanged?.Invoke();
        }

        void RecalculateExperienceRequirement()
        {
            experienceToNext = Mathf.RoundToInt(100f * Mathf.Pow(level, 1.35f));
        }
    }
}
