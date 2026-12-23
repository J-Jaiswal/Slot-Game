using SlotGame.Game;
using TMPro;
using UnityEngine;

namespace SlotGame.Audio
{
    public class AudioManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SlotMachine _slotMachine;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioSource _spinLoopSource;

        [Header("Audio Clips (Optional - missing clips are safely ignored)")]
        [SerializeField] private AudioClip _clickClip;
        [SerializeField] private AudioClip _spinLoopClip;
        [SerializeField] private AudioClip _reelStopClip;
        [SerializeField] private AudioClip _winClip;
        [SerializeField] private AudioClip _bigWinClip;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float _sfxVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float _spinLoopVolume = 0.6f;

        [Header("Mute UI (Optional)")]
        [SerializeField] private TMP_Text _muteButtonLabel;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            ApplyMuteState();
            UpdateMuteLabel();
        }

        private void OnEnable()
        {
            if (_slotMachine == null)
            {
                return;
            }

            _slotMachine.OnSpinStarted += HandleSpinStarted;
            _slotMachine.OnReelStopped += HandleReelStopped;
            _slotMachine.OnSpinResult += HandleSpinResult;
            _slotMachine.OnRestarted += StopSpinLoop;
        }

        private void OnDisable()
        {
            if (_slotMachine != null)
            {
                _slotMachine.OnSpinStarted -= HandleSpinStarted;
                _slotMachine.OnReelStopped -= HandleReelStopped;
                _slotMachine.OnSpinResult -= HandleSpinResult;
                _slotMachine.OnRestarted -= StopSpinLoop;
            }

            StopSpinLoop();
        }

        // Hook this up to UI Button OnClick events in the Inspector.
        public void PlayClick()
        {
            PlayOneShot(_clickClip);
        }

        public void ToggleMute()
        {
            SetMuted(!IsMuted);
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            ApplyMuteState();
            UpdateMuteLabel();
        }

        private void HandleSpinStarted()
        {
            StartSpinLoop();
        }

        private void HandleReelStopped(int reelIndex)
        {
            PlayOneShot(_reelStopClip);
        }

        private void HandleSpinResult(SpinResult result)
        {
            StopSpinLoop();

            if (!result.IsWin)
            {
                return;
            }

            AudioClip clipToPlay = result.IsBigWin ? _bigWinClip : _winClip;
            PlayOneShot(clipToPlay);
        }

        private void StartSpinLoop()
        {
            if (_spinLoopSource == null || _spinLoopClip == null)
            {
                return;
            }

            _spinLoopSource.clip = _spinLoopClip;
            _spinLoopSource.loop = true;
            _spinLoopSource.volume = _spinLoopVolume;
            _spinLoopSource.Play();
        }

        private void StopSpinLoop()
        {
            if (_spinLoopSource != null && _spinLoopSource.isPlaying)
            {
                _spinLoopSource.Stop();
            }
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (_sfxSource == null || clip == null || IsMuted)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip, _sfxVolume);
        }

        private void ApplyMuteState()
        {
            if (_sfxSource != null)
            {
                _sfxSource.mute = IsMuted;
            }

            if (_spinLoopSource != null)
            {
                _spinLoopSource.mute = IsMuted;
            }
        }

        private void UpdateMuteLabel()
        {
            if (_muteButtonLabel != null)
            {
                _muteButtonLabel.text = IsMuted ? "UNMUTE" : "MUTE";
            }
        }
    }
}
