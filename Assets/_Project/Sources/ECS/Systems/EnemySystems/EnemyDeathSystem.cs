using Core.Game;
using ECS.CommonComponents;
using ECS.CommonSystems;
using ECS.EnemyComponents;
using ECS.ViewComponents;
using Gameplay;
using Gameplay.View;
using Scellecs.Morpeh;

namespace ECS.EnemySystems
{
    public sealed class EnemyDeathSystem : ISystem
    {
        private readonly BattleTime _battleTime;
        public World World { get; set; }

        private Filter _filter;

        private readonly DeathAnimationSubscriptions _deathAnimations;
        private Stash<DeathComponent> _deathStash;
        private Stash<AnimatedCreatureComponent> _animatedCreatureStash;
        private Stash<ViewComponent> _viewStash;
        private Stash<AddLootDropEvent> _lootSpawnStash;
        private Stash<PositionComponent> _positionStash;
        private Stash<StatsComponent> _statsStash;
        private Stash<BattleStatisticComponent> _battleStatsStash;
        private Stash<EnemyDeathTimeScaleComponent> _deathTimeScaleStash;

        public EnemyDeathSystem(BattleTime battleTime)
        {
            _battleTime = battleTime;
            _deathAnimations = new DeathAnimationSubscriptions(OnDeathPerformed);
        }

        public void OnAwake()
        {
            _filter = World.Filter
                .With<EnemyTag>()
                .With<DeathComponent>()
                .With<AnimatedCreatureComponent>()
                .Build();

            _deathStash = World.GetStash<DeathComponent>();
            _animatedCreatureStash = World.GetStash<AnimatedCreatureComponent>();
            _viewStash = World.GetStash<ViewComponent>();
            _lootSpawnStash = World.GetStash<AddLootDropEvent>();
            _positionStash = World.GetStash<PositionComponent>();
            _statsStash = World.GetStash<StatsComponent>();
            _battleStatsStash = World.GetStash<BattleStatisticComponent>();
            _deathTimeScaleStash = World.GetStash<EnemyDeathTimeScaleComponent>();
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (Entity entity in _filter)
            {
                ref DeathComponent death = ref _deathStash.Get(entity);

                if (death.AnimationStarted)
                    continue;

                AnimatedCreature view = _animatedCreatureStash.Get(entity).View;

                if (view == null)
                    continue;

                death.AnimationStarted = true;

                if (_deathTimeScaleStash.Has(entity))
                {
                    EnemyDeathTimeScaleComponent effect = _deathTimeScaleStash.Get(entity);
                    _battleTime.SetTemporaryScale(effect.Multiplier, effect.RealSeconds);
                }

                _deathAnimations.Begin(view);
                SpawnLoot(entity);
            }
        }

        public void Dispose()
        {
            _deathAnimations.Dispose();
        }

        private void OnDeathPerformed(AnimatedCreature view)
        {
            Entity entity = view.Entity;

            if (entity == default)
                return;

            if (_viewStash.Has(entity))
            {
                ViewComponent viewComponent = _viewStash.Get(entity);

                if (viewComponent.View != null)
                    viewComponent.View.SetActive(false);
            }

            AddKilledStatistics();
            EntityCleanup.Request(World, entity);
        }

        private void AddKilledStatistics()
        {
            Entity battleStats = World.CreateEntity();

            _battleStatsStash.Set(battleStats, new BattleStatisticComponent
            {
                IsKilledEnemy = true,
            });
        }

        private void SpawnLoot(Entity entity)
        {
            if (_statsStash.Has(entity) && _positionStash.Has(entity))
            {
                Entity lootSpawner = World.CreateEntity();
                PositionComponent position = _positionStash.Get(entity);
                StatsComponent stats = _statsStash.Get(entity);

                _lootSpawnStash.Set(lootSpawner, new AddLootDropEvent
                {
                    Position = position.Position,
                    CreatureType = stats.CreatureType,
                });
            }
        }
    }
}
