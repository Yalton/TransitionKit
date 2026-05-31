# TransitionManager (Godot C# addon)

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

> Scenes reference scripts at `res://addons/TransitionManager/...`, so install the
> folder at exactly that path (`addons/TransitionManager/`).

## Setup

1. Copy/clone this folder to `res://addons/TransitionManager/`.
2. Register the autoload (Project Settings → Autoload):
   ```
   TransitionManager = "res://addons/TransitionManager/TransitionManager.tscn"
   ```
   It draws on top of everything (full-rect `Control`, high `z_index`).

## Usage

```csharp
using SceneTransitions;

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

## Shipping as a submodule

```bash
git rm -r addons/TransitionManager      # if it was committed inline first
git submodule add git@github.com:Yalton/TransitionManager.git addons/TransitionManager
```
