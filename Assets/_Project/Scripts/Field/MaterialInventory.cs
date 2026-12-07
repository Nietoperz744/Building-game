using System;
using System.Collections.Generic;
using UnityEngine;

namespace BuildingGame.Field
{
    [Serializable]
    public struct MaterialStack
    {
        public string MaterialId;
        public int Amount;

        public MaterialStack(string materialId, int amount)
        {
            MaterialId = materialId;
            Amount = amount;
        }
    }

    /// <summary>
    /// The player's carried materials. Kept deliberately dumb: a dictionary of
    /// ids to counts, plus an event. Carry capacity arrives with the wheelbarrow
    /// and trailer, it is not implemented here yet.
    ///
    /// Material ids match the drops in <see cref="ClearablePatch"/>:
    /// "wood", "planks", "branches", "stone", "bricks", "scrap", "gravel",
    /// "mulch", "flowers".
    /// </summary>
    public class MaterialInventory : MonoBehaviour
    {
        [SerializeField] private List<MaterialStack> stacks = new List<MaterialStack>();

        /// <summary>Raised whenever any material count changes (for the HUD).</summary>
        public event Action Changed;

        private void Awake()
        {
            if (stacks == null) stacks = new List<MaterialStack>();
        }

        public int Get(string materialId)
        {
            var stack = stacks.Find(s => s.MaterialId == materialId);
            return stack.Amount;
        }

        public void Add(string materialId, int amount)
        {
            if (string.IsNullOrEmpty(materialId) || amount <= 0) return;

            int index = stacks.FindIndex(s => s.MaterialId == materialId);
            if (index >= 0)
            {
                var stack = stacks[index];
                stack.Amount += amount;
                stacks[index] = stack;
            }
            else
            {
                stacks.Add(new MaterialStack(materialId, amount));
            }

            Changed?.Invoke();
        }

        public bool TrySpend(string materialId, int amount)
        {
            if (amount <= 0) return true;

            int index = stacks.FindIndex(s => s.MaterialId == materialId);
            if (index < 0) return false;

            var stack = stacks[index];
            if (stack.Amount < amount) return false;

            stack.Amount -= amount;
            stacks[index] = stack;
            Changed?.Invoke();
            return true;
        }

        public IReadOnlyList<MaterialStack> Stacks => stacks;

        /// <summary>Everything carried, in units. Feeds the HUD carry bar.</summary>
        public int Total
        {
            get
            {
                int total = 0;
                for (int i = 0; i < stacks.Count; i++) total += stacks[i].Amount;
                return total;
            }
        }
    }
}
