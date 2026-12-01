using ECS.CommonSystems;
using Scellecs.Morpeh;

namespace Core.Game
{
    public sealed class BattlePause
    {
        private readonly World _world;
        private readonly ViewPauseSystem _views;
        private readonly BattleTime _battleTime;
        private bool _updatesWereEnabled;

        public BattlePause(World world, ViewPauseSystem views, BattleTime battleTime)
        {
            _world = world;
            _views = views;
            _battleTime = battleTime;
        }

        public bool IsPaused { get; private set; }

        public bool TryPause()
        {
            if (IsPaused || _world.IsNullOrDisposed())
                return false;

            _updatesWereEnabled = _world.UpdateByUnity;
            _world.UpdateByUnity = false;
            IsPaused = true;
            _battleTime.SetCountdownPaused(true);
            _views.SetPaused(true);
            return true;
        }

        public void Resume()
        {
            if (!IsPaused)
                return;

            if (!_world.IsNullOrDisposed())
            {
                _views.SetPaused(false);
                _world.UpdateByUnity = _updatesWereEnabled;
            }

            _battleTime.SetCountdownPaused(false);
            IsPaused = false;
        }
    }
}
