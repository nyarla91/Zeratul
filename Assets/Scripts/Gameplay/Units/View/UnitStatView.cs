using _Core;
using UnityEngine;
using UnityEngine.UI;
using Range = _Core.Range;

namespace Gameplay.Units.View
{
    public class UnitStatView : MonoBehaviour
    {
        [SerializeField] private Image _fill;
        [SerializeField] private Image _underlay;
        [SerializeField] private float _underlayAlpha;
        [SerializeField] private bool _fadeOutAtFull;
        [SerializeField] private float _fadeOutDuration;
        [SerializeField] private float _fadeOutAlpha;
        [SerializeField] private bool _blinkAtZero;
        [SerializeField] private Range _blinkAmplitude;
        [SerializeField] private float _blinkSpeed;

        private float _percent;
        
        public void SetColor(Color color)
        {
            _fill.color = color.WithA(1);
            _underlay.color = color.WithA(_underlayAlpha);
        }

        public void UpdatePercent(float percent)
        {
            _percent = Mathf.Clamp(percent, 0, 1);
        }

        private void Update()
        {
            if (_percent.Equals(1) && _fadeOutAtFull)
            {
                _fill.fillAmount = 1;
                float maxDelta = 1 / _fadeOutDuration * Time.deltaTime;
                float newAlpha = Mathf.MoveTowards(_fill.color.a, _fadeOutAlpha,  maxDelta);
                SetFillAlpha(newAlpha);
                return;
            }
            if (_percent.Equals(0) && _blinkAtZero)
            {
                _fill.fillAmount = 1;
                SetFillAlpha(MathExtentions.TimeSin(_blinkAmplitude.Min, _blinkAmplitude.Max, _blinkSpeed));
                return;
            }
            SetFillAlpha(1);
            _fill.fillAmount = _percent;
        }

        private void SetFillAlpha(float alpha)
        {
            _fill.color = _fill.color.WithA(alpha);
        }
    }
}