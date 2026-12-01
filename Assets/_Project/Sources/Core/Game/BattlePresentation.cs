using System;
using Cinemachine;
using ECS.PlayerComponents;
using ECS.PlayerSystems;
using Gameplay.View;
using Scellecs.Morpeh;
using UI;
using UnityEngine;

namespace Core.Game
{
    public sealed class BattlePresentation
    {
        private readonly CinemachineVirtualCamera _camera;
        private readonly PolygonCollider2D _cameraBounds;
        private readonly LevelBar _levelBar;
        private readonly EquipPanel _equipPanel;
        private readonly TimerPanel _timerPanel;

        private Entity _playerEntity;

        public BattlePresentation(
            CinemachineVirtualCamera camera,
            PolygonCollider2D cameraBounds,
            LevelBar levelBar,
            EquipPanel equipPanel,
            TimerPanel timerPanel)
        {
            _camera = camera;
            _cameraBounds = cameraBounds;
            _levelBar = levelBar;
            _equipPanel = equipPanel;
            _timerPanel = timerPanel;
        }

        public Entity PlayerEntity => _playerEntity;

        public void BindPlayer(GameObject player, World world)
        {
            AttachCamera(player.transform);

            _playerEntity = player.GetComponent<AnimatedCreature>().Entity;
            Stash<PlayerExperienceComponent> experience = world.GetStash<PlayerExperienceComponent>();
            Stash<PlayerInventoryComponent> inventory = world.GetStash<PlayerInventoryComponent>();

            if (experience.Has(_playerEntity))
                _levelBar.Setup(experience.Get(_playerEntity));

            if (inventory.Has(_playerEntity))
                _equipPanel.Setup(inventory.Get(_playerEntity));
        }

        public void BindTimer(IObservable<float> currentTime)
        {
            _timerPanel.Bind(currentTime);
        }

        private void AttachCamera(Transform player)
        {
            if (_camera == null)
                throw new InvalidOperationException("The battle camera is missing.");

            _camera.LookAt = player;
            _camera.Follow = player;

            CinemachineConfiner2D confiner = _camera.GetComponent<CinemachineConfiner2D>();
            if (confiner != null && _cameraBounds != null)
            {
                confiner.m_BoundingShape2D = _cameraBounds.GetComponent<Collider2D>();
                confiner.InvalidateCache();
            }
        }
    }
}
