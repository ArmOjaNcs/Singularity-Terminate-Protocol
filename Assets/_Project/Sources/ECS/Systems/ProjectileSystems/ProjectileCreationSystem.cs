using ECS.AttackComponents;
using ECS.CommonComponents;
using ECS.ProjectileComponents;
using ECS.WeaponComponents;
using Scellecs.Morpeh;

namespace ECS.ProjectileSystems
{
    public sealed class ProjectileCreationSystem : ISystem
    {
        public World World { get; set; }

        private Filter _requestFilter;
        private Filter _creationFilter;

        private Stash<ProjectileCreationRequestComponent> _requestStash;
        private Stash<ProjectileCreationComponent> _creationStash;
        private Stash<AttackStatusComponent> _attackStatusStash;
        private Stash<WeaponComponent> _weaponStash;
        private UnitTime _unitTime;

        private readonly ProjectileReleaseScheduler _releases;

        public ProjectileCreationSystem(ProjectileReleaseScheduler releases)
        {
            _releases = releases;
        }

        public void OnAwake()
        {
            _requestFilter = World.Filter
                .With<WeaponComponent>()
                .With<ProjectileCreationRequestComponent>()
                .With<ProjectileCreationComponent>()
                .With<AttackStatusComponent>()
                .Build();

            _creationFilter = World.Filter
                .With<WeaponComponent>()
                .With<ProjectileCreationComponent>()
                .With<AttackStatusComponent>()
                .Build();

            _requestStash = World.GetStash<ProjectileCreationRequestComponent>();
            _creationStash = World.GetStash<ProjectileCreationComponent>();
            _attackStatusStash = World.GetStash<AttackStatusComponent>();
            _weaponStash = World.GetStash<WeaponComponent>();
            _unitTime = new UnitTime(World);
        }

        public void OnUpdate(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            foreach (Entity weapon in _requestFilter)
            {
                _requestStash.Remove(weapon);

                ref ProjectileCreationComponent creation =
                    ref _creationStash.Get(weapon);

                ref AttackStatusComponent attackStatus =
                    ref _attackStatusStash.Get(weapon);

                if (creation.IsInitialized || !attackStatus.IsAttacking)
                    continue;

                _releases.Begin(weapon, _unitTime.GetActionDeltaTime(_weaponStash.Get(weapon).Owner, deltaTime));
            }

            foreach (Entity weapon in _creationFilter)
            {
                WeaponComponent weaponComponent = _weaponStash.Get(weapon);
                if (!weaponComponent.Type.UsesSwordAttack() &&
                    (!_creationStash.Get(weapon).IsInitialized || _attackStatusStash.Get(weapon).CreationFinished))
                {
                    continue;
                }

                _releases.Update(weapon, _unitTime.GetActionDeltaTime(weaponComponent.Owner, deltaTime));
            }
        }

        public void Dispose() { }
    }
}
