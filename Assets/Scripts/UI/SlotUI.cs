using System.Collections.Generic;
using SlotGame.Game;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SlotGame.UI
{
    // Connects the HUD and bet menu buttons to SlotMachine without holding any game rules.
    public class SlotUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SlotMachine _slotMachine;

        [Header("HUD Text (TextMeshPro)")]
        [SerializeField] private TMP_Text _creditsText;

        [Header("Bet Menu (Order matches Paytable Bet Options: 10, 50, 100)")]
        [SerializeField] private GameObject _betMenuPanel;
        [SerializeField] private Button[] _betButtons;
        [SerializeField] private Button _exitButton;

        private void OnEnable()
        {
            if (_slotMachine != null)
            {
                _slotMachine.OnCreditsChanged += HandleCreditsChanged;
                _slotMachine.OnStateChanged += HandleStateChanged;
            }

            RegisterButtonListeners();
        }

        private void OnDisable()
        {
            if (_slotMachine != null)
            {
                _slotMachine.OnCreditsChanged -= HandleCreditsChanged;
                _slotMachine.OnStateChanged -= HandleStateChanged;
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

            // Pull starting values in case SlotMachine.Start() ran before OnEnable.
            HandleCreditsChanged(_slotMachine.Credits);
            RefreshButtons();
        }

        private void Update()
        {
            if (_slotMachine == null)
            {
                return;
            }

            // Space repeats the last bet (defaults to minimum bet).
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

                    // Capture loop index locally so each button keeps its own index inside the lambda.
                    int buttonIndex = i;
                    _betButtons[i].onClick.AddListener(() => OnBetButtonClicked(buttonIndex));
                }
            }

            if (_exitButton != null)
            {
                _exitButton.onClick.AddListener(ExitGame);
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
                        // Only clears runtime listeners; Inspector OnClick calls (like click SFX) stay intact.
                        _betButtons[i].onClick.RemoveAllListeners();
                    }
                }
            }

            if (_exitButton != null)
            {
                _exitButton.onClick.RemoveListener(ExitGame);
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

        public void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void HandleCreditsChanged(int credits)
        {
            if (_creditsText != null)
            {
                _creditsText.text = credits.ToString();
            }

            RefreshButtons();
        }

        private void HandleStateChanged(SlotState state)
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

            // Hide the bet menu while spinning so the lever pull is clearly visible.
            if (_betMenuPanel != null)
            {
                _betMenuPanel.SetActive(_slotMachine.State == SlotState.Idle);
            }
        }
    }
}
