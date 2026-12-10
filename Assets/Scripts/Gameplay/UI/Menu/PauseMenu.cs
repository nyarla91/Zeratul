using System;
using _Core.Pause;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace Gameplay.UI.Menu
{
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private UIUtility.Menu _menu;
        
        [Inject] private GamePause GamePause { get; set; }
        [Inject] private CutscenePause CutscenePause { get; set; }

        private void Awake()
        {
            Observable.EveryUpdate()
                .Where(_ => GamePause.IsUnpaused && CutscenePause.IsUnpaused)
                .Where(_ => Keyboard.current.escapeKey.wasReleasedThisFrame)
                .Delay(TimeSpan.FromMilliseconds(100))
                .Subscribe(_ => _menu.Open());

            _menu.Opened += () => GamePause.Pause(this);
            _menu.Closed += () => GamePause.Unpause(this);
        }
    }
}