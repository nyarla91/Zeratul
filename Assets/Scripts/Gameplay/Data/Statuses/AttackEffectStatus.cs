using Gameplay.Data.Effects;
using Gameplay.Units;
using UnityEngine;

namespace Gameplay.Data.Statuses
{
    [CreateAssetMenu(menuName = "Gameplay Data/Statuses/Attack Effect", order = 0)]
    public class AttackEffectStatus : StatusType
    {
        [SerializeField] private bool _triggerOnce;
        [SerializeField] private EffectTargetingUnit[] _targetEffects;
        [SerializeField] private EffectTargetingUnit[] _attackerEffects;
        
        public override void OnAdd(Status status)
        {
            if ( ! status.Host.CanAttack)
                return;
            status.Host.Attack.Struck += ApplyEffects;
        }

        public override void OnUpdate(Status status)
        {
            
        }

        public override void OnRemove(Status status)
        {
            if ( ! status.Host.CanAttack)
                return;
            status.Host.Attack.Struck -= ApplyEffects;
        }

        private void ApplyEffects(Unit attacker, Unit target)
        {
            foreach (EffectTargetingUnit effect in _attackerEffects)
            {
                effect.Apply(attacker, attacker);
            }
            foreach (EffectTargetingUnit effect in _targetEffects)
            {
                effect.Apply(attacker, target);
            }
            if (_triggerOnce)
                attacker.Statuses.RemoveStatus(this);
        }
    }
}