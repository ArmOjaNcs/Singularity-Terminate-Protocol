using System;
using System.Collections.Generic;
using Core.Game;
using DG.Tweening;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using ECS.PlayerSystems;
using ECS.ViewComponents;
using Gameplay.View;
using LootConfigs;
using Scellecs.Morpeh;
using UnityEngine;
using Zenject;

namespace Gameplay.Items
{
    public sealed class LootFactory
    {
        private readonly World _world;
        private readonly Dictionary<string, ObjectPool<EntityView>> _poolMap = new ();
        private readonly List<ObjectPool<EntityView>> _pools = new ();
        private readonly Transform _container;

        private readonly Stash<ItemPickupComponent> _itemStash;
        private readonly Stash<PositionComponent> _positionStash;
        private readonly Stash<ItemViewComponent> _viewStash;

        private readonly Stash<AddExperienceEvent> _addExperienceEvent;

        private LootDropDatabase _dropDatabase;
        private LootDatabase _lootDatabase;

        public LootFactory(
            World world,
            LootDropDatabase dropDatabase,
            LootDatabase lootDatabase,
            [Inject(Id = "LootContainer")] Transform container)
        {
            _world = world;

            _dropDatabase = dropDatabase;
            _lootDatabase = lootDatabase;

            _container = container;

            _itemStash = world.GetStash<ItemPickupComponent>();

            _positionStash = world.GetStash<PositionComponent>();
            _viewStash = world.GetStash<ItemViewComponent>();
            _addExperienceEvent = world.GetStash<AddExperienceEvent>();

            InitializeConfigs();
        }

        public void Create(CreatureType enemyType, Vector3 position, bool isDropRequired = false)
        {
            var lootList = _dropDatabase.GetLootForEnemy(enemyType);
            bool isItemCreated = false;

            if (lootList == null || lootList.Count == 0)
            {
                Debug.LogWarning($"Не указаны предметы дропа с врага {enemyType}");
                return;
            }

            foreach (PossibleDropsEntry loot in lootList)
            {
                if (loot.DropChance == 0)
                    continue;

                if (loot.DropChance == 100)
                {
                    CreateItem(loot, position);
                    isItemCreated = true;
                    continue;
                }

                float randomRoll = UnityEngine.Random.Range(0f, 100f);

                if (randomRoll < loot.DropChance)
                {
                    CreateItem(loot, position);
                    isItemCreated = true;
                    return;
                }
            }

            if (isDropRequired && isItemCreated == false)
                CreateItem(lootList[0], position);
        }

        public void Release(EntityView view)
        {
            string cleanName = view.name.Replace("(Clone)", string.Empty).Trim();

            if (_poolMap.TryGetValue(cleanName, out var pool))
                pool.Release(view);
        }

        private void CreateItem(PossibleDropsEntry loot, Vector3 position)
        {
            Entity entity = _world.CreateEntity();
            LootDropItem item = loot.Item;

            _itemStash.Set(entity, new ItemPickupComponent
            {
                Config = item,
            });

            _positionStash.Set(entity, new PositionComponent { Position = position });

            EntityView itemObject = GetItem(item.Prefab, position);

            _viewStash.Set(entity, new ItemViewComponent { View = itemObject });

            if (item is LootAddValueItem expItem)
                _addExperienceEvent.Set(entity, new AddExperienceEvent { Amount = expItem.Amount });

            AnimateDrop(itemObject.transform);
        }

        private void AnimateDrop(Transform transform)
        {
            float jumpPower = 1.2f;
            int numJumps = 1;
            float duration = 0.2f;

            float minRadius = 0.4f;
            float maxRadius = 0.8f;

            Vector3 startPosition = transform.position;
            Vector3 targetScale = transform.localScale;

            Vector2 randomDir = UnityEngine.Random.insideUnitCircle.normalized;
            float randomDist = UnityEngine.Random.Range(minRadius, maxRadius);
            Vector2 offset = randomDir * randomDist;
            Vector3 targetPos = startPosition + new Vector3(offset.x, offset.y, 0);

            transform.localScale = Vector3.zero;

            Sequence jumpSequence = DOTween.Sequence();

            jumpSequence.Append(transform.DOJump(targetPos, jumpPower, numJumps, duration).SetEase(Ease.OutQuad));
            jumpSequence.Join(transform.DOScale(targetScale, duration * 0.4f).SetEase(Ease.OutBack));
        }

        private void InitializeConfigs()
        {
            if (_lootDatabase == null || _lootDatabase.LootItems.Count == 0)
                throw new ArgumentNullException(nameof(_lootDatabase));

            foreach (LootDropItem config in _lootDatabase.LootItems)
            {
                _pools.Add(
                    new ObjectPool<EntityView>(
                        config.Prefab,
                        config.PoolCapacity,
                        _container));
            }

            foreach (var pool in _pools)
                _poolMap.Add(pool.Prefab.name, pool);
        }

        private EntityView GetItem(EntityView prefab, Vector3 position)
        {
            ObjectPool<EntityView> pool = _pools.Find(item => item.Prefab == prefab);

            EntityView itemObject = pool.GetElement();

            itemObject.transform.position = position;
            itemObject.transform.rotation = Quaternion.identity;
            itemObject.transform.localScale = pool.InitScale;

            itemObject.gameObject.SetActive(true);

            return itemObject;
        }
    }
}
