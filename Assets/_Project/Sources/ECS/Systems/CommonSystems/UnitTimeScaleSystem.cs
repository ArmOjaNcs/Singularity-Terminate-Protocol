using System;
using System.Collections.Generic;
using ECS.CommonComponents;
using ECS.ViewComponents;
using Scellecs.Morpeh;

namespace ECS.CommonSystems
{
    public sealed class UnitTimeScaleSystem : ISystem
    {
        private const float MinimumMultiplier = 0.05f;

        private Filter _activeUnits;
        private Filter _requests;
        private Filter _views;
        private Stash<UnitTimeScaleComponent> _timeStash;
        private Stash<UnitTimeScaleRequest> _requestStash;
        private Stash<AnimatedCreatureComponent> _viewStash;
        private UnitTime _unitTime;

        public World World { get; set; }

        public void OnAwake()
        {
            _activeUnits = World.Filter.With<UnitTimeScaleComponent>().Build();
            _requests = World.Filter.With<UnitTimeScaleRequest>().Build();
            _views = World.Filter.With<AnimatedCreatureComponent>().Build();
            _timeStash = World.GetStash<UnitTimeScaleComponent>();
            _requestStash = World.GetStash<UnitTimeScaleRequest>();
            _viewStash = World.GetStash<AnimatedCreatureComponent>();
            _unitTime = new UnitTime(World);
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (Entity unit in _activeUnits)
            {
                List<UnitTimeModifier> modifiers = _timeStash.Get(unit).Modifiers;
                bool expired = false;
                for (int i = modifiers.Count - 1; i >= 0; i--)
                {
                    UnitTimeModifier modifier = modifiers[i];
                    modifier.RemainingDuration -= deltaTime;
                    if (modifier.RemainingDuration <= 0f)
                    {
                        modifiers.RemoveAt(i);
                        expired = true;
                        continue;
                    }

                    modifiers[i] = modifier;
                }

                if (expired)
                    StoreMultiplier(unit, modifiers);
            }

            foreach (Entity requestEntity in _requests)
            {
                ApplyRequest(_requestStash.Get(requestEntity));
                World.RemoveEntity(requestEntity);
            }

            foreach (Entity unit in _views)
            {
                var view = _viewStash.Get(unit).View;
                if (view == null)
                    continue;

                if (_unitTime.TryGetScale(unit, out var scale))
                    view.SetTimeScales(scale.MovementMultiplier, scale.ActionMultiplier);
                else
                    view.SetTimeScales(1f, 1f);
            }
        }

        private void ApplyRequest(UnitTimeScaleRequest request)
        {
            Entity target = request.Target;
            if (target == default || World.IsDisposed(target) ||
                !(request.Multiplier >= 0f) || float.IsInfinity(request.Multiplier) ||
                (request.Scope != UnitTimeScope.Movement && request.Scope != UnitTimeScope.WholeUnit))
                return;

            bool remove = request.Multiplier == 1f;
            if (!remove && !(request.Duration > 0f))
                return;

            bool hasModifiers = _timeStash.Has(target);
            if (remove && !hasModifiers)
                return;

            var modifiers = hasModifiers
                ? _timeStash.Get(target).Modifiers
                : new List<UnitTimeModifier>(1);
            int index = modifiers.FindIndex(modifier =>
                modifier.Source == request.Source && modifier.Scope == request.Scope);
            if (remove)
            {
                if (index >= 0)
                    modifiers.RemoveAt(index);
            }
            else
            {
                int maxStacks = Math.Max(1, request.MaxStacks);
                int oldStacks = index >= 0 ? modifiers[index].Stacks : 0;
                int stacks = Math.Min(oldStacks, maxStacks - 1) + 1;
                var modifier = new UnitTimeModifier
                {
                    Source = request.Source,
                    Scope = request.Scope,
                    Multiplier = (float)Math.Pow(request.Multiplier, stacks),
                    Stacks = stacks,
                    RemainingDuration = request.Duration
                };
                if (index >= 0)
                    modifiers[index] = modifier;
                else
                    modifiers.Add(modifier);
            }

            StoreMultiplier(target, modifiers);
        }

        private void StoreMultiplier(Entity unit, List<UnitTimeModifier> modifiers)
        {
            if (modifiers.Count == 0)
            {
                _timeStash.Remove(unit);
                return;
            }

            double movementMultiplier = 1d;
            double actionMultiplier = 1d;
            foreach (UnitTimeModifier modifier in modifiers)
            {
                movementMultiplier *= modifier.Multiplier;
                if (modifier.Scope == UnitTimeScope.WholeUnit)
                    actionMultiplier *= modifier.Multiplier;
            }

            _timeStash.Set(unit, new UnitTimeScaleComponent
            {
                Modifiers = modifiers,
                MovementMultiplier = ClampMultiplier(movementMultiplier),
                ActionMultiplier = ClampMultiplier(actionMultiplier)
            });
        }

        private static float ClampMultiplier(double multiplier)
        {
            return (float)Math.Max(MinimumMultiplier, Math.Min(float.MaxValue, multiplier));
        }

        public void Dispose() { }
    }
}
