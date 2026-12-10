using DG.Tweening;
using UnityEngine;
using Zenject;

namespace Gameplay.UI
{
    public class HUDVisibility : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private float _fadeDuration;
        [SerializeField] private float _stretchStrength;
        
        [Inject] private CutscenePause CutscenePause { get; set; }

        private void Awake()
        {
            CutscenePause.Paused += Hide;
            CutscenePause.Unpaused += Show;
            Show();
        }
        private void Show()
        {
            _canvasGroup.blocksRaycasts = _canvasGroup.interactable = true;
            _canvasGroup.DOKill();
            _canvasGroup.alpha = 0;
            _canvasGroup.DOFade(1, _fadeDuration);
        }

        private void Hide()
        {
            _canvasGroup.blocksRaycasts = _canvasGroup.interactable = false;
            _canvasGroup.DOKill();
            _canvasGroup.alpha = 1;
            _canvasGroup.DOFade(0, _fadeDuration);
        }
    }
}