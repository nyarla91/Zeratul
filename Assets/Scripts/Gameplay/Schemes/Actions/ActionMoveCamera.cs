using System;
using _Core;
using Cysharp.Threading.Tasks;
using Gameplay.Map;
using Gameplay.Schemes.Values;
using UnityEngine;
using Zenject;

namespace Gameplay.Schemes.Actions
{
    public class ActionMoveCamera : SchemeAction
    {
        [SerializeField] private SchemeValue<Vector2> _position;
        [SerializeField] private float _duration;
        
        [Inject] private PlayerCamera _playerCamera;
        
        public override UniTask Act()
        {
            _playerCamera.MoveTo(_position.Value, _duration);
            return UniTask.CompletedTask;
        }

        private void OnValidate()
        {
            gameObject.name = $"> Move camera to {_position?.name} over {_duration} seconds";
        }
    }
}