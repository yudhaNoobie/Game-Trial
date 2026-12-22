using GameTrial.Core;
using UnityEngine;

namespace GameTrial.World
{
    public enum TimeOfDayPeriod
    {
        Day = 0,
        Sunset = 1,
        Night = 2
    }

    /// <summary>
    /// Cycles Day / Sunset / Night, driving the sun, ambient light, and night accent lights.
    /// Press T to step the period for quick testing.
    /// </summary>
    public sealed class DayNightController : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Light[] nightAccentLights;
        [SerializeField] bool autoCycle = true;
        [SerializeField] float periodDuration = 45f;
        [SerializeField] float blendDuration = 4f;
        [SerializeField] TimeOfDayPeriod startingPeriod = TimeOfDayPeriod.Day;

        [SerializeField] Color daySunColor = new Color(1f, 0.96f, 0.88f);
        [SerializeField] Color sunsetSunColor = new Color(1f, 0.55f, 0.32f);
        [SerializeField] Color nightSunColor = new Color(0.35f, 0.45f, 0.75f);
        [SerializeField] float dayIntensity = 1.15f;
        [SerializeField] float sunsetIntensity = 0.7f;
        [SerializeField] float nightIntensity = 0.12f;
        [SerializeField] Color dayAmbient = new Color(0.55f, 0.62f, 0.72f);
        [SerializeField] Color sunsetAmbient = new Color(0.55f, 0.32f, 0.28f);
        [SerializeField] Color nightAmbient = new Color(0.08f, 0.1f, 0.18f);
        [SerializeField] Vector3 dayEuler = new Vector3(50f, -30f, 0f);
        [SerializeField] Vector3 sunsetEuler = new Vector3(12f, -50f, 0f);
        [SerializeField] Vector3 nightEuler = new Vector3(-20f, -30f, 0f);

        TimeOfDayPeriod _current;
        TimeOfDayPeriod _target;
        float _periodTimer;
        float _blend;

        public TimeOfDayPeriod CurrentPeriod => _target;
        public bool IsNight => _target == TimeOfDayPeriod.Night;

        public void Configure(Light directional, Light[] accents)
        {
            sun = directional;
            nightAccentLights = accents;
        }

        void Start()
        {
            _current = startingPeriod;
            _target = startingPeriod;
            _blend = 1f;
            ApplyImmediate(_target);
        }

        void Update()
        {
            if (GameInput.Instance != null && GameInput.Instance.TimeTogglePressed)
            {
                CycleNext();
            }

            if (autoCycle)
            {
                _periodTimer += Time.deltaTime;
                if (_periodTimer >= periodDuration)
                {
                    _periodTimer = 0f;
                    CycleNext();
                }
            }

            if (_blend < 1f)
            {
                _blend = Mathf.MoveTowards(_blend, 1f, Time.deltaTime / Mathf.Max(0.01f, blendDuration));
                ApplyBlend(_current, _target, Smooth01(_blend));
                if (_blend >= 1f)
                {
                    _current = _target;
                }
            }
        }

        public void CycleNext()
        {
            TimeOfDayPeriod next = (TimeOfDayPeriod)(((int)_target + 1) % 3);
            SetPeriod(next);
        }

        public void SetPeriod(TimeOfDayPeriod period)
        {
            if (period == _target && _blend >= 1f)
            {
                return;
            }

            _current = _blend >= 1f ? _target : _current;
            _target = period;
            _blend = 0f;
            _periodTimer = 0f;
        }

        void ApplyImmediate(TimeOfDayPeriod period)
        {
            ApplyBlend(period, period, 1f);
        }

        void ApplyBlend(TimeOfDayPeriod from, TimeOfDayPeriod to, float t)
        {
            if (sun != null)
            {
                sun.color = Color.Lerp(SunColor(from), SunColor(to), t);
                sun.intensity = Mathf.Lerp(SunIntensity(from), SunIntensity(to), t);
                sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(SunEuler(from)), Quaternion.Euler(SunEuler(to)), t);
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(Ambient(from), Ambient(to), t);

            bool nightish = to == TimeOfDayPeriod.Night || (from == TimeOfDayPeriod.Night && t < 0.5f);
            float nightWeight = 0f;
            if (from == TimeOfDayPeriod.Night)
            {
                nightWeight = 1f - t;
            }

            if (to == TimeOfDayPeriod.Night)
            {
                nightWeight = t;
            }

            if (from == TimeOfDayPeriod.Night && to == TimeOfDayPeriod.Night)
            {
                nightWeight = 1f;
            }

            SetAccentLights(nightWeight > 0.15f || nightish && t > 0.85f, nightWeight);
        }

        void SetAccentLights(bool enabled, float weight)
        {
            if (nightAccentLights == null)
            {
                return;
            }

            for (int i = 0; i < nightAccentLights.Length; i++)
            {
                Light light = nightAccentLights[i];
                if (light == null)
                {
                    continue;
                }

                light.enabled = enabled || weight > 0.05f;
                light.intensity = Mathf.Lerp(0f, 2.4f, weight);
            }
        }

        Color SunColor(TimeOfDayPeriod period)
        {
            switch (period)
            {
                case TimeOfDayPeriod.Sunset: return sunsetSunColor;
                case TimeOfDayPeriod.Night: return nightSunColor;
                default: return daySunColor;
            }
        }

        float SunIntensity(TimeOfDayPeriod period)
        {
            switch (period)
            {
                case TimeOfDayPeriod.Sunset: return sunsetIntensity;
                case TimeOfDayPeriod.Night: return nightIntensity;
                default: return dayIntensity;
            }
        }

        Vector3 SunEuler(TimeOfDayPeriod period)
        {
            switch (period)
            {
                case TimeOfDayPeriod.Sunset: return sunsetEuler;
                case TimeOfDayPeriod.Night: return nightEuler;
                default: return dayEuler;
            }
        }

        Color Ambient(TimeOfDayPeriod period)
        {
            switch (period)
            {
                case TimeOfDayPeriod.Sunset: return sunsetAmbient;
                case TimeOfDayPeriod.Night: return nightAmbient;
                default: return dayAmbient;
            }
        }

        static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
