using System;
using _Core;
using UniRx;
using UniRx.Triggers;
using UnityEngine;
using Zenject;

namespace Gameplay.Units.View
{
    public class UnitStatsView : MonoBehaviour
    {
        [SerializeField] private Unit _unit;
        [SerializeField] private Canvas _canvas;
        [SerializeField] private UnitStatView _hitPoints;
        [SerializeField] private UnitStatView _shieldPoints;
        [SerializeField] private UnitStatView _energyPoints;
        [SerializeField] private UnitStatView _status;
        [SerializeField] private Color _playerColor;
        [SerializeField] private Color _allyColor;
        [SerializeField] private Color _neutralColor;
        [SerializeField] private Color _enemyColor;
        [SerializeField] private Color _shieldColor;
        [SerializeField] private Color _energyColor;
        [SerializeField] private Color _statusColor;
        [SerializeField] private float _verticalScaleMultiplier;

        private RectTransform _canvasRectTransform;
        private Camera _mainCamera;
        
        [Inject] private CutscenePause CutscenePause { get; set; }

        private void Awake()
        {
            _mainCamera = Camera.main;
        }
        
        private void Start()
        {
            float canvasSize = _unit.Type.Size;
            float canvasYOffset = _unit.Type.SpriteMap?.SpriteHeight ?? 0;
            _canvasRectTransform = _canvas.GetComponent<RectTransform>();
            _canvasRectTransform.localScale = new Vector3(canvasSize, _verticalScaleMultiplier, 1);
            _canvasRectTransform.localPosition = new Vector3(0, canvasYOffset - canvasSize * 0.5f);

            if (_unit.Type.IsInvulnerable)
                _hitPoints.gameObject.SetActive(false);

            if (_unit.Type.IsInvulnerable || !_unit.Life.HasShieldPoints)
                _shieldPoints.gameObject.SetActive(false);
            else
                _shieldPoints.SetColor(_shieldColor);
            
            if ( ! _unit.Abilities.HasEnergyPoints)
                _energyPoints.gameObject.SetActive(false);
            else
                _energyPoints.SetColor(_energyColor);
            
            _status.SetColor(_statusColor);
            
            UpdateOwnershipColor(_unit.Alliance.CurrentOwner);
            _unit.ObserveEveryValueChanged(u => u.Alliance.CurrentOwner)
                .Subscribe(UpdateOwnershipColor);
            
            _unit.ObserveEveryValueChanged(u => u.CanBeTargetedByPlayer && CutscenePause.IsUnpaused)
                .Subscribe(v => _canvas.enabled = v);

            _mainCamera.ObserveEveryValueChanged(c => c.orthographicSize)
                .Subscribe(UpdateScale);
            
            this.UpdateAsObservable()
                .Subscribe(_ => UpdateStats());
            this.UpdateAsObservable()
                .Subscribe(_ => UpdateStatus());
        }

        private void UpdateOwnershipColor(Owner owner)
        {
            _hitPoints.SetColor( owner switch
            {
                Owner.Player => _playerColor,
                Owner.Ally => _allyColor,
                Owner.Neutral => _neutralColor,
                Owner.Enemy => _enemyColor,
                _ => throw new ArgumentOutOfRangeException(nameof(owner), owner, null)
            });
        }

        private void UpdateStats()
        {
            _hitPoints.UpdatePercent(_unit.Life?.HitPercent ?? 0);
            _shieldPoints.UpdatePercent(_unit.Life?.ShieldPercent ?? 0);
            _energyPoints.UpdatePercent(_unit.Abilities.EnergyPercent);
        }

        private void UpdateScale(float cameraSize)
        {
            float yScale = cameraSize * _verticalScaleMultiplier;
            _canvasRectTransform.localScale = _canvasRectTransform.localScale.WithY(yScale);
        }

        private void UpdateStatus()
        {
            IStatusInfo[] statuses = _unit.Statuses.StatusesInfo;
            IStatusInfo displayedStatus = null;
            int maxPriority = int.MinValue;
            foreach (IStatusInfo status in statuses)
            {
                if ( ! status.Type.ShowDuration || status.Type.ShowDurationPriority < maxPriority)
                    continue;
                displayedStatus = status;
                maxPriority = status.Type.ShowDurationPriority;
            }

            if (displayedStatus == null || displayedStatus.FramesLeft <= 2)
            {
                _status.gameObject.SetActive(false);
                return;
            }

            _status.gameObject.SetActive(true);
            int framesTotal = displayedStatus.RemovalFrame - displayedStatus.RestartFrame;
            float percent = (float) displayedStatus.FramesLeft / framesTotal;
            _status.UpdatePercent(percent);
        }
    }
}