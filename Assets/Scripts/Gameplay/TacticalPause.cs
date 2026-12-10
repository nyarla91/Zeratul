using _Core.Pause;
using Zenject;

namespace Gameplay
{
    public class TacticalPause : GamePause
    {
        [Inject] private GamePause SystemPause { get; set; }
        [Inject] private CutscenePause CutscenePause { get; set; }

        public override bool IsPaused => (IsPausedSelf && CutscenePause.IsUnpaused) || SystemPause.IsPaused;
        
        public bool IsPausedSelf => base.IsPaused;

        public override bool IsUnpaused => ! IsPaused;
    }
}