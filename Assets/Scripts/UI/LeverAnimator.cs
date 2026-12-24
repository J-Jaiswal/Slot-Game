using System.Collections;
using SlotGame.Game;
using UnityEngine;

namespace SlotGame.UI
{
    // Toggles between the lever-up and lever-down UI objects when a spin starts.
    public class LeverAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SlotMachine _slotMachine;
        [SerializeField] private GameObject _leverUpObject;
        [SerializeField] private GameObject _leverDownObject;

        [Header("Timing")]
        [SerializeField, Min(0.05f)] private float _downDuration = 0.25f;

        private Coroutine _pullRoutine;

        private void Awake()
        {
            ShowLeverUp();
        }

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

            ShowLeverUp();
        }

        public void PlayPull()
        {
            if (_leverDownObject == null)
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
            ShowLeverDown();
            yield return new WaitForSeconds(_downDuration);
            ShowLeverUp();
            _pullRoutine = null;
        }

        private void ShowLeverUp()
        {
            if (_leverUpObject != null)
            {
                _leverUpObject.SetActive(true);
            }

            if (_leverDownObject != null)
            {
                _leverDownObject.SetActive(false);
            }
        }

        private void ShowLeverDown()
        {
            if (_leverUpObject != null)
            {
                _leverUpObject.SetActive(false);
            }

            if (_leverDownObject != null)
            {
                _leverDownObject.SetActive(true);
            }
        }
    }
}
