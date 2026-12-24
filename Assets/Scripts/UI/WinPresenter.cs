using System.Collections;
using SlotGame.Game;
using TMPro;
using UnityEngine;

namespace SlotGame.UI
{
    // Shows win / jackpot feedback and animates the payout count-up.
    public class WinPresenter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SlotMachine _slotMachine;
        [SerializeField] private GameObject _winContainer;
        [SerializeField] private TMP_Text _winTitleText;
        [SerializeField] private TMP_Text _winAmountText;

        [Header("Count-Up Timing")]
        [SerializeField, Min(0.05f)] private float _countUpDuration = 0.8f;
        [SerializeField, Min(0.05f)] private float _bigWinCountUpDuration = 1.6f;

        [Header("Styling")]
        [SerializeField] private Color _normalWinColor = Color.yellow;
        [SerializeField] private Color _bigWinColor = new Color(1f, 0.35f, 0.1f);

        private Coroutine _countUpRoutine;

        private void Awake()
        {
            ClearWinDisplay();
        }

        private void OnEnable()
        {
            if (_slotMachine == null)
            {
                return;
            }

            _slotMachine.OnSpinStarted += ClearWinDisplay;
            _slotMachine.OnSpinResult += HandleSpinResult;
        }

        private void OnDisable()
        {
            if (_slotMachine == null)
            {
                return;
            }

            _slotMachine.OnSpinStarted -= ClearWinDisplay;
            _slotMachine.OnSpinResult -= HandleSpinResult;
        }

        private void HandleSpinResult(SpinResult result)
        {
            StopCountUp();

            if (!result.IsWin)
            {
                ClearWinDisplay();
                return;
            }

            if (_winContainer != null)
            {
                _winContainer.SetActive(true);
            }

            Color textColor = result.IsBigWin ? _bigWinColor : _normalWinColor;
            string title = result.IsBigWin
                ? $"JACKPOT! x{result.Multiplier}"
                : $"WIN x{result.Multiplier}";

            if (_winTitleText != null)
            {
                _winTitleText.text = title;
                _winTitleText.color = textColor;
            }

            if (_winAmountText != null)
            {
                _winAmountText.color = textColor;
                float duration = result.IsBigWin ? _bigWinCountUpDuration : _countUpDuration;
                _countUpRoutine = StartCoroutine(CountUpRoutine(result.WinAmount, duration));
            }
        }

        // Smoothly counts the displayed win text from 0 up to targetAmount.
        private IEnumerator CountUpRoutine(int targetAmount, float duration)
        {
            float elapsed = 0f;
            _winAmountText.text = "+0";

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                int displayed = Mathf.RoundToInt(Mathf.Lerp(0f, targetAmount, t));
                _winAmountText.text = $"+{displayed}";
                yield return null;
            }

            _winAmountText.text = $"+{targetAmount}";
            _countUpRoutine = null;
        }

        private void ClearWinDisplay()
        {
            StopCountUp();

            if (_winTitleText != null)
            {
                _winTitleText.text = string.Empty;
            }

            if (_winAmountText != null)
            {
                _winAmountText.text = string.Empty;
            }

            if (_winContainer != null)
            {
                _winContainer.SetActive(false);
            }
        }

        private void StopCountUp()
        {
            if (_countUpRoutine != null)
            {
                StopCoroutine(_countUpRoutine);
                _countUpRoutine = null;
            }
        }
    }
}
