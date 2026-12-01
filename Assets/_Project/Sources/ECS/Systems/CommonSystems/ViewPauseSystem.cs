using ECS.ProjectileComponents;
using ECS.ViewComponents;
using Gameplay.View;
using Scellecs.Morpeh;

namespace ECS.CommonSystems
{
    public sealed class ViewPauseSystem
    {
        private readonly Filter _views;
        private readonly Filter _projectiles;
        private readonly Stash<ViewComponent> _viewStash;
        private readonly Stash<ProjectileViewComponent> _projectileViewStash;

        public ViewPauseSystem(World world)
        {
            _views = world.Filter.With<ViewComponent>().Build();
            _projectiles = world.Filter.With<ProjectileViewComponent>().Build();
            _viewStash = world.GetStash<ViewComponent>();
            _projectileViewStash = world.GetStash<ProjectileViewComponent>();
        }

        public void SetPaused(bool paused)
        {
            foreach (Entity entity in _views)
                SetPaused(_viewStash.Get(entity).View, paused);

            foreach (Entity entity in _projectiles)
                SetPaused(_projectileViewStash.Get(entity).View, paused);
        }

        private static void SetPaused(AnimatedView view, bool paused)
        {
            if (view == null)
                return;

            if (paused)
                view.Pause();
            else
                view.Play();
        }
    }
}
