using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Game
{
    public class Reel : MonoBehaviour
    {
        [Header("Symbol GameObjects (Must match PaytableData.Symbols order!)")]
        [SerializeField] private Image[] _symbolSlots;
        [SerializeField, Min(1f)] private float _symbolHeight = 160f;

        [Header("Spin Motion")]
        [SerializeField, Min(100f)] private float _spinSpeed = 2000f;
        [SerializeField, Min(0f)] private float _windUpDistance = 35f;
        [SerializeField, Min(0.01f)] private float _windUpDuration = 0.12f;
        [SerializeField, Min(0.05f)] private float _slowDownDuration = 0.45f;

        [Header("Landing Bounce")]
        [SerializeField, Min(0f)] private float _bounceDistance = 18f;
        [SerializeField, Min(0.01f)] private float _bounceDownDuration = 0.07f;
        [SerializeField, Min(0.01f)] private float _bounceUpDuration = 0.10f;

        private bool _isSpinning;

        public bool IsSpinning => _isSpinning;
        public int CurrentSymbolIndex { get; private set; }

        public event Action<Reel> OnStopped;

        public void Initialize(int initialSymbolIndex)
        {
            if (_symbolSlots == null || _symbolSlots.Length < 3)
            {
                Debug.LogError("Reel.Initialize: assign all symbol Image objects in Symbol Slots.", this);
                return;
            }

            int count = _symbolSlots.Length;
            int clampedIndex = Mathf.Clamp(initialSymbolIndex, 0, count - 1);
            CurrentSymbolIndex = clampedIndex;

            float totalHeight = count * _symbolHeight;
            float halfTotal = totalHeight * 0.5f;

            // Place the initial symbol at y = 0 and space the rest evenly around it.
            for (int i = 0; i < count; i++)
            {
                float y = (clampedIndex - i) * _symbolHeight;
                while (y < -halfTotal) y += totalHeight;
                while (y > halfTotal) y -= totalHeight;

                Vector2 pos = _symbolSlots[i].rectTransform.anchoredPosition;
                pos.y = y;
                _symbolSlots[i].rectTransform.anchoredPosition = pos;
            }
        }

        // Starts spinning and guarantees _symbolSlots[targetSymbolIndex] lands exactly at y = 0.
        public void Spin(int targetSymbolIndex, float steadySpinDuration)
        {
            if (_isSpinning)
            {
                return;
            }

            if (_symbolSlots == null || _symbolSlots.Length < 3)
            {
                Debug.LogError("Reel.Spin: assign all symbol Image objects in Symbol Slots.", this);
                return;
            }

            if (targetSymbolIndex < 0 || targetSymbolIndex >= _symbolSlots.Length)
            {
                Debug.LogError($"Reel.Spin: targetSymbolIndex {targetSymbolIndex} is out of range.", this);
                return;
            }

            StartCoroutine(SpinRoutine(targetSymbolIndex, Mathf.Max(0f, steadySpinDuration)));
        }

        private IEnumerator SpinRoutine(int targetSymbolIndex, float steadySpinDuration)
        {
            _isSpinning = true;

            // 1. Short upward wind-up before dropping into the spin.
            if (_windUpDistance > 0f)
            {
                float moved = 0f;
                float elapsed = 0f;

                while (elapsed < _windUpDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / _windUpDuration);
                    float targetMoved = Mathf.SmoothStep(0f, _windUpDistance, t);
                    MoveSlotsBy(targetMoved - moved);
                    moved = targetMoved;
                    yield return null;
                }
            }

            // 2. Steady downward spin with continuous wrap-around recycling.
            float spinElapsed = 0f;
            while (spinElapsed < steadySpinDuration)
            {
                spinElapsed += Time.deltaTime;
                MoveSlotsBy(-_spinSpeed * Time.deltaTime);
                yield return null;
            }

            // 3. Calculate the downward distance needed for the chosen symbol object to reach y = 0.
            Image targetSlot = _symbolSlots[targetSymbolIndex];
            float totalHeight = _symbolSlots.Length * _symbolHeight;
            float currentY = targetSlot.rectTransform.anchoredPosition.y;
            float distanceToCenter = currentY >= 0f ? currentY : currentY + totalHeight;

            // Ensure there is always enough travel distance for a smooth visible slowdown.
            if (distanceToCenter < _symbolHeight * 1.5f)
            {
                distanceToCenter += totalHeight;
            }

            float decelMoved = 0f;
            float decelElapsed = 0f;

            while (decelElapsed < _slowDownDuration)
            {
                decelElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(decelElapsed / _slowDownDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                float targetMoved = eased * distanceToCenter;
                MoveSlotsBy(-(targetMoved - decelMoved));
                decelMoved = targetMoved;
                yield return null;
            }

            SnapSlotsToGrid(targetSlot);

            // 4. Small overshoot downward, then settle back up to exact alignment.
            if (_bounceDistance > 0f)
            {
                yield return BouncePhase(0f, -_bounceDistance, _bounceDownDuration);
                yield return BouncePhase(-_bounceDistance, 0f, _bounceUpDuration);
            }

            // Final snap prevents any floating-point drift over many spins.
            SnapSlotsToGrid(targetSlot);

            CurrentSymbolIndex = targetSymbolIndex;
            _isSpinning = false;
            OnStopped?.Invoke(this);
        }

        private IEnumerator BouncePhase(float fromOffset, float toOffset, float duration)
        {
            float moved = 0f;
            float totalDelta = toOffset - fromOffset;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float targetMoved = Mathf.SmoothStep(0f, totalDelta, t);
                MoveSlotsBy(targetMoved - moved);
                moved = targetMoved;
                yield return null;
            }
        }

        private void MoveSlotsBy(float deltaY)
        {
            int count = _symbolSlots.Length;
            float totalHeight = count * _symbolHeight;
            float halfTotal = totalHeight * 0.5f;

            for (int i = 0; i < count; i++)
            {
                RectTransform rect = _symbolSlots[i].rectTransform;
                Vector2 pos = rect.anchoredPosition;
                pos.y += deltaY;

                // Wrap symbols that drop below the bottom back up to the top.
                while (pos.y < -halfTotal)
                {
                    pos.y += totalHeight;
                }

                // Wrap upward if a large wind-up pushes a symbol past the top limit.
                while (pos.y > halfTotal)
                {
                    pos.y -= totalHeight;
                }

                rect.anchoredPosition = pos;
            }
        }

        private void SnapSlotsToGrid(Image centerSlot)
        {
            float centerY = centerSlot.rectTransform.anchoredPosition.y;

            for (int i = 0; i < _symbolSlots.Length; i++)
            {
                RectTransform rect = _symbolSlots[i].rectTransform;
                Vector2 pos = rect.anchoredPosition;

                if (_symbolSlots[i] == centerSlot)
                {
                    pos.y = 0f;
                }
                else
                {
                    int rowOffset = Mathf.RoundToInt((pos.y - centerY) / _symbolHeight);
                    pos.y = rowOffset * _symbolHeight;
                }

                rect.anchoredPosition = pos;
            }
        }
    }
}
