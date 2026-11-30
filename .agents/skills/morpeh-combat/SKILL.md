---
name: morpeh-combat
description: Develop or debug weapons, projectile patterns, hit effects, and combat timing in the Singularity-Terminate Protocol Unity project. Use for changes that touch the Morpeh combat pipeline, its Unity assets, or parity between Battle and WeaponTest.
---

# Morpeh combat

This project uses Unity 2022.3 and Scellecs.Morpeh. Read `Packages/manifest.json` and the closest implementation before choosing APIs. Paths below are relative to `Assets/_Project`.

## Find the existing path

- For a weapon or an upgrade, find the matching assets under `Sources/Configs/WeaponConfigs` and `Sources/Configs/UpgradeConfigs`. Follow `Sources/Gameplay/Weapon/WeaponFactory.cs` into the attack components and the registration in `Sources/Configs/ProjectileConfigs/ProjectileDatabase.cs`. Reuse the existing pattern, trajectory, or creator when it already models the behavior.
- For firing cadence, trace `AttackCooldownSystem`, `AttackSystem`, `AttackExecutionSystem`, and `ProjectileReleaseScheduler`. Follow the relevant release and trajectory through collision, lifetime, and `AttackSequenceSystem` if the change affects when an attack completes. Shot intervals and cycle intervals are separate. Check first-release timing and the selected completion policy when changing either.
- For impacts and statuses, start at `ProjectileCollisionCheckSystem` and follow requests through `DamageSystem`, `EffectSystem`, and the matching runtime in `Sources/Configs/EffectConfigs`. Check which system creates and consumes each request and whether it acts on the owning entity, the projectile, or the target.
- For animation or timing changes, trace the gameplay clock in `Sources/Core/Game/BattleTime.cs` and, where relevant, per-unit scaling in `UnitTimeScaleSystem` and playback in `Sources/Gameplay/View/AnimatedView.cs`. Keep contact and damage driven by the combat behavior when changing visual playback alone.

## Integrate and verify

`Sources/ECS/Systems/WeaponSystems/WeaponCombatSystems.cs` registers the shared combat phases. Compare its call sites in `Sources/Core/Game/BattleStarter.cs` and `Sources/Gameplay/WeaponTesting/WeaponTestBench.cs` when changing a phase. For example, `DamageSystem` produces requests that the hit-effects phase consumes. Check the surrounding order in each caller before moving either phase.

Use `Scenes/WeaponTest.unity` for a focused reproduction. Verify the matching path in `Scenes/Battle.unity` when wiring, targeting, upgrades, or system order is affected. Pick checks that exercise the changed behavior, such as first and last shots in a burst, repeated use after a projectile expires, or expiration of a status after a pause. Report which checks ran and any Unity runtime checks still pending.
