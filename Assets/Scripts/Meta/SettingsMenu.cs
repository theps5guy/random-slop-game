using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HorrorTag.Core;

namespace HorrorTag.Meta
{
    /// Connect these fields to controls in a World Space or normal Unity Canvas.
    /// Settings are saved by the existing ComfortSettings and HorrorIntensity classes.
    public class SettingsMenu : MonoBehaviour
    {
        [Header("Dropdowns")]
        public TMP_Dropdown turnModeDropdown;
        public TMP_Dropdown horrorLevelDropdown;

        [Header("Sliders")]
        public Slider snapAngleSlider;
        public Slider smoothTurnSpeedSlider;
        public Slider jumpStrengthSlider;

        [Header("Toggle")]
        public Toggle vignetteToggle;

        bool loading;

        void OnEnable()
        {
            LoadValues();
            if (turnModeDropdown != null) turnModeDropdown.onValueChanged.AddListener(SetTurnMode);
            if (horrorLevelDropdown != null) horrorLevelDropdown.onValueChanged.AddListener(SetHorrorLevel);
            if (snapAngleSlider != null) snapAngleSlider.onValueChanged.AddListener(SetSnapAngle);
            if (smoothTurnSpeedSlider != null) smoothTurnSpeedSlider.onValueChanged.AddListener(SetSmoothSpeed);
            if (jumpStrengthSlider != null) jumpStrengthSlider.onValueChanged.AddListener(SetJumpStrength);
            if (vignetteToggle != null) vignetteToggle.onValueChanged.AddListener(SetVignette);
        }

        void OnDisable()
        {
            if (turnModeDropdown != null) turnModeDropdown.onValueChanged.RemoveListener(SetTurnMode);
            if (horrorLevelDropdown != null) horrorLevelDropdown.onValueChanged.RemoveListener(SetHorrorLevel);
            if (snapAngleSlider != null) snapAngleSlider.onValueChanged.RemoveListener(SetSnapAngle);
            if (smoothTurnSpeedSlider != null) smoothTurnSpeedSlider.onValueChanged.RemoveListener(SetSmoothSpeed);
            if (jumpStrengthSlider != null) jumpStrengthSlider.onValueChanged.RemoveListener(SetJumpStrength);
            if (vignetteToggle != null) vignetteToggle.onValueChanged.RemoveListener(SetVignette);
        }

        public void LoadValues()
        {
            loading = true;

            if (turnModeDropdown != null)
            {
                turnModeDropdown.ClearOptions();
                turnModeDropdown.AddOptions(new System.Collections.Generic.List<string> { "Snap Turn", "Smooth Turn", "Off" });
                turnModeDropdown.SetValueWithoutNotify((int)ComfortSettings.Turn);
            }

            if (horrorLevelDropdown != null)
            {
                horrorLevelDropdown.ClearOptions();
                horrorLevelDropdown.AddOptions(new System.Collections.Generic.List<string> { "Gentle", "Normal", "Intense" });
                horrorLevelDropdown.SetValueWithoutNotify((int)HorrorIntensity.Level);
            }

            if (snapAngleSlider != null)
            {
                snapAngleSlider.minValue = 15f;
                snapAngleSlider.maxValue = 90f;
                snapAngleSlider.SetValueWithoutNotify(ComfortSettings.SnapAngle);
            }

            if (smoothTurnSpeedSlider != null)
            {
                smoothTurnSpeedSlider.minValue = 30f;
                smoothTurnSpeedSlider.maxValue = 240f;
                smoothTurnSpeedSlider.SetValueWithoutNotify(ComfortSettings.SmoothTurnSpeed);
            }

            if (jumpStrengthSlider != null)
            {
                jumpStrengthSlider.minValue = 0.6f;
                jumpStrengthSlider.maxValue = 1.3f;
                jumpStrengthSlider.SetValueWithoutNotify(ComfortSettings.JumpStrength);
            }

            if (vignetteToggle != null)
                vignetteToggle.SetIsOnWithoutNotify(ComfortSettings.Vignette);

            loading = false;
        }

        void SetTurnMode(int value)
        {
            if (!loading) ComfortSettings.Turn = (TurnMode)Mathf.Clamp(value, 0, 2);
        }

        void SetHorrorLevel(int value)
        {
            if (!loading) HorrorIntensity.Level = (HorrorLevel)Mathf.Clamp(value, 0, 2);
        }

        void SetSnapAngle(float value) { if (!loading) ComfortSettings.SnapAngle = value; }
        void SetSmoothSpeed(float value) { if (!loading) ComfortSettings.SmoothTurnSpeed = value; }
        void SetJumpStrength(float value) { if (!loading) ComfortSettings.JumpStrength = value; }
        void SetVignette(bool value) { if (!loading) ComfortSettings.Vignette = value; }
    }
}