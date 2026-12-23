using System.Collections.Generic;
using SlotGame.Game;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SlotGame.UI
{
    public class SlotUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SlotMachine _slotMachine;

        [Header("HUD Text (TextMeshPro)")]
        [SerializeField] private TMP_Text _creditsText;
        [SerializeField] private TMP_Text _lastBetText;

        [Header("Bet Buttons (Order matches Paytable Bet Options: 10, 50, 100)")]
        [SerializeField] private Button[] _betButtons;

        [Header("Paytable Popup")]
        [SerializeField] private GameObject _paytablePanel;
        [SerializeField] private Button _openPaytableButton;
        [SerializeField] private Button _closePaytableButton;

        [Header("Restart (Shown when out of credits)")]
        [SerializeField] private GameObject _outOfCreditsPanel;
        [SerializeField] private Button _restartButton;

        private void Awake()
        {
            if (_paytablePanel != null)
            {
                _paytablePanel.SetActive(false);
            }

            if (_outOfCreditsPanel != null)
            {
                _outOfCreditsPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_slotMachine != null)
            {
                _slotMachine.OnCreditsChanged += HandleCreditsChanged;
                _slotMachine.OnBetChanged += HandleBetChanged;
                _slotMachine.OnStateChanged += HandleStateChanged;
                _slotMachine.OnOutOfCredits += HandleOutOfCredits;
            }

            RegisterButtonListeners();
        }

        private void OnDisable()
        {
            if (_slotMachine != null)
            {
                _slotMachine.OnCreditsChanged -= HandleCreditsChanged;
                _slotMachine.OnBetChanged -= HandleBetChanged;
                _slotMachine.OnStateChanged -= HandleStateChanged;
                _slotMachine.OnOutOfCredits -= HandleOutOfCredits;
            }

            UnregisterButtonListeners();
        }

        private void Start()
        {
            if (_slotMachine == null)
            {
                Debug.LogError("SlotUI: assign SlotMachine in the Inspector.", this);
                return;
            }

            // Pull initial values in case SlotMachine.Start() ran before OnEnable.
            HandleCreditsChanged(_slotMachine.Credits);
            HandleBetChanged(_slotMachine.LastBet);
            RefreshButtons();
        }

        private void Update()
        {
            if (_slotMachine == null)
            {
                return;
            }

            // Do not spin while the paytable popup is open.
            if (_paytablePanel != null && _paytablePanel.activeSelf)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                _slotMachine.SpinLastBet();
            }
        }

        private void RegisterButtonListeners()
        {
            if (_betButtons != null)
            {
                for (int i = 0; i < _betButtons.Length; i++)
                {
                    if (_betButtons[i] == null)
                    {
                        continue;
                    }

                    // Capture loop index in a local variable so each button passes its own index.
                    int buttonIndex = i;
                    _betButtons[i].onClick.AddListener(() => OnBetButtonClicked(buttonIndex));
                }
            }

            if (_openPaytableButton != null)
            {
                _openPaytableButton.onClick.AddListener(OpenPaytable);
            }

            if (_closePaytableButton != null)
            {
                _closePaytableButton.onClick.AddListener(ClosePaytable);
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.AddListener(OnRestartClicked);
            }
        }

        private void UnregisterButtonListeners()
        {
            if (_betButtons != null)
            {
                for (int i = 0; i < _betButtons.Length; i++)
                {
                    if (_betButtons[i] != null)
                    {
                        _betButtons[i].onClick.RemoveAllListeners();
                    }
                }
            }

            if (_openPaytableButton != null)
            {
                _openPaytableButton.onClick.RemoveListener(OpenPaytable);
            }

            if (_closePaytableButton != null)
            {
                _closePaytableButton.onClick.RemoveListener(ClosePaytable);
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveListener(OnRestartClicked);
            }
        }

        private void OnBetButtonClicked(int buttonIndex)
        {
            if (_slotMachine == null || _slotMachine.Paytable == null)
            {
                return;
            }

            IReadOnlyList<int> betOptions = _slotMachine.Paytable.BetOptions;
            if (buttonIndex < 0 || buttonIndex >= betOptions.Count)
            {
                return;
            }

            _slotMachine.SpinWithBet(betOptions[buttonIndex]);
        }

        private void OnRestartClicked()
        {
            if (_slotMachine != null)
            {
                _slotMachine.Restart();
            }
        }

        public void OpenPaytable()
        {
            if (_paytablePanel != null)
            {
                _paytablePanel.SetActive(true);
            }
        }

        public void ClosePaytable()
        {
            if (_paytablePanel != null)
            {
                _paytablePanel.SetActive(false);
            }
        }

        private void HandleCreditsChanged(int credits)
        {
            if (_creditsText != null)
            {
                _creditsText.text = credits.ToString();
            }

            RefreshButtons();
        }

        private void HandleBetChanged(int lastBet)
        {
            if (_lastBetText != null)
            {
                _lastBetText.text = $"BET: {lastBet}";
            }
        }

        private void HandleStateChanged(SlotState state)
        {
            RefreshButtons();
        }

        private void HandleOutOfCredits(bool isOutOfCredits)
        {
            RefreshButtons();
        }

        private void RefreshButtons()
        {
            if (_slotMachine == null || _slotMachine.Paytable == null)
            {
                return;
            }

            IReadOnlyList<int> betOptions = _slotMachine.Paytable.BetOptions;
            if (_betButtons != null)
            {
                for (int i = 0; i < _betButtons.Length; i++)
                {
                    if (_betButtons[i] == null)
                    {
                        continue;
                    }

                    bool hasOption = i < betOptions.Count;
                    _betButtons[i].interactable = hasOption && _slotMachine.CanSpinWithBet(betOptions[i]);
                }
            }

            bool showRestart = _slotMachine.CanRestart;
            if (_outOfCreditsPanel != null)
            {
                _outOfCreditsPanel.SetActive(showRestart);
            }

            if (_restartButton != null)
            {
                _restartButton.interactable = showRestart;
            }
        }
    }
}
