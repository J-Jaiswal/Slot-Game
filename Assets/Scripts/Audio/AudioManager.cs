using SlotGame.Game;
using UnityEngine;

namespace SlotGame.Audio
{
    // Plays click, spin loop, win, and big win sounds in response to SlotMachine events.
    // Missing clips or AudioSources are safely ignored without throwing errors.
    public class AudioManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SlotMachine _slotMachine;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioSource _spinLoopSource;

        [Header("Audio Clips (Optional)")]
        [SerializeField] private AudioClip _clickClip;
        [SerializeField] private AudioClip _spinLoopClip;
        [SerializeField] private AudioClip _winClip;
        [SerializeField] private AudioClip _bigWinClip;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float _sfxVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float _spinLoopVolume = 0.6f;

        private void OnEnable()
        {
            if (_slotMachine == null)
            {
                return;
            }

            _slotMachine.OnSpinStarted += HandleSpinStarted;
            _slotMachine.OnSpinResult += HandleSpinResult;
        }

        private void OnDisable()
        {
            if (_slotMachine != null)
            {
                _slotMachine.OnSpinStarted -= HandleSpinStarted;
                _slotMachine.OnSpinResult -= HandleSpinResult;
            }

            StopSpinLoop();
        }

        // Wire this to UI button OnClick events in the Inspector.
        public void PlayClick()
        {
            PlayOneShot(_clickClip);
        }

        private void HandleSpinStarted()
        {
            StartSpinLoop();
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
            if (_sfxSource == null || clip == null)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip, _sfxVolume);
        }
    }
}
