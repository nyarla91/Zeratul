using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Gameplay.Data.Orders;
using Gameplay.Player;
using Gameplay.Schemes.Values;
using Gameplay.Units;
using UnityEngine;
using Zenject;

namespace Gameplay.Schemes.Actions
{
    public class ActionIssueOrder : SchemeAction
    {
        [SerializeField] private SchemeValue<HashSet<Unit>> _actors;
        [SerializeField] private OrderType _orderType;
        [SerializeField] private SchemeValue<Vector2> _pointTarget;
        [SerializeField] private SchemeValue<Unit> _unitTarget;
        [SerializeField] private bool _queue;
        
        [Inject] private PlayerOrdersDispatcher OrdersDispatcher { get; set; }
        
        public override UniTask Act()
        {
            OrderTarget target = new(_pointTarget?.Value ?? Vector2.zero, _unitTarget?.Value);
            
            foreach (Unit unit in _actors.Value)
            {
                unit.Orders.IssueOrder(new Order(_orderType, unit, target), _queue);
            }
            return UniTask.CompletedTask;
        }

        private void OnValidate()
        {
            string action = _queue ? "Queue" : "Issue";
            
            string unitTarget = _unitTarget?.name;
            string pointTarget = _pointTarget?.name;
            string target = _orderType?.TargetRequirement switch {
                TargetRequirement.Point => $"targeting {pointTarget}",
                TargetRequirement.Unit => $"targeting {unitTarget}",
                TargetRequirement.PointOrUnit => $"targeting [{unitTarget};{pointTarget}]",
                _ => ""
            };
            
            gameObject.name = $"> {action} {_orderType} {target} to {_unitTarget?.name}";
        }
    }
}