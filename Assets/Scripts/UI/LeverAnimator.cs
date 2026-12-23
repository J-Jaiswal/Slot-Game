using System.Collections;
using SlotGame.Game;
using UnityEngine;

namespace SlotGame.UI
{
    public class LeverAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SlotMachine _slotMachine;
        [SerializeField] private RectTransform _leverPivot;

        [Header("Pull Angles (Z Rotation)")]
        [SerializeField] private float _restAngle = 0f;
        [SerializeField] private float _pulledAngle = -45f;

        [Header("Timing")]
        [SerializeField, Min(0.01f)] private float _pullDuration = 0.12f;
        [SerializeField, Min(0f)] private float _holdDuration = 0.08f;
        [SerializeField, Min(0.01f)] private float _returnDuration = 0.22f;

        private Coroutine _pullRoutine;

        private void OnEnable()
        {
            if (_slotMachine != null)
            {
                _slotMachine.OnSpinStarted += PlayPull;
            }
        }

        private void OnDisable()
        {
            if (_slotMachine != null)
            {
                _slotMachine.OnSpinStarted -= PlayPull;
            }
        }

        private void Awake()
        {
            SetAngle(_restAngle);
        }

        public void PlayPull()
        {
            if (_leverPivot == null)
            {
                return;
            }

            if (_pullRoutine != null)
            {
                StopCoroutine(_pullRoutine);
            }

            _pullRoutine = StartCoroutine(PullRoutine());
        }

        private IEnumerator PullRoutine()
        {
            yield return RotateRoutine(_restAngle, _pulledAngle, _pullDuration);

            if (_holdDuration > 0f)
            {
                yield return new WaitForSeconds(_holdDuration);
            }

            yield return RotateRoutine(_pulledAngle, _restAngle, _returnDuration);

            SetAngle(_restAngle);
            _pullRoutine = null;
        }

        private IEnumerator RotateRoutine(float fromAngle, float toAngle, float duration)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float angle = Mathf.Lerp(fromAngle, toAngle, Mathf.SmoothStep(0f, 1f, t));
                SetAngle(angle);
                yield return null;
            }

            SetAngle(toAngle);
        }

        private void SetAngle(float zAngle)
        {
            if (_leverPivot != null)
            {
                _leverPivot.localRotation = Quaternion.Euler(0f, 0f, zAngle);
            }
        }
    }
}
