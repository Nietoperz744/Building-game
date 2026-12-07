using System;
using BuildingGame.Tools;
using UnityEngine;

namespace BuildingGame.Player
{
    /// <summary>
    /// The player's tools, one per number key, with the mouse wheel as a quick
    /// cycle. An empty slot is skipped by the wheel, so a short belt still feels
    /// like a full one.
    ///
    /// Nothing here knows about input: <see cref="PlayerInputDriver"/> calls
    /// <see cref="Select"/> and <see cref="Cycle"/>, and the interactor is told
    /// which tool is held.
    /// </summary>
    public class ToolBelt : MonoBehaviour
    {
        public const int SlotCount = 9;

        [SerializeField] private ToolDefinition[] slots = new ToolDefinition[SlotCount];
        [SerializeField] private int selectedIndex;

        public event Action<ToolDefinition> SelectionChanged;

        public int SelectedIndex => selectedIndex;
        public ToolDefinition[] Slots => slots;

        public ToolDefinition HeldTool
        {
            get
            {
                if (slots == null || selectedIndex < 0 || selectedIndex >= slots.Length) return null;
                return slots[selectedIndex];
            }
        }

        private void Awake()
        {
            if (slots == null || slots.Length != SlotCount)
            {
                var resized = new ToolDefinition[SlotCount];
                if (slots != null)
                {
                    for (int i = 0; i < slots.Length && i < SlotCount; i++) resized[i] = slots[i];
                }

                slots = resized;
            }

            selectedIndex = Mathf.Clamp(selectedIndex, 0, SlotCount - 1);
        }

        /// <summary>Used by the greybox builder and by save/load.</summary>
        public void Configure(ToolDefinition[] tools)
        {
            slots = new ToolDefinition[SlotCount];

            if (tools != null)
            {
                for (int i = 0; i < tools.Length && i < SlotCount; i++) slots[i] = tools[i];
            }

            selectedIndex = 0;
            SelectionChanged?.Invoke(HeldTool);
        }

        public ToolDefinition GetSlot(int index)
        {
            if (slots == null || index < 0 || index >= slots.Length) return null;
            return slots[index];
        }

        public void Assign(ToolDefinition tool, int index)
        {
            if (slots == null || index < 0 || index >= slots.Length) return;

            slots[index] = tool;
            if (index == selectedIndex) SelectionChanged?.Invoke(HeldTool);
        }

        public void Select(int index)
        {
            if (slots == null || index < 0 || index >= slots.Length) return;
            if (selectedIndex == index) return;

            selectedIndex = index;
            SelectionChanged?.Invoke(HeldTool);
        }

        /// <summary>Wheel cycle. Skips empty slots and wraps in both directions.</summary>
        public void Cycle(int direction)
        {
            if (slots == null || slots.Length == 0 || direction == 0) return;

            int count = slots.Length;
            for (int step = 1; step <= count; step++)
            {
                int index = ((selectedIndex + direction * step) % count + count) % count;
                if (slots[index] == null) continue;

                selectedIndex = index;
                SelectionChanged?.Invoke(HeldTool);
                return;
            }
        }
    }
}
