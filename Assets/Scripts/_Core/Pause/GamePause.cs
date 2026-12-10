using System;
using System.Collections.Generic;
using System.Linq;

namespace _Core.Pause
{
    public class GamePause : IPauseReadonly
    {
        private List<object> _sources = new();

        public event Action Paused;
        public event Action Unpaused;
        
        public virtual bool IsPaused
        {
            get
            {
                ValidatePauseSources();
                return _sources.Count > 0;
            }
        }

        public virtual bool IsUnpaused => ! IsPaused;
        
        public void Pause(object source)
        {
            if (IsPausedFrom(source))
                return;
            _sources.Add(source);
            if (_sources.Count == 1)
                Paused?.Invoke();
        }

        public void Unpause(object source)
        {
            if (_sources.Count == 1 && _sources.Remove(source))
                Unpaused?.Invoke();
        }

        public void ToggleFrom(object source)
        {
            if (_sources.Contains(source))
                Unpause(source);
            else
                Pause(source);
        }

        public bool IsPausedFrom(object source) => _sources.Contains(source);
        
        private void ValidatePauseSources()
        {
            _sources = _sources.Where(source => source != null).ToList();
        }
    }
}