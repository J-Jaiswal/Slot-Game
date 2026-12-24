using UnityEngine;

namespace SlotGame.Data
{
    // Data asset describing one slot symbol's weight and payout multiplier.
    [CreateAssetMenu(fileName = "Symbol_", menuName = "Slot Game/Symbol Data")]
    public class SymbolData : ScriptableObject
    {
        [SerializeField] private string _displayName;
        [SerializeField, Min(1)] private int _weight = 1;
        [SerializeField, Min(1)] private int _payoutMultiplier = 10;

        public string DisplayName => _displayName;
        public int Weight => _weight;
        public int PayoutMultiplier => _payoutMultiplier;
    }
}
