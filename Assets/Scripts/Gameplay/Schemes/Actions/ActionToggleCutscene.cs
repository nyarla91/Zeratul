using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace Gameplay.Schemes.Actions
{
    public class ActionToggleCutscene : SchemeAction
    {
        [Inject] private CutscenePause CutscenePause { get; set; }
        
        public override UniTask Act()
        {
            CutscenePause.ToggleFrom(CutscenePause);
            return UniTask.CompletedTask;
        }

        private void OnValidate()
        {
            gameObject.name = "> Toggle cutscene";
        }
    }
}