using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using _Core;
using _Core.Pause;
using Cysharp.Threading.Tasks;
using Gameplay.Data;
using Gameplay.Data.Orders;
using Save.Data.Units;
using UniRx;
using UniRx.Triggers;
using UnityEngine;

namespace Gameplay.Units
{
    public class UnitOrders : UnitComponent
    {
        protected override string LoadKey => UnitOrdersSaveSystem.LoadKey;

        private readonly IPauseReadonly _tacticalPause;
        private readonly GameDataRegistry _gameDataRegistry;
        private readonly IGetUnitByIdService _getUnitByIdService;
        
        private readonly Queue<Order> _ordersQueue = new();
        private CancellationTokenSource _currentOrderCts;
        private UniTask _currentOrderTask;
        
        public Order CurrentOrder { get; private set; }

        public Order[] OrdersQueue => _ordersQueue.ToArray();
        public bool IsIdle => CurrentOrder == null;

        public event Action LeftIdle;
        public event Action<Order> CurrentOrderUpdated;
        public event Action<string> OrderCancelled;
        
        public UnitOrders(Unit unit, IPauseReadonly tacticalPause, CutscenePause cutscenePause, GameDataRegistry gameDataRegistry, IGetUnitByIdService getUnitByIdService) : base(unit)
        {
            _tacticalPause = tacticalPause;
            _gameDataRegistry = gameDataRegistry;
            _getUnitByIdService = getUnitByIdService;

            cutscenePause.Paused += ClearAllOrders;
            
            Unit.FixedUpdateAsObservable()
                .Where(_ => tacticalPause.IsUnpaused)
                .Where(_ => CurrentOrder != null)
                .Subscribe(_ => TryCancelCurrentOrder());
            
            Unit.FixedUpdateAsObservable()
                .Where(_ => tacticalPause.IsUnpaused)
                .Where(_ => _currentOrderTask.GetAwaiter().IsCompleted)
                .Where(_ => CurrentOrder == null)
                .Where(_ => _ordersQueue.Count > 0)
                .Subscribe(_ => TryCarryOutNextOrder());

            Unit.Alliance.OwnerUpdated += _ => ClearAllOrders();
        }

        public override IUnitSaveSystem Save()
        {
            OrderSaveData[] queue = OrdersQueue
                .Prepend(CurrentOrder)
                .Where(o => o != null)
                .Select(OrderToSaveData)
                .ToArray();
            
            
            return new UnitOrdersSaveSystem(queue);
        }

        public override void ReproduceFromSave(UnitSaveData saveData)
        {
            UnitOrdersSaveSystem system = GetSaveSystem<UnitOrdersSaveSystem>(saveData);
            foreach (OrderSaveData orderSaveData in system.queue)
            {
                Order order = OrderFromSaveData(orderSaveData);
                IssueOrder(order, true);
            }
        }

        public void IssueSmartOrder(OrderTarget target, bool queue)
        {
            foreach (OrderType orderType in UnitType.AvailableOrders)
            {
                if ( ! orderType || ! orderType.IsValidForSmartOrder(target))
                    continue;
                IssueOrder(new Order(orderType, Unit, target), queue);
                break;
            }
        }

        public void IssueOrder(Order order,  bool queue)
        {
            if (order == null)
                return;
            if ( ! UnitType.AvailableOrders.Contains(order.Type))
                return;
            if ( ! order.CanBeIssued(out string _))
                return;
            if (IsIdle)
                LeftIdle?.Invoke();
            
            if ( ! queue)
            {
                if (_tacticalPause.IsUnpaused && order.TryCarryOutImmediately())
                    return;
                ClearAllOrders();
            }
            _ordersQueue.Enqueue(order);
        }

        private void TryCancelCurrentOrder()
        {
            if (_currentOrderTask.GetAwaiter().IsCompleted)
            {
                CompleteCurrentOrder();
                return;
            }

            if ( ! CurrentOrder.MustBeCanceled(out string errorMessage))
                return;
            
            CompleteCurrentOrder();
            OrderCancelled?.Invoke(errorMessage);
        }

        public void CompleteCurrentOrder()
        {
            _currentOrderCts?.Cancel();
            CurrentOrder = null;
            CurrentOrderUpdated?.Invoke(CurrentOrder);
        }

        private bool TryCarryOutNextOrder()
        {
            if (CurrentOrder != null)
                return false;
            Order nextOrder = _ordersQueue.Dequeue();
            if (nextOrder.MustBeCanceled(out string errorMessage))
            {
                OrderCancelled?.Invoke(errorMessage);
                return false;
            }
            CurrentOrder = nextOrder;
            CurrentOrderUpdated?.Invoke(CurrentOrder);
            _currentOrderCts = new CancellationTokenSource();
            _currentOrderTask = CurrentOrder.CarryOut(_currentOrderCts.Token);
            return true;
        }

        private void ClearAllOrders()
        {
            CompleteCurrentOrder();
            CurrentOrderUpdated?.Invoke(CurrentOrder);
            _ordersQueue.Clear();
        }

        private OrderSaveData OrderToSaveData(Order order)
        {
            string orderType = order.Type.name;
            int targetUnit = order.Target.Unit?.Id ?? -1;
            SerializableVector2 targetPoint = SerializableVector2.FromVector2(order.Target.Point);
            return new OrderSaveData(orderType, targetUnit, targetPoint);
        }

        private Order OrderFromSaveData(OrderSaveData saveData)
        {
            OrderType orderType = _gameDataRegistry.Get<OrderType>(saveData.orderType);
            Unit targetUnit = _getUnitByIdService.GetUnitById(saveData.targetUnit);
            Vector2 targetPoint = saveData.targetPoint.ToVector2();
            return new Order(orderType, Unit, new OrderTarget(targetPoint, targetUnit));
        }
    }
}