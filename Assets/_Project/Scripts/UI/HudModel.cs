using System;
using UnityEngine;

namespace BuildingGame.UI
{
    /// <summary>
    /// Plain view data for the HUD. No UnityEngine.UIElements types, no
    /// MonoBehaviours: the controller writes values here, the view reads them,
    /// and nothing else in the game needs to know a HUD exists.
    ///
    /// Setters are cheap no-ops when the value did not change, so the controller
    /// can refresh every frame without rebuilding the tree.
    /// </summary>
    public class HudModel
    {
        /// <summary>Raised once per batch of changes, not once per field.</summary>
        public event Action Changed;

        private float cash;
        private int day;
        private string seasonName = "-";
        private int stars;
        private float pierogiPerSecond;
        private string toolName = "Empty hands";
        private string toolQuality = string.Empty;
        private int carryUnits;
        private int carryCapacity;
        private string prompt = string.Empty;
        private float holdProgress01;

        public float Cash
        {
            get => cash;
            set => Set(ref cash, value);
        }

        public int Day
        {
            get => day;
            set => Set(ref day, value);
        }

        public string SeasonName
        {
            get => seasonName;
            set => Set(ref seasonName, value);
        }

        /// <summary>0..5. Dashes when the property has not been inspected yet.</summary>
        public int Stars
        {
            get => stars;
            set => Set(ref stars, value);
        }

        public float PierogiPerSecond
        {
            get => pierogiPerSecond;
            set => Set(ref pierogiPerSecond, value);
        }

        public string ToolName
        {
            get => toolName;
            set => Set(ref toolName, value);
        }

        public string ToolQuality
        {
            get => toolQuality;
            set => Set(ref toolQuality, value);
        }

        public int CarryUnits
        {
            get => carryUnits;
            set => Set(ref carryUnits, value);
        }

        public int CarryCapacity
        {
            get => carryCapacity;
            set => Set(ref carryCapacity, value);
        }

        /// <summary>The interactor's contextual line, unchanged from IInteractable.</summary>
        public string Prompt
        {
            get => prompt;
            set => Set(ref prompt, value);
        }

        /// <summary>0..1 hold-to-work progress, drawn as a hairline under the prompt.</summary>
        public float HoldProgress01
        {
            get => holdProgress01;
            set => Set(ref holdProgress01, value);
        }

        public float CarryFraction =>
            carryCapacity <= 0 ? 0f : Mathf.Clamp01(carryUnits / (float)carryCapacity);

        private void Set<T>(ref T field, T value)
        {
            if (Equals(field, value)) return;

            field = value;
            Changed?.Invoke();
        }
    }
}
