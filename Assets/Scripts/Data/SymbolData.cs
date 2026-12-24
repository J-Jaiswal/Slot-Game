using UnityEngine;

namespace SlotGame.Data
{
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
