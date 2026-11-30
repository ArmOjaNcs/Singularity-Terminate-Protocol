---
name: stp-sprite-animation
description: Create or import 2D sprite animations for Singularity-Terminate Protocol. Use for projectile effects, hit flashes, sprite sheets, and character clips that will be integrated into this Unity project.
---

# Singularity-Terminate Protocol sprite animation

For a projectile loop, hit effect, or sheet, use Agent Sprite Forge's `generate2dsprite` workflow if available. For animation from a supplied video or a character reference, use `video2dsprite`. Both provide PNG output for Unity. If there are already approved frames, start with them. With Codex's bundled Python, use the workspace dependency tool to locate the executable when the shell's Python alias is unavailable. Video processing also needs `ffmpeg` and `ffprobe` on the process PATH. If they are missing, locate an existing installation and prepend its bin directory to PATH for the current command. On this Windows setup, check `C:\Program Files\ffmpeg-9.0.1-essentials_build\bin`. Check the provider route before requesting generation.

1. Use the closest existing sprite, clip, and prefab as a reference for style, game scale, anchor, and playback. For example, compare `Assets/_Project/Data/Projectiles/Tesla/VoltBoltFlight.png.meta` and `Assets/_Project/Data/Animations/Projectiles/VoltBoltFlight.anim` for a Volt projectile loop. Take PPU and filtering from the applicable reference. Use a fixed canvas, transparent background, and a common visual anchor across frames.
2. Import the accepted PNG into Unity as sprites and build the clip with the intended frame timing and loop mode. Use the existing Animator and view conventions for its prefab. Keep existing sprite IDs stable when updating an imported sheet so references to its slices continue to resolve.
3. Preview the animation in `Assets/_Project/Scenes/Animations.unity` or `Assets/_Project/Scenes/WeaponTest.unity` as appropriate. Check anchor drift and the loop seam or one-shot end at game speed. Use the existing combat timing to align the effect with the hit.
