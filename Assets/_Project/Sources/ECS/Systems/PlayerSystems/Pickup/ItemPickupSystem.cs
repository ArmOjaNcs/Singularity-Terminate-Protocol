using System;
using DG.Tweening;
using ECS.CommonComponents;
using ECS.PlayerComponents;
using ECS.ViewComponents;
using Gameplay.Items;
using Gameplay.View;
using LootConfigs;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.PlayerSystems
{
    public sealed class ItemPickupSystem : ISystem
    {
        private Filter _filter;
        private Stash<ItemPickupComponent> _itemPickupStash;
        private Stash<ItemPickupEvent> _pickupEventStash;

        private Stash<ItemViewComponent> _itemViewStash;
        private Stash<PlayerViewComponent> _playerViewStash;

        private Stash<AddExperienceEvent> _addXpStash;
        private Stash<BattleStatisticComponent> _battleStatisticsStash;
        private Stash<AddHealthEvent> _addHealthStash;
        private Stash<ChestPickupEvent> _chestPickupStash;
        private LootFactory _lootFactory;

        public ItemPickupSystem(LootFactory lootFactory)
        {
            _lootFactory = lootFactory;
        }

        public World World { get; set; }

        public void OnAwake()
        {
            _itemPickupStash = World.GetStash<ItemPickupComponent>();
            _pickupEventStash = World.GetStash<ItemPickupEvent>();
            _addXpStash = World.GetStash<AddExperienceEvent>();
            _battleStatisticsStash = World.GetStash<BattleStatisticComponent>();
            _addHealthStash = World.GetStash<AddHealthEvent>();
            _chestPickupStash = World.GetStash<ChestPickupEvent>();
            _playerViewStash = World.GetStash<PlayerViewComponent>();
            _itemViewStash = World.GetStash<ItemViewComponent>();

            _filter = World.Filter
                .With<ItemPickupComponent>()
                .With<ItemPickupEvent>()
                .Build();
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (var itemEntity in _filter)
            {
                ref var item = ref _itemPickupStash.Get(itemEntity);
                ref var pickupEvent = ref _pickupEventStash.Get(itemEntity);

                Entity looter = pickupEvent.LooterEntity;

                if (World.IsDisposed(looter) || World.IsDisposed(itemEntity) || item.IsPickedUp == true)
                {
                    _pickupEventStash.Remove(itemEntity);
                    continue;
                }

                item.IsPickedUp = true;
                AnimatePickup(itemEntity, looter, item.Config);
            }
        }

        public void Dispose()
        {
        }

        private void AnimatePickup(Entity itemEntity, Entity looter, LootDropItem item)
        {
            if (_playerViewStash.Has(looter) == false || World.IsDisposed(itemEntity))
                return;

            Transform targetTransform = _playerViewStash.Get(looter).View.transform;
            Vector3 targetPosition = targetTransform.position;
            EntityView view = _itemViewStash.Get(itemEntity).View;
            Transform itemTransform = view.transform;
            Vector3 itemPosition = itemTransform.position;
            Vector3 bounceDirection = targetTransform.right;

            bounceDirection.y = 0.6f;

            float bounceDistance = 1.5f;
            Vector3 bounceTarget = itemTransform.position + (bounceDirection * bounceDistance);

            itemTransform.DOMove(bounceTarget, 0.25f)
                .SetTarget(itemTransform)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    float progress = 0f;
                    Vector3 startPosition = itemTransform.position;
                    Tweener flyTween = DOTween.To(() => progress, x => progress = x, 1f, 0.4f)
                                        .SetTarget(itemTransform)
                                        .SetEase(Ease.InQuad);

                    flyTween.OnUpdate(() =>
                    {
                        if (targetTransform != null && flyTween != null)
                            itemTransform.position = Vector3.Lerp(startPosition, targetTransform.position, progress);
                    });

                    _ = flyTween.OnComplete(() =>
                    {
                        if (itemTransform != null)
                            _lootFactory.Release(view);

                        PickupItem(itemEntity, looter, item);
                    });
                });
        }

        private void PickupItem(Entity itemEntity, Entity looter, LootDropItem item)
        {
            if (World.IsDisposed(looter) == false)
            {
                if (item.Type == ItemTypes.ExperienceGem)
                    AddExperience(itemEntity, looter);

                if (item.Type == ItemTypes.LootChest)
                    HandleChestPickup(looter, item);

                if (item.Type == ItemTypes.MoneyCase)
                    AddMoney(itemEntity, item as LootAddValueItem);

                if (item.Type == ItemTypes.MedKit)
                    AddHealth(itemEntity, looter, item as LootAddValueItem);
            }

            if (World.IsDisposed(itemEntity) == false)
                World.RemoveEntity(itemEntity);
        }

        private void AddExperience(Entity itemEntity, Entity looter)
        {
            int xpAmount = _addXpStash.Has(itemEntity) ? _addXpStash.Get(itemEntity).Amount : 0;

            if (xpAmount > 0)
            {
                Entity xpEventEntity = World.CreateEntity();

                _addXpStash.Set(xpEventEntity, new AddExperienceEvent
                {
                    LooterEntity = looter,
                    Amount = xpAmount,
                });
            }
            else
            {
                throw new ArgumentNullException($"Не указано кол-во опыта для {itemEntity}");
            }
        }

        private void HandleChestPickup(Entity looter, LootDropItem item)
        {
            Entity chestPickupEntity = World.CreateEntity();

            _chestPickupStash.Set(chestPickupEntity, new ChestPickupEvent
            {
                Owner = looter,
                Config = item as LootChestDropItem,
            });
        }

        private void AddMoney(Entity itemEntity, LootAddValueItem item)
        {
            Entity addMoneyEventEntity = World.CreateEntity();

            _battleStatisticsStash.Set(addMoneyEventEntity, new BattleStatisticComponent
            {
                GainedCredits = item.Amount,
            });
        }

        private void AddHealth(Entity itemEntity, Entity looter, LootAddValueItem item)
        {
            Entity addMoneyEventEntity = World.CreateEntity();

            _addHealthStash.Set(addMoneyEventEntity, new AddHealthEvent
            {
                LooterEntity = looter,
                Amount = item.Amount,
            });
        }
    }
}
