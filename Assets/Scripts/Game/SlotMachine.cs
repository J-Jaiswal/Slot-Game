using System;
using System.Collections;
using System.Collections.Generic;
using SlotGame.Core;
using SlotGame.Data;
using UnityEngine;

namespace SlotGame.Game
{
    public enum SlotState
    {
        Idle,
        Spinning,
        Evaluating,
        Presenting
    }

    public readonly struct SpinResult
    {
        public bool IsWin { get; }
        public bool IsBigWin { get; }
        public int Bet { get; }
        public int WinAmount { get; }
        public int Multiplier { get; }
        public int WinningSymbolIndex { get; }
        public int[] SymbolIndices { get; }

        public SpinResult(
            bool isWin,
            bool isBigWin,
            int bet,
            int winAmount,
            int multiplier,
            int winningSymbolIndex,
            int[] symbolIndices)
        {
            IsWin = isWin;
            IsBigWin = isBigWin;
            Bet = bet;
            WinAmount = winAmount;
            Multiplier = multiplier;
            WinningSymbolIndex = winningSymbolIndex;
            SymbolIndices = symbolIndices;
        }
    }

    public class SlotMachine : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private PaytableData _paytable;

        [Header("Reels (Left to Right)")]
        [SerializeField] private Reel[] _reels;

        [Header("Spin Timing")]
        [SerializeField, Min(0f)] private float _baseSpinDuration = 0.8f;
        [SerializeField, Min(0f)] private float _reelStopStagger = 0.45f;

        [Header("Presentation Timing")]
        [SerializeField, Min(0f)] private float _lossPresentDuration = 0.2f;
        [SerializeField, Min(0f)] private float _winPresentDuration = 1.5f;
        [SerializeField, Min(0f)] private float _bigWinPresentDuration = 2.5f;

        private Wallet _wallet;
        private OutcomeGenerator _outcomeGenerator;
        private PayoutEvaluator _payoutEvaluator;

        private bool _isInitialized;
        private int[] _currentOutcome;
        private int _currentSpinBet;
        private int _stoppedReelCount;

        public PaytableData Paytable => _paytable;
        public SlotState State { get; private set; } = SlotState.Idle;
        public int Credits => _wallet != null ? _wallet.Credits : 0;
        public int LastBet { get; private set; }
        public int MinimumBet => _paytable != null ? _paytable.MinimumBet : 0;
        public bool IsOutOfCredits => _isInitialized && !_wallet.CanAfford(_paytable.MinimumBet);
        public bool CanRestart => _isInitialized && State == SlotState.Idle && IsOutOfCredits;

        public event Action<SlotState> OnStateChanged;
        public event Action<int> OnCreditsChanged;
        public event Action<int> OnBetChanged;
        public event Action OnSpinStarted;
        public event Action<int> OnReelStopped;
        public event Action<SpinResult> OnSpinResult;
        public event Action<bool> OnOutOfCredits;
        public event Action OnRestarted;

        private void Awake()
        {
            Initialize();
        }

        private void Start()
        {
            if (!_isInitialized)
            {
                return;
            }

            // Broadcast initial state so listeners that subscribed in Awake/OnEnable stay in sync.
            OnCreditsChanged?.Invoke(_wallet.Credits);
            OnBetChanged?.Invoke(LastBet);
            OnStateChanged?.Invoke(State);
            OnOutOfCredits?.Invoke(IsOutOfCredits);
        }

        private void OnDestroy()
        {
            if (_reels == null)
            {
                return;
            }

            for (int i = 0; i < _reels.Length; i++)
            {
                if (_reels[i] != null)
                {
                    _reels[i].OnStopped -= HandleReelStopped;
                }
            }
        }

        private void Initialize()
        {
            if (_paytable == null || _paytable.Symbols == null || _paytable.Symbols.Count == 0)
            {
                Debug.LogError("SlotMachine: assign a PaytableData asset with symbols.", this);
                return;
            }

            if (_paytable.BetOptions == null || _paytable.BetOptions.Count == 0)
            {
                Debug.LogError("SlotMachine: PaytableData must contain at least one bet option.", this);
                return;
            }

            if (_reels == null || _reels.Length == 0)
            {
                Debug.LogError("SlotMachine: assign all 3 Reel components left to right.", this);
                return;
            }

            _wallet = new Wallet(_paytable.StartingCredits);
            _outcomeGenerator = new OutcomeGenerator(new SystemRandomProvider(), _paytable.GetWeights());
            _payoutEvaluator = new PayoutEvaluator(_paytable.GetMultipliers());
            LastBet = _paytable.MinimumBet;

            Sprite[] sprites = BuildSymbolSpriteArray();
            for (int i = 0; i < _reels.Length; i++)
            {
                if (_reels[i] == null)
                {
                    Debug.LogError($"SlotMachine: Reel at index {i} is not assigned.", this);
                    return;
                }

                _reels[i].OnStopped += HandleReelStopped;
                _reels[i].Initialize(sprites, 0);
            }

            _isInitialized = true;
            State = SlotState.Idle;
        }

        public bool CanSpinWithBet(int betAmount)
        {
            return _isInitialized
                && State == SlotState.Idle
                && IsValidBet(betAmount)
                && _wallet.CanAfford(betAmount);
        }

        // Choosing a bet (10, 50, 100) records it as LastBet and immediately starts the spin.
        public bool SpinWithBet(int betAmount)
        {
            if (!CanSpinWithBet(betAmount))
            {
                return false;
            }

            if (!_wallet.TrySpend(betAmount))
            {
                return false;
            }

            LastBet = betAmount;
            _currentSpinBet = betAmount;
            _stoppedReelCount = 0;

            OnBetChanged?.Invoke(LastBet);
            OnCreditsChanged?.Invoke(_wallet.Credits);
            OnOutOfCredits?.Invoke(false);

            // Decide the final result BEFORE starting any reel animation.
            _currentOutcome = _outcomeGenerator.GenerateOutcome(_reels.Length);

            SetState(SlotState.Spinning);
            OnSpinStarted?.Invoke();

            // Start all reels together, adding stagger so they stop left to right.
            for (int i = 0; i < _reels.Length; i++)
            {
                float spinDuration = _baseSpinDuration + (i * _reelStopStagger);
                _reels[i].Spin(_currentOutcome[i], spinDuration);
            }

            return true;
        }

        // Repeats the most recently used bet (defaults to minimum bet, 10).
        public bool SpinLastBet()
        {
            return SpinWithBet(LastBet);
        }

        // Only allowed once the player can no longer afford the minimum bet.
        public bool Restart()
        {
            if (!CanRestart)
            {
                return false;
            }

            _wallet.Reset(_paytable.StartingCredits);
            LastBet = _paytable.MinimumBet;

            OnCreditsChanged?.Invoke(_wallet.Credits);
            OnBetChanged?.Invoke(LastBet);
            OnOutOfCredits?.Invoke(false);
            OnRestarted?.Invoke();

            return true;
        }

        private void HandleReelStopped(Reel stoppedReel)
        {
            int reelIndex = Array.IndexOf(_reels, stoppedReel);
            if (reelIndex >= 0)
            {
                OnReelStopped?.Invoke(reelIndex);
            }

            _stoppedReelCount++;
            if (_stoppedReelCount >= _reels.Length)
            {
                StartCoroutine(EvaluateAndPresentRoutine());
            }
        }

        private IEnumerator EvaluateAndPresentRoutine()
        {
            SetState(SlotState.Evaluating);

            SpinPayout payout = _payoutEvaluator.Evaluate(_currentOutcome, _currentSpinBet);
            bool isBigWin = payout.IsWin && payout.Multiplier >= _paytable.BigWinMultiplier;

            if (payout.IsWin)
            {
                _wallet.Add(payout.Amount);
                OnCreditsChanged?.Invoke(_wallet.Credits);
            }

            int[] outcomeCopy = (int[])_currentOutcome.Clone();
            SpinResult result = new SpinResult(
                payout.IsWin,
                isBigWin,
                _currentSpinBet,
                payout.Amount,
                payout.Multiplier,
                payout.WinningSymbolIndex,
                outcomeCopy);

            OnSpinResult?.Invoke(result);
            OnOutOfCredits?.Invoke(IsOutOfCredits);

            SetState(SlotState.Presenting);

            float waitTime = _lossPresentDuration;
            if (result.IsBigWin)
            {
                waitTime = _bigWinPresentDuration;
            }
            else if (result.IsWin)
            {
                waitTime = _winPresentDuration;
            }

            if (waitTime > 0f)
            {
                yield return new WaitForSeconds(waitTime);
            }

            SetState(SlotState.Idle);
        }

        private void SetState(SlotState newState)
        {
            if (State == newState)
            {
                return;
            }

            State = newState;
            OnStateChanged?.Invoke(State);
        }

        private bool IsValidBet(int betAmount)
        {
            IReadOnlyList<int> options = _paytable.BetOptions;
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] == betAmount)
                {
                    return true;
                }
            }

            return false;
        }

        private Sprite[] BuildSymbolSpriteArray()
        {
            IReadOnlyList<SymbolData> symbols = _paytable.Symbols;
            Sprite[] sprites = new Sprite[symbols.Count];

            for (int i = 0; i < symbols.Count; i++)
            {
                sprites[i] = symbols[i].Sprite;
            }

            return sprites;
        }
    }
}
