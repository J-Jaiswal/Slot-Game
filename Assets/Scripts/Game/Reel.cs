using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Game
{
    public class Reel : MonoBehaviour
    {
        [Header("Slots (5 recommended for 3 visible rows)")]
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

        private Sprite[] _symbolSprites;
        private bool _isSpinning;

        public bool IsSpinning => _isSpinning;
        public int CurrentSymbolIndex { get; private set; }

        public event Action<Reel> OnStopped;

        public void Initialize(Sprite[] symbolSprites, int initialSymbolIndex)
        {
            if (symbolSprites == null || symbolSprites.Length == 0)
            {
                Debug.LogError("Reel.Initialize: symbolSprites is null or empty.", this);
                return;
            }

            if (_symbolSlots == null || _symbolSlots.Length < 3)
            {
                Debug.LogError("Reel.Initialize: assign at least 3 Image slots (5 recommended).", this);
                return;
            }

            _symbolSprites = symbolSprites;
            int clampedIndex = Mathf.Clamp(initialSymbolIndex, 0, _symbolSprites.Length - 1);
            CurrentSymbolIndex = clampedIndex;

            int centerSlotIndex = _symbolSlots.Length / 2;
            for (int i = 0; i < _symbolSlots.Length; i++)
            {
                // Arrange slots evenly from top (+2s) through middle (0) to bottom (-2s).
                float y = (centerSlotIndex - i) * _symbolHeight;
                Vector2 pos = _symbolSlots[i].rectTransform.anchoredPosition;
                pos.y = y;
                _symbolSlots[i].rectTransform.anchoredPosition = pos;

                _symbolSlots[i].sprite = (i == centerSlotIndex)
                    ? _symbolSprites[clampedIndex]
                    : GetRandomSprite();
            }
        }

        // Starts spinning and guarantees the chosen symbol lands exactly in the middle row.
        public void Spin(int targetSymbolIndex, float steadySpinDuration)
        {
            if (_isSpinning)
            {
                return;
            }

            if (_symbolSprites == null || _symbolSprites.Length == 0)
            {
                Debug.LogError("Reel.Spin: call Initialize before spinning.", this);
                return;
            }

            if (targetSymbolIndex < 0 || targetSymbolIndex >= _symbolSprites.Length)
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
                    MoveSlotsBy(targetMoved - moved, null);
                    moved = targetMoved;
                    yield return null;
                }
            }

            // 2. Steady downward spin with continuous recycling.
            float spinElapsed = 0f;
            while (spinElapsed < steadySpinDuration)
            {
                spinElapsed += Time.deltaTime;
                MoveSlotsBy(-_spinSpeed * Time.deltaTime, null);
                yield return null;
            }

            // 3. Pick the topmost slot (hidden above the RectMask2D) to carry the target symbol.
            //    With evenly spaced slots inside [-halfTotal, +halfTotal], the highest slot is
            //    always above the visible middle 3 rows so swapping its sprite is invisible.
            Image targetSlot = GetTopmostSlot();
            targetSlot.sprite = _symbolSprites[targetSymbolIndex];

            // Slow down smoothly using cubic ease-out so the target slot stops at y = 0.
            float distanceToCenter = targetSlot.rectTransform.anchoredPosition.y;
            float decelMoved = 0f;
            float decelElapsed = 0f;

            while (decelElapsed < _slowDownDuration)
            {
                decelElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(decelElapsed / _slowDownDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                float targetMoved = eased * distanceToCenter;
                MoveSlotsBy(-(targetMoved - decelMoved), targetSlot);
                decelMoved = targetMoved;
                yield return null;
            }

            SnapSlotsToGrid(targetSlot);

            // 4. Small overshoot downward, then settle back up to exact alignment.
            if (_bounceDistance > 0f)
            {
                yield return BouncePhase(0f, -_bounceDistance, _bounceDownDuration, targetSlot);
                yield return BouncePhase(-_bounceDistance, 0f, _bounceUpDuration, targetSlot);
            }

            // Final snap prevents any floating-point drift over many spins.
            SnapSlotsToGrid(targetSlot);

            CurrentSymbolIndex = targetSymbolIndex;
            _isSpinning = false;
            OnStopped?.Invoke(this);
        }

        private IEnumerator BouncePhase(float fromOffset, float toOffset, float duration, Image protectedSlot)
        {
            float moved = 0f;
            float totalDelta = toOffset - fromOffset;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float targetMoved = Mathf.SmoothStep(0f, totalDelta, t);
                MoveSlotsBy(targetMoved - moved, protectedSlot);
                moved = targetMoved;
                yield return null;
            }
        }

        private void MoveSlotsBy(float deltaY, Image protectedSlot)
        {
            int count = _symbolSlots.Length;
            float totalHeight = count * _symbolHeight;
            float halfTotal = totalHeight * 0.5f;

            for (int i = 0; i < count; i++)
            {
                RectTransform rect = _symbolSlots[i].rectTransform;
                Vector2 pos = rect.anchoredPosition;
                pos.y += deltaY;

                // Wrap slots that exit below the reel back to the top.
                while (pos.y < -halfTotal)
                {
                    pos.y += totalHeight;
                    if (_symbolSlots[i] != protectedSlot)
                    {
                        _symbolSlots[i].sprite = GetRandomSprite();
                    }
                }

                // Wrap upward only if a very large wind-up pushes a slot past the top limit.
                while (pos.y > halfTotal)
                {
                    pos.y -= totalHeight;
                    if (_symbolSlots[i] != protectedSlot)
                    {
                        _symbolSlots[i].sprite = GetRandomSprite();
                    }
                }

                rect.anchoredPosition = pos;
            }
        }

        private Image GetTopmostSlot()
        {
            Image topmost = _symbolSlots[0];
            float highestY = topmost.rectTransform.anchoredPosition.y;

            for (int i = 1; i < _symbolSlots.Length; i++)
            {
                float y = _symbolSlots[i].rectTransform.anchoredPosition.y;
                if (y > highestY)
                {
                    highestY = y;
                    topmost = _symbolSlots[i];
                }
            }

            return topmost;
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

        private Sprite GetRandomSprite()
        {
            int index = UnityEngine.Random.Range(0, _symbolSprites.Length);
            return _symbolSprites[index];
        }
    }
}
