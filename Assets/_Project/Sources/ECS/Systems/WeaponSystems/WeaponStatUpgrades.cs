using System;
using ECS.AttackComponents;
using Scellecs.Morpeh;
using UpgradeConfigs;

namespace ECS.WeaponSystems
{
    internal sealed class WeaponStatUpgrades
    {
        private readonly Stash<AttackComponent> _attackStash;
        private readonly Stash<SwordAttackComponent> _swordStash;

        public WeaponStatUpgrades(World world)
        {
            _attackStash = world.GetStash<AttackComponent>();
            _swordStash = world.GetStash<SwordAttackComponent>();
        }

        public void Apply(Entity weaponEntity, WeaponStatUpgradeConfig config)
        {
            ref AttackComponent attack = ref _attackStash.Get(weaponEntity);
            int amount = config.Amount;

            switch (config.Stat)
            {
                case WeaponStats.CyclesPerAttack:
                    attack.CyclesPerAttack = AddCapped(attack.CyclesPerAttack, amount, attack.MaxCyclesPerAttack);
                    break;
                case WeaponStats.ShotsPerCycle:
                    attack.ShotsPerCycle = AddCapped(attack.ShotsPerCycle, amount, attack.MaxShotsPerCycle);
                    break;
                case WeaponStats.Pierce:
                    attack.Pierce += amount;
                    break;
                case WeaponStats.AttackDuration:
                    attack.Trajectory.Duration += PercentDelta(attack.Trajectory.Duration, amount);
                    break;
                case WeaponStats.CycleInterval:
                    attack.CycleInterval += PercentDelta(attack.CycleInterval, amount);
                    break;
                case WeaponStats.Damage:
                    attack.Damage += amount;
                    break;
                case WeaponStats.AttackCooldown:
                    attack.AttackCooldown -= PercentDelta(attack.AttackCooldown, amount);
                    break;
                case WeaponStats.DistanceFromSource:
                    attack.Geometry.DistanceFromSource += PercentDelta(attack.Geometry.DistanceFromSource, amount);
                    AttackGeometry.Recalculate(ref attack);
                    break;
                case WeaponStats.RicochetTargetSearchRadius:
                    attack.RicochetTargetSearchRadius += PercentDelta(attack.RicochetTargetSearchRadius, amount);
                    break;
                case WeaponStats.TargetSearchRadius:
                    attack.TargetSearchRadius += PercentDelta(attack.TargetSearchRadius, amount);
                    break;
                case WeaponStats.ProjectileSpeed:
                    attack.ProjectileSpeed += PercentDelta(attack.ProjectileSpeed, amount);
                    break;
                case WeaponStats.ProjectileLifetime:
                    attack.Geometry.ProjectileLifetime += PercentDelta(attack.Geometry.ProjectileLifetime, amount);
                    AttackGeometry.Recalculate(ref attack);
                    break;
                case WeaponStats.ProjectileScale:
                    attack.Geometry.ProjectileScaleBonusPercent += amount;
                    AttackGeometry.Recalculate(ref attack);
                    if (_swordStash.Has(weaponEntity))
                        _swordStash.Get(weaponEntity) = attack.Geometry.GetSwordAttack(attack);
                    break;

                case WeaponStats.Homing:
                    attack.HomingEnabled = true;
                    break;
                default:
                    break;
            }
        }

        private static int AddCapped(int current, int amount, int max)
        {
            return (int)Math.Min(Math.Max(1, max), Math.Max(0L, (long)current + amount));
        }

        private static float PercentDelta(float value, int amount)
        {
            return (float)Math.Round(value * (amount / 100f), 2);
        }
    }
}
