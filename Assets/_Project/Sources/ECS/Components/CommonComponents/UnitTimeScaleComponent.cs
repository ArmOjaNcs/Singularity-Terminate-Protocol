using System.Collections.Generic;
using ECS.WeaponComponents;
using Scellecs.Morpeh;

namespace ECS.CommonComponents
{
    public enum UnitTimeScope
    {
        WholeUnit,
        Movement
    }

    public struct UnitTimeScaleRequest : IComponent
    {
        public Entity Target;
        public Entity Source;
        public UnitTimeScope Scope;
        // One source can refresh its modifier or remove it with a multiplier of 1.
        // Combined multipliers are floored at 0.05, including requests for 0.
        public float Multiplier;
        // With stacking enabled, each application adds one factor and refreshes the shared duration.
        public int MaxStacks;
        // Seconds in battle time. Positive infinity keeps the modifier until removed.
        public float Duration;
    }

    public struct UnitTimeScaleComponent : IComponent
    {
        internal List<UnitTimeModifier> Modifiers;
        internal float MovementMultiplier;
        internal float ActionMultiplier;
    }

    internal struct UnitTimeModifier
    {
        public Entity Source;
        public UnitTimeScope Scope;
        public float Multiplier;
        public int Stacks;
        public float RemainingDuration;
    }

    internal readonly struct UnitTime
    {
        private readonly World _world;
        private readonly Stash<UnitTimeScaleComponent> _scales;

        public UnitTime(World world)
        {
            _world = world;
            _scales = world.GetStash<UnitTimeScaleComponent>();
        }

        internal bool TryGetScale(Entity unit, out UnitTimeScaleComponent scale)
        {
            if (unit != default && !_world.IsDisposed(unit) && _scales.Has(unit))
            {
                scale = _scales.Get(unit);
                return true;
            }

            scale = default;
            return false;
        }

        public float GetMovementDeltaTime(Entity unit, float battleDeltaTime)
        {
            return TryGetScale(unit, out var scale)
                ? battleDeltaTime * scale.MovementMultiplier
                : battleDeltaTime;
        }

        public float GetActionDeltaTime(Entity unit, float battleDeltaTime)
        {
            return TryGetScale(unit, out var scale)
                ? battleDeltaTime * scale.ActionMultiplier
                : battleDeltaTime;
        }

        public float AdvanceLaunchTimer(
            Stash<WeaponComponent> weapons,
            Entity weapon,
            float elapsed,
            float battleDeltaTime)
        {
            if (elapsed >= 0f || weapon == default || _world.IsDisposed(weapon) || !weapons.Has(weapon))
                return elapsed + battleDeltaTime;

            if (!TryGetScale(weapons.Get(weapon).Owner, out var scale))
                return elapsed + battleDeltaTime;

            float multiplier = scale.ActionMultiplier;
            elapsed += battleDeltaTime * multiplier;
            // After launch, the remainder of the frame belongs to battle time.
            return elapsed > 0f ? elapsed / multiplier : elapsed;
        }
    }
}
