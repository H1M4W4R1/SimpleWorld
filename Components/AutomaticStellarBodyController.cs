using System;
using Systems.SimpleCore.Timing;
using Systems.SimpleWorld.Data;
using Systems.SimpleWorld.Utility;
using UnityEngine;

namespace Systems.SimpleWorld.Components
{
    /// <summary>
    ///     Advances a simulated day and applies calculated sun and moon positions.
    /// </summary>
    public sealed class AutomaticStellarBodyController : MonoBehaviour
    {
        [SerializeField] private WorldSun _sun;
        [SerializeField] private WorldMoon _moon;
        [SerializeField, Range(-90f, 90f)] private float _latitude;
        [SerializeField, Range(-180f, 180f)] private float _longitude;
        [SerializeField, Min(0.01f)] private float _dayDurationSeconds = 120f;
        [SerializeField] private bool _useSystemTime = true;
        [SerializeField] private bool _controlRenderSettingsSun = true;

        private DateTime _currentDateTime;
        private bool _hasDateTime;
        private Light _previousRenderSettingsSun;
        private bool _hasRenderSettingsSunOverride;

        public WorldSun Sun { get => _sun; set => _sun = value; }
        public WorldMoon Moon { get => _moon; set => _moon = value; }
        public float Latitude { get => _latitude; set => _latitude = Mathf.Clamp(value, -90f, 90f); }
        public float Longitude { get => _longitude; set => _longitude = Mathf.Clamp(value, -180f, 180f); }
        public float DayDurationSeconds { get => _dayDurationSeconds; set => _dayDurationSeconds = Mathf.Max(0.01f, value); }
        public bool UseSystemTime { get => _useSystemTime; set => _useSystemTime = value; }
        public bool ControlRenderSettingsSun
        {
            get => _controlRenderSettingsSun;
            set
            {
                if (_controlRenderSettingsSun == value) return;
                if (!value) RestoreRenderSettingsSun();
                _controlRenderSettingsSun = value;
                if (_controlRenderSettingsSun && isActiveAndEnabled) ApplyRenderSettingsSun();
            }
        }
        public DateTime CurrentDateTime => _currentDateTime;

        private void Awake()
        {
            _currentDateTime = DateTime.UtcNow;
            _hasDateTime = true;
        }

        private void OnEnable()
        {
            TickSystem.RegisterHandler(OnTick);
            UpdateWorld(0f);
        }

        private void OnDisable()
        {
            TickSystem.UnregisterHandler(OnTick);
            RestoreRenderSettingsSun();
        }

        public void SetDateTime(DateTime dateTime)
        {
            _currentDateTime = dateTime;
            _hasDateTime = true;
            UpdateWorld(0f);
        }

        public void UpdateWorld(float deltaTimeSeconds)
        {
            if (deltaTimeSeconds < 0f) return;
            if (!_hasDateTime) SetDateTime(DateTime.UtcNow);
            if (_useSystemTime)
                _currentDateTime = DateTime.UtcNow;
            else if (deltaTimeSeconds > 0f)
                _currentDateTime = _currentDateTime.AddSeconds(deltaTimeSeconds * 86400d / _dayDurationSeconds);

            if (!_sun || !_moon)
            {
                Debug.LogError("[AutomaticStellarBodyController] Both WorldSun and WorldMoon references are required.", this);
                return;
            }

            StellarBodyPosition sunPosition = WorldAPI.CalculateSunPosition(
                _latitude, _longitude, _currentDateTime);
            StellarBodyPosition moonPosition = WorldAPI.CalculateMoonPosition(
                _latitude, _longitude, _currentDateTime);
            _sun.ApplyPosition(sunPosition);
            _moon.ApplyPosition(moonPosition);
            ApplyRenderSettingsSun();
            Color stellarColor = WorldAPI.CalculateStellarEffectColor(sunPosition, moonPosition);
            _sun.ApplyLighting(Color.white, WorldAPI.CalculateSunLightIntensity(sunPosition.elevation));
            _moon.ApplyLighting(Color.white, WorldAPI.CalculateMoonLightIntensity(moonPosition.elevation));
            Shader.SetGlobalColor(WorldAPI.WORLD_TINT_SHADER_PROPERTY, stellarColor);
        }

        private void OnTick(float deltaTimeSeconds)
        {
            UpdateWorld(deltaTimeSeconds);
        }

        private void ApplyRenderSettingsSun()
        {
            if (!_controlRenderSettingsSun || !_sun) return;

            Light sunLight = _sun.SunLight;
            if (!sunLight) return;

            if (!_hasRenderSettingsSunOverride)
            {
                _previousRenderSettingsSun = RenderSettings.sun;
                _hasRenderSettingsSunOverride = true;
            }

            if (RenderSettings.sun == sunLight) return;
            RenderSettings.sun = sunLight;
        }

        private void RestoreRenderSettingsSun()
        {
            if (!_hasRenderSettingsSunOverride) return;

            Light sunLight = null;
            if (_sun) sunLight = _sun.SunLight;
            if (RenderSettings.sun == sunLight) RenderSettings.sun = _previousRenderSettingsSun;

            _previousRenderSettingsSun = null;
            _hasRenderSettingsSunOverride = false;
        }
    }
}
