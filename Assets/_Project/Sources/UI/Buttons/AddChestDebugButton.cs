using System.Collections.Generic;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using Gameplay.Items;
using Gameplay.Navigation;
using Scellecs.Morpeh;
using UnityEngine;
using Zenject;

namespace UI
{
    public class AddChestDebugButton : UIButton
    {
        private World _world;
        private Filter _playerPositionFilter;
        private Stash<PositionComponent> _positionStash;
        private LootFactory _lootFactory;

        [Inject]
        public void Construct(World world)
        {
            _world = world;
            _playerPositionFilter = _world.Filter
                .With<PlayerTag>()
                .With<PositionComponent>()
                .Build();

            _positionStash = _world.GetStash<PositionComponent>();
        }

        public void Setup(LootFactory lootFactory)
        {
            _lootFactory = lootFactory;
        }

        public override void HandleClick()
        {
            foreach (var playerEntity in _playerPositionFilter)
            {
                Vector3 playerPosition = _positionStash.Get(playerEntity).Position;
                Vector3 spawnPosition = playerPosition + (Vector3.right * 5f);

                _lootFactory.Create(CreatureType.DropDebugEnemy, spawnPosition);
            }
        }
    }
}