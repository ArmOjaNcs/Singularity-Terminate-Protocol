using System.Collections;
using System.Collections.Generic;
using ECS.DamageComponents;
using ECS.DebugComponents;
using ECS.PlayerComponents;
using Scellecs.Morpeh;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace UI
{
    public class DamageDebugButton : UIButton
    {
        [SerializeField] private TMP_InputField _input;
        private World _world;
        private Filter _playerFilter;
        private Stash<DamageRequest> _damageRequestStash;

        [Inject]
        public void Construct(World world)
        {
            _world = world;
            _playerFilter = _world.Filter.With<PlayerTag>().Build();
            _damageRequestStash = _world.GetStash<DamageRequest>();
        }

        public override void HandleClick()
        {
            foreach (var playerEntity in _playerFilter)
            {
                if (float.TryParse(_input.text, out float damage))
                {
                    Entity damageEntity = _world.CreateEntity();

                    _damageRequestStash.Set(damageEntity, new DamageRequest
                    {
                        Target = playerEntity,
                        Damage = damage,
                    });
                }
            }
        }
    }
}