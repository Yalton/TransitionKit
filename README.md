# TransitionKit (Godot C# addon)

A full-screen scene-transition autoload for Godot 4 / C#: async fade-to-black, a
bundled kaleidoscope shader transition, centered transition messages, and
threaded scene loading (no hitch on scene swap). Dependency-free — logs via
`GD.Print` and plays SFX through its own `AudioStreamPlayer`.

## Files

| File | Role |
|------|------|
| `TransitionManager.cs` | Autoload singleton with the transition API. |
| `TransitionManager.tscn` | Overlay scene (black rect, kaleidoscope rect, message panel, audio). |
| `fractal_spheres.gdshader` | The kaleidoscope transition effect. |
| `Log.cs` | Internal `GD.Print` logging shim. |

> Scenes reference scripts at `res://addons/TransitionKit/...`, so install the
> folder at exactly that path (`addons/TransitionKit/`).

## Install

The repository is private, so whoever installs it needs access to
`repo.billbert.co`.

As a submodule, if you want `git pull` to bring updates:

```bash
git submodule add git@repo.billbert.co:yalt/TransitionKit.git addons/TransitionKit
```

Or copy the folder into `res://addons/TransitionKit/`. There is no build step and no
dependencies, so a plain copy works exactly as well and is easier to edit in
place — which the porting caveats below assume you may want to.

If you already committed the folder inline, `git rm -r --cached addons/TransitionKit`
first; `git submodule add` refuses a path that is already in the index.

## Setup

1. Copy/clone this folder to `res://addons/TransitionKit/`.
2. Register the autoload (Project Settings → Autoload):
   ```
   TransitionManager = "*res://addons/TransitionKit/TransitionManager.tscn"
   ```
   It draws on top of everything (full-rect `Control`, high `z_index`).

## Usage

```csharp
using TransitionKit;

// Simple fade
await TransitionManager.Instance.FadeToBlack();
// ... swap things while black ...
await TransitionManager.Instance.FadeFromBlack();

// Threaded scene change with fade (no hardcoded paths — you pass the target)
await TransitionManager.Instance.TransitionToScene("res://scenes/Level2.tscn");

// Kaleidoscope variant
await TransitionManager.Instance.FadeToKaleidoscope();
await TransitionManager.Instance.FadeFromKaleidoscope();

// Message while black
await TransitionManager.Instance.FadeToBlack();
await TransitionManager.Instance.ShowTransitionMessage("[center]Chapter II[/center]");
await TransitionManager.Instance.FadeFromBlack();
```

Callback-driven helpers (`TransitionToNextLevel`, `TransitionToShop`,
`TransitionBetweenScenes`, …) take `Action`s that run while the screen is black.
There are `*Sync` wrappers (`FadeToBlackSync`, `TransitionToSceneSync`) for fire-
and-forget calls from non-async contexts.

`bool IsTransitioning` lets other systems gate input during a transition. A
destination scene can set `SuppressAutoFadeFromBlack = true` in its `_Ready` to
own the fade-in itself (e.g. to wait for shader compilation before revealing).

## SFX (optional)

Assign `TransitionStartSFX` / `TransitionLoopSFX` / `TransitionEndSFX` on the
autoload to your own `AudioStream`s; they play through the bundled
`TransitionAudio` player on the default bus. Left unset, transitions are silent.

## Notes

- No `[GlobalClass]`, so it won't collide with a host project's types; the script
  is attached by path in the bundled scene.
- The kaleidoscope colors are editable on the `MapTransition` node's
  `ShaderMaterial` in the editor.

## Porting caveats

Ships a `.tscn`, so it must be installed at `res://addons/TransitionKit/`
exactly. Bundles `fractal_spheres.gdshader`. Draws over everything via a
full-rect Control at high z_index — a host project's own overlays need a
higher layer.

