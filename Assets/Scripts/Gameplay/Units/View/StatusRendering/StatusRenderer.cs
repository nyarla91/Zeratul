using System;
using _Core;
using UniRx;
using UniRx.Triggers;
using UnityEngine;
using Zenject;

namespace Gameplay.Units.View.StatusRendering
{
    public abstract class StatusRenderer : PoolElement<StatusRenderer>
    {
        [SerializeField] private DisplayBehaviour _playerDisplayBehaviour;
        [SerializeField] private DisplayBehaviour _enemyDisplayBehaviour;
        [SerializeField] private bool _visibleInFogOfWar;
        [SerializeField] private bool _visibleInCutscene = true;
        [SerializeField] private bool _ignoreCloak;
        [SerializeField] private bool _ignoreLocked;
        [SerializeField] private bool _ignoreSimulation;
        
        public IStatusInfo Status { get; set; }
        
        [Inject] private CutscenePause CutscenePause { get; set; }

        protected bool IsVisible
        {
            get
            {
                if (Status == null)
                    return false;
                
                Unit host = Status.Host;
                
                if ( ! _ignoreSimulation && ! host.IsSimulated)
                    return false;
                
                if ( ! _visibleInFogOfWar && ! host.IsVisibleToPlayer)
                    return false;

                if ( ! _visibleInCutscene && CutscenePause.IsPaused)
                    return false;

                if ( ! _ignoreCloak && ! host.CanBeTargetedByPlayer)
                    return false;
                
                if ( ! _ignoreLocked && Status.IsLocked)
                    return false;
                
                DisplayBehaviour displayBehaviour = host.Alliance.IsFriendly(Owner.Player)
                    ? _playerDisplayBehaviour
                    : _enemyDisplayBehaviour;

                return displayBehaviour switch
                {
                    DisplayBehaviour.Always => true,
                    DisplayBehaviour.WhenHighlighted => host.IsHighlighted,
                    DisplayBehaviour.WhenSelected => host.IsSelected,
                    DisplayBehaviour.WhenHighlightedOrSelected => host.IsHighlighted || host.IsSelected,
                    _ => throw new ArgumentOutOfRangeException()
                };
            }
        }

        public override void Init(PoolFactory<StatusRenderer> factory, GameObject prefab)
        {
            base.Init(factory, prefab);
            this.UpdateAsObservable()
                .Where(v => IsSpawned)
                .Subscribe(_ => UpdateVisibility(IsVisible));
            UpdateVisibility(IsVisible);
        }

        public override void OnSpawn()
        {
            UpdateVisibility(IsVisible);
        }

        protected override void OnDespawn()
        {
            Status = null;
        }
        
        protected abstract void UpdateVisibility(bool isVisible);

        private enum DisplayBehaviour
        {
            Always,
            WhenHighlighted,
            WhenSelected,
            WhenHighlightedOrSelected
        }
    }
}