using ECS.CommonComponents;
using ECS.EffectComponents;
using ECS.EnemyComponents;
using ECS.WeaponComponents;
using EffectComponents;
using Scellecs.Morpeh;
using UnityEngine;

namespace ECS.CommonSystems
{
    public sealed class EffectSystem : ISystem
    {
        public World World { get; set; }

        private Filter _filter;

        private Stash<EffectRequest> _effectRequestStash;
        private Stash<WeaponEffectsComponent> _weaponEffectsStash;
        private Stash<WeaponComponent> _weaponStash;
        private Stash<PositionComponent> _positionStash;
        private Stash<KnockbackRequest> _knockbackRequestStash;
        private Stash<TraumaStatusComponent> _traumaStatusStash;
        private Stash<UnitTimeScaleRequest> _timeRequestStash;
        private Stash<DamageOverTimeStatusComponent> _damageOverTimeStatusStash;
        private Stash<BurnStatusComponent> _burnStatusStash;
        private Stash<TwistStatusComponent> _twistStatusStash;
        private Stash<EnemyTag> _enemyTagStash;
        private Stash<DeathComponent> _deathStash;

        public void OnAwake()
        {
            _filter = World.Filter
                .With<EffectRequest>()
                .Build();

            _effectRequestStash =
                World.GetStash<EffectRequest>();

            _weaponEffectsStash =
                World.GetStash<WeaponEffectsComponent>();

            _weaponStash =
                World.GetStash<WeaponComponent>();

            _positionStash =
                World.GetStash<PositionComponent>();

            _knockbackRequestStash =
                World.GetStash<KnockbackRequest>();
            _traumaStatusStash = World.GetStash<TraumaStatusComponent>();
            _timeRequestStash = World.GetStash<UnitTimeScaleRequest>();
            _damageOverTimeStatusStash = World.GetStash<DamageOverTimeStatusComponent>();
            _burnStatusStash = World.GetStash<BurnStatusComponent>();
            _twistStatusStash = World.GetStash<TwistStatusComponent>();
            _enemyTagStash = World.GetStash<EnemyTag>();
            _deathStash = World.GetStash<DeathComponent>();
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (Entity requestEntity in _filter)
            {
                EffectRequest request = _effectRequestStash.Get(requestEntity);
                ApplyEffects(request);
                World.RemoveEntity(requestEntity);
            }
        }

        private void ApplyEffects(in EffectRequest request)
        {
            Entity weapon = request.Context.Weapon;
            if (weapon == default || !_weaponEffectsStash.Has(weapon))
                return;

            EffectCollection effects = _weaponEffectsStash.Get(weapon).Effects;
            if (effects == null)
                return;

            if (effects.TryGet<KnockbackEffectRuntime>(EffectType.Knockback, out var knockback))
                CreateKnockbackRequest(request, knockback);

            Entity target = request.Target;
            if (target == default || World.IsDisposed(target) || !_enemyTagStash.Has(target) || _deathStash.Has(target))
                return;

            if (effects.TryGet<FrostEffectRuntime>(EffectType.Frost, out var frost))
                ApplyFrost(target, weapon, frost);

            if (!(request.AppliedDamage > 0f))
                return;

            if (effects.TryGet<TraumaEffectRuntime>(EffectType.Trauma, out var trauma))
                ApplyTrauma(target, weapon, trauma);

            if (effects.TryGet<DamageOverTimeEffectRuntime>(EffectType.Bleed, out var bleed))
                ApplyDamageOverTime(target, weapon, request.Context, bleed);

            if (effects.TryGet<DamageOverTimeEffectRuntime>(EffectType.Shock, out var shock))
                ApplyDamageOverTime(target, weapon, request.Context, shock);

            if (effects.TryGet<BurnEffectRuntime>(EffectType.Burn, out var burn))
                ApplyBurn(target, weapon, request.Context, burn);

            if (effects.TryGet<TwistEffectRuntime>(EffectType.Twist, out var twist))
                ApplyTwist(target, weapon, twist);
        }

        private void ApplyFrost(Entity target, Entity sourceWeapon, FrostEffectRuntime frost)
        {
            float slow = Mathf.Clamp(frost.SlowPercentPerStack, 0f, 100f);
            if (!(slow > 0f) || !(frost.Duration > 0f))
                return;

            _timeRequestStash.Set(World.CreateEntity(), new UnitTimeScaleRequest
            {
                Target = target,
                Source = sourceWeapon,
                Scope = UnitTimeScope.WholeUnit,
                Multiplier = 1f - slow / 100f,
                MaxStacks = frost.MaxStacks,
                Duration = frost.Duration
            });
        }

        private void ApplyDamageOverTime(
            Entity target,
            Entity sourceWeapon,
            DamageContext sourceContext,
            DamageOverTimeEffectRuntime effect)
        {
            int maxStacks = Mathf.Max(1, effect.MaxStacks);
            if (effect.Duration <= 0f || effect.DamagePerStackPerSecond <= 0f)
                return;

            EffectType effectType = effect.Type;
            if (!_damageOverTimeStatusStash.Has(target))
            {
                _damageOverTimeStatusStash.Set(target, new DamageOverTimeStatusComponent
                {
                    Instances = new System.Collections.Generic.List<DamageOverTimeInstance>()
                });
            }

            ref DamageOverTimeStatusComponent status = ref _damageOverTimeStatusStash.Get(target);
            if (status.Instances == null)
                status.Instances = new System.Collections.Generic.List<DamageOverTimeInstance>();

            int index = status.Instances.FindIndex(instance =>
                instance.SourceWeapon == sourceWeapon && instance.EffectType == effectType);
            DamageOverTimeInstance instance = index >= 0
                ? status.Instances[index]
                : new DamageOverTimeInstance { SourceWeapon = sourceWeapon };

            instance.EffectType = effectType;
            instance.MaxStacks = maxStacks;
            instance.Stacks = Mathf.Min(maxStacks, instance.Stacks + 1);
            instance.DamagePerStackPerSecond = effect.DamagePerStackPerSecond;
            instance.RemainingDuration = effect.Duration;
            instance.SourceContext = sourceContext;
            TwistEffectRuntime twistOnDamage = effect.TwistOnDamage;
            instance.ApplyTwistOnDamage = twistOnDamage != null;
            if (twistOnDamage != null)
            {
                instance.TwistShakeAmplitude = twistOnDamage.ShakeAmplitude;
                instance.TwistShakeFrequency = twistOnDamage.ShakeFrequency;
                instance.TwistDuration = twistOnDamage.RefreshDuration;
            }

            if (index >= 0)
                status.Instances[index] = instance;
            else
                status.Instances.Add(instance);
        }

        private void ApplyBurn(
            Entity target,
            Entity sourceWeapon,
            DamageContext sourceContext,
            BurnEffectRuntime burn)
        {
            int maxStacks = Mathf.Max(1, burn.MaxStacks);
            if (burn.Duration <= 0f ||
                burn.DamagePerStackPerSecond <= 0f)
            {
                return;
            }

            if (!_burnStatusStash.Has(target))
            {
                _burnStatusStash.Set(target, new BurnStatusComponent
                {
                    Instances = new System.Collections.Generic.List<BurnInstance>()
                });
            }

            ref BurnStatusComponent status = ref _burnStatusStash.Get(target);
            if (status.Instances == null)
                status.Instances = new System.Collections.Generic.List<BurnInstance>();

            int index = status.Instances.FindIndex(
                instance => instance.SourceWeapon == sourceWeapon);

            BurnInstance instance = index >= 0
                ? status.Instances[index]
                : new BurnInstance
                {
                    SourceWeapon = sourceWeapon,
                    Stacks = 0,
                    TickElapsed = 0f,
                    PendingDamage = 0f,
                    PanicCooldownRemaining = GetPanicInterval(burn, 1, maxStacks)
                };

            instance.MaxStacks = maxStacks;
            instance.Stacks = Mathf.Min(maxStacks, instance.Stacks + 1);
            instance.DamagePerStackPerSecond =
                burn.DamagePerStackPerSecond;
            instance.RemainingDuration = burn.Duration;
            instance.BasePanicInterval = Mathf.Max(0.1f, burn.BasePanicInterval);
            instance.MinPanicInterval = Mathf.Clamp(
                burn.MinPanicInterval,
                0.1f,
                instance.BasePanicInterval);
            instance.PanicDistance = Mathf.Max(0f, burn.PanicDistance);
            instance.PanicSpeedMultiplier = Mathf.Max(1f, burn.PanicSpeedMultiplier);
            instance.PanicBurstDuration = Mathf.Max(0.1f, burn.PanicBurstDuration);
            instance.PanicCooldownRemaining = Mathf.Min(
                instance.PanicCooldownRemaining,
                GetPanicInterval(burn, instance.Stacks, maxStacks));
            instance.SourceContext = sourceContext;

            if (index >= 0)
                status.Instances[index] = instance;
            else
                status.Instances.Add(instance);
        }

        private void ApplyTwist(
            Entity target,
            Entity sourceWeapon,
            TwistEffectRuntime twist)
        {
            if (twist.RefreshDuration <= 0f ||
                twist.ShakeAmplitude <= 0f ||
                twist.ShakeFrequency <= 0f)
            {
                return;
            }

            if (!_twistStatusStash.Has(target))
            {
                _twistStatusStash.Set(target, new TwistStatusComponent
                {
                    Instances = new System.Collections.Generic.List<TwistInstance>()
                });
            }

            ref TwistStatusComponent status =
                ref _twistStatusStash.Get(target);
            if (status.Instances == null)
                status.Instances = new System.Collections.Generic.List<TwistInstance>();

            int index = status.Instances.FindIndex(
                instance => instance.SourceWeapon == sourceWeapon);

            TwistInstance instance = index >= 0
                ? status.Instances[index]
                : new TwistInstance
                {
                    SourceWeapon = sourceWeapon,
                    Phase = Random.Range(0f, Mathf.PI * 2f)
                };

            instance.RemainingDuration = twist.RefreshDuration;
            instance.ShakeAmplitude = Mathf.Max(0f, twist.ShakeAmplitude);
            instance.ShakeFrequency = Mathf.Max(0.1f, twist.ShakeFrequency);

            if (index >= 0)
                status.Instances[index] = instance;
            else
                status.Instances.Add(instance);
        }

        private static float GetPanicInterval(
            BurnEffectRuntime burn,
            int stacks,
            int maxStacks)
        {
            float baseInterval = Mathf.Max(0.1f, burn.BasePanicInterval);
            float minInterval = Mathf.Clamp(
                burn.MinPanicInterval,
                0.1f,
                baseInterval);
            float stackProgress = maxStacks <= 1
                ? 1f
                : Mathf.Clamp01((stacks - 1f) / (maxStacks - 1f));

            return Mathf.Lerp(baseInterval, minInterval, stackProgress);
        }

        private void ApplyTrauma(
            Entity target,
            Entity sourceWeapon,
            TraumaEffectRuntime trauma)
        {
            if (trauma.Duration <= 0f)
                return;

            if (!_traumaStatusStash.Has(target))
            {
                _traumaStatusStash.Set(target, new TraumaStatusComponent
                {
                    Instances = new System.Collections.Generic.List<TraumaInstance>()
                });
            }

            ref TraumaStatusComponent status =
                ref _traumaStatusStash.Get(target);

            if (status.Instances == null)
                status.Instances = new System.Collections.Generic.List<TraumaInstance>();

            int index = status.Instances.FindIndex(
                instance => instance.SourceWeapon == sourceWeapon);

            TraumaInstance instance = index >= 0
                ? status.Instances[index]
                : new TraumaInstance { SourceWeapon = sourceWeapon };

            instance.RemainingDuration = trauma.Duration;
            instance.MovementSlowPercent = Mathf.Max(
                instance.MovementSlowPercent,
                Mathf.Clamp(trauma.MovementSlowPercent, 0f, 100f));
            instance.AttackDamageReductionPercent = Mathf.Max(
                instance.AttackDamageReductionPercent,
                Mathf.Clamp(trauma.AttackDamageReductionPercent, 0f, 100f));

            if (index >= 0)
                status.Instances[index] = instance;
            else
                status.Instances.Add(instance);

            if (instance.MovementSlowPercent > 0f)
            {
                _timeRequestStash.Set(World.CreateEntity(), new UnitTimeScaleRequest
                {
                    Target = target,
                    Source = sourceWeapon,
                    Scope = UnitTimeScope.Movement,
                    Multiplier = 1f - instance.MovementSlowPercent / 100f,
                    Duration = instance.RemainingDuration
                });
            }
        }

        private void CreateKnockbackRequest(
            EffectRequest request,
            KnockbackEffectRuntime knockback)
        {
            Entity weapon =
                request.Context.Weapon;

            if (!_weaponStash.Has(weapon))
                return;

            Entity owner =
                _weaponStash.Get(weapon).Owner;

            bool knockbackFromOwner =
                request.Context.KnockbackOrigin ==
                    KnockbackOriginType.WeaponOwner ||
                !request.HasImpactPosition;

            if ((knockbackFromOwner && !_positionStash.Has(owner)) ||
                !_positionStash.Has(request.Target))
                return;

            Vector3 sourcePosition = knockbackFromOwner
                ? _positionStash.Get(owner).Position
                : request.ImpactPosition;

            Vector3 targetPosition =
                _positionStash.Get(request.Target).Position;

            Vector3 direction =
                targetPosition - sourcePosition;

            direction.z = 0f;

            if (direction.sqrMagnitude <= 0f)
                return;

            direction.Normalize();

            Entity knockbackRequestEntity =
                World.CreateEntity();

            _knockbackRequestStash.Set(
                knockbackRequestEntity,
                new KnockbackRequest
                {
                    Source = owner,
                    Target = request.Target,
                    Direction = direction,
                    Force = knockback.Force
                });
        }

        public void Dispose() { }
    }
}
