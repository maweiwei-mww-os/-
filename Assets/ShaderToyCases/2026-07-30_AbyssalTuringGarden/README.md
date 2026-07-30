# 2026-07-30 - Abyssal Turing Garden

Original reference: https://www.shadertoy.com/view/7fK3WD

- Title: Abyssal Turing Garden
- Unity shader: `Shaders/AbyssalTuringGarden.shader`
- Unity material: `Materials/AbyssalTuringGarden.mat`
- Demo scene: `Scenes/AbyssalTuringGarden_Demo.unity`
- Preview image: `Preview/AbyssalTuringGarden_Preview.png`
- Technical notes: `TECHNICAL_NOTES.md`

![Static preview](Preview/AbyssalTuringGarden_Preview.png)

## Daily Goal

Rebuild the idea of ShaderToy `7fK3WD` as a Unity URP full-screen shader. The original ShaderToy page and API were blocked in the current environment, so this case is a reference recreation based on the visible title: a dark abyss scene filled with Turing-like organic patterns, glowing branching growth, a central garden bloom, drifting spores, and underwater depth haze.

## Core Ideas

- Layer several noise bands at different scales, then subtract them to fake reaction-diffusion/Turing spots and stripes.
- Use polar repetition and SDF-like branch masks to create an organic garden silhouette.
- Add abyss depth with a vertical blue-black gradient, radial falloff, caustic ripples, and soft bloom.
- Keep the result in one URP full-screen shader so it remains easy to inspect during daily ShaderToy study.

## Unity Migration Notes

- ShaderToy `iTime` maps to Unity `_Time.y * _TimeScale`.
- ShaderToy `iResolution` is replaced by mesh UV plus `_ScreenParams.x / _ScreenParams.y`.
- The shader is an URP `UniversalForward` unlit pass.
- The demo script draws both a generated full-screen quad and an `OnGUI` material fallback.

## How To Use

1. Open `Scenes/AbyssalTuringGarden_Demo.unity`.
2. Enter Play Mode.
3. Select `Abyssal Turing Garden Demo Camera`.
4. Tune `_PatternScale`, `_ReactionSharpness`, `_GlowIntensity`, `_BranchDensity`, and `_SporeAmount`.

## What To Remember

This case is useful for learning how reaction-diffusion-looking imagery can be approximated without a simulation buffer: layer filtered noise, create stripe masks from field differences, then color and bloom the field as if it were a living deep-sea organism.
