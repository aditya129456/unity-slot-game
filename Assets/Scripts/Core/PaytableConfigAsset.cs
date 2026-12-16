using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>
    /// Unity ScriptableObject wrapper around symbol visuals, weights, and paytable multipliers.
    /// Allows designers to tune odds and art directly in the Unity Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "PaytableConfig", menuName = "Slot Game/Paytable Config")]
    public class PaytableConfigAsset : ScriptableObject
    {
        [Serializable]
        public class SymbolEntry
        {
            public SymbolType type;
            public string displayName;
            public Sprite sprite;
            [Min(1)] public int weight = 10;
            [Min(0)] public int threeOfAKindMultiplier = 5;
            public bool isWild;
            public Color accentColor = Color.yellow;
        }

        [Header("Symbols & Weights")]
        [SerializeField] private List<SymbolEntry> symbols = new List<SymbolEntry>();

        [Header("Betting & Economy")]
        [SerializeField] private int startingCredits = PlayerWallet.DefaultStartingCredits;
        [SerializeField] private int[] betTiers = new[] { 10, 25, 50, 100 };

        public IReadOnlyList<SymbolEntry> Symbols => symbols;
        public int StartingCredits => startingCredits;
        public int[] BetTiers => betTiers;

        public Sprite GetSprite(SymbolType type)
        {
            for (int i = 0; i < symbols.Count; i++)
            {
                if (symbols[i].type == type)
                {
                    return symbols[i].sprite;
                }
            }
            return null;
        }

        public Color GetAccentColor(SymbolType type)
        {
            for (int i = 0; i < symbols.Count; i++)
            {
                if (symbols[i].type == type)
                {
                    return symbols[i].accentColor;
                }
            }
            return Color.white;
        }

        public List<SymbolDefinition> ToDefinitions()
        {
            if (symbols == null || symbols.Count == 0)
            {
                return PaytableEvaluator.CreateDefaultDefinitions();
            }

            var list = new List<SymbolDefinition>(symbols.Count);
            for (int i = 0; i < symbols.Count; i++)
            {
                SymbolEntry e = symbols[i];
                list.Add(new SymbolDefinition(e.type, e.displayName, e.weight, e.threeOfAKindMultiplier, e.isWild));
            }
            return list;
        }

        public void PopulateDefaultsIfEmpty(Func<SymbolType, Sprite> spriteResolver = null)
        {
            if (symbols != null && symbols.Count > 0)
            {
                return;
            }

            symbols = new List<SymbolEntry>
            {
                new SymbolEntry
                {
                    type = SymbolType.Cherry,
                    displayName = "Cherry",
                    weight = 36,
                    threeOfAKindMultiplier = 4,
                    isWild = false,
                    accentColor = new Color(0.95f, 0.28f, 0.28f),
                    sprite = spriteResolver != null ? spriteResolver(SymbolType.Cherry) : null
                },
                new SymbolEntry
                {
                    type = SymbolType.Bell,
                    displayName = "Golden Bell",
                    weight = 28,
                    threeOfAKindMultiplier = 6,
                    isWild = false,
                    accentColor = new Color(1f, 0.82f, 0.25f),
                    sprite = spriteResolver != null ? spriteResolver(SymbolType.Bell) : null
                },
                new SymbolEntry
                {
                    type = SymbolType.TripleBar,
                    displayName = "Triple BAR",
                    weight = 20,
                    threeOfAKindMultiplier = 10,
                    isWild = false,
                    accentColor = new Color(0.75f, 0.88f, 1f),
                    sprite = spriteResolver != null ? spriteResolver(SymbolType.TripleBar) : null
                },
                new SymbolEntry
                {
                    type = SymbolType.Seven,
                    displayName = "Lucky 7",
                    weight = 11,
                    threeOfAKindMultiplier = 25,
                    isWild = false,
                    accentColor = new Color(1f, 0.35f, 0.15f),
                    sprite = spriteResolver != null ? spriteResolver(SymbolType.Seven) : null
                },
                new SymbolEntry
                {
                    type = SymbolType.WildStar,
                    displayName = "Wild Star",
                    weight = 5,
                    threeOfAKindMultiplier = 40,
                    isWild = true,
                    accentColor = new Color(1f, 0.92f, 0.3f),
                    sprite = spriteResolver != null ? spriteResolver(SymbolType.WildStar) : null
                }
            };
        }
    }
}
