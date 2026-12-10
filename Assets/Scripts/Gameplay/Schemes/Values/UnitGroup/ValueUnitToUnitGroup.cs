using System.Collections.Generic;
using Gameplay.Units;
using UnityEngine;
using Zenject;

namespace Gameplay.Schemes.Values.UnitGroup
{
    public class ValueUnitToUnitGroup : SchemeValue<HashSet<Unit>>
    {
        [SerializeField] private SchemeValue<Unit> _unit;

        [Inject] private UnitPool UnitPool { get; set; }

        public override HashSet<Unit> Value => new() {_unit?.Value};

        private void OnValidate()
        {
            gameObject.name = $"({_unit?.name} to Unit Group)";
        }
    }
}