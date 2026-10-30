using Godot;
using System;
using System.Threading.Tasks;

namespace TransitionKit;

/// <summary>
/// Autoload that owns a full-screen overlay for fade-to-black, a kaleidoscope
/// shader transition, transition messages, and threaded scene loading.
///
/// Portable addon copy: namespaced, logs through the standalone Log shim, and
/// plays SFX through its own exported AudioStreamPlayer (no external audio
/// manager). The transition API is otherwise verbatim and has no hardcoded scene
/// paths — callers pass the target scene path.
/// </summary>
public partial class TransitionManager : Control
{
	private static bool _liveMarkerPrinted;
	private const string MODULE_NAME = "TransitionManager";

	private static TransitionManager _instance;
	public static TransitionManager Instance => _instance;

	[Signal]
	public delegate void FadeToBlackFinishedEventHandler();

	[Signal]
	public delegate void FadeFromBlackFinishedEventHandler();

	[Export] public AudioStreamPlayer TransitionAudio { get; set; }
	[Export] public RichTextLabel TransitionMessageLabel { get; set; }
	[Export] public PanelContainer TransitionMessagePanel { get; set; }

	[ExportCategory("Transition SFX")]
	[Export] public AudioStream TransitionStartSFX { get; set; }
	[Export] public AudioStream TransitionLoopSFX { get; set; }
	[Export] public AudioStream TransitionEndSFX { get; set; }

	[Export] private ColorRect _colorRect;
	[Export] private ColorRect _kaleidoscopeRect;

	private const float FADE_DURATION = 1.0f; // Each fade direction takes 1 second
	private const float MESSAGE_DISPLAY_DURATION = 3.0f;
	private ShaderMaterial _kaleidoscopeMaterial;
	private AudioStreamPlayer _transitionLoopPlayer;
	public bool IsTransitioning { get; private set; } = false;

	// Destination scenes can set this in their _Ready to take ownership of the fade-in.
	// Auto-resets after TransitionToScene consumes it.
	public bool SuppressAutoFadeFromBlack { get; set; } = false;

	private Tween _fadeTween;

	private void KillFadeTween()
	{
		if (_fadeTween != null && _fadeTween.IsValid())
		{
			_fadeTween.Kill();
		}
		_fadeTween = null;
	}

	public override void _ExitTree()
	{
		// Clear the static on teardown so a scene reload cannot leave Instance
		// pointing at a freed object. Guarded so a second live instance does not
		// null out the one that is actually current.
		if (_instance == this) _instance = null;
	}

	public override void _Ready()
	{
		if (!_liveMarkerPrinted)
		{
			_liveMarkerPrinted = true;
			GD.Print("[TransitionKit] live");
		}
		_instance = this;

		Log.RegisterModule(MODULE_NAME, false);

		_colorRect ??= GetNodeOrNull<ColorRect>("ColorRect");
		if (_colorRect != null)
		{
			// Start with transparent black
			_colorRect.Color = new Color(0, 0, 0, 0);
		}

		if (_kaleidoscopeRect != null)
		{
			_kaleidoscopeMaterial = _kaleidoscopeRect.Material as ShaderMaterial;
			if (_kaleidoscopeMaterial != null)
			{
				_kaleidoscopeMaterial.SetShaderParameter("alpha", 0.0f);
			}
			_kaleidoscopeRect.Visible = false;
		}

		if (TransitionMessageLabel != null)
		{
			TransitionMessageLabel.BbcodeEnabled = true;
			TransitionMessageLabel.Text = "";
			TransitionMessageLabel.Visible = false;
		}

		if (TransitionMessagePanel != null)
			TransitionMessagePanel.Visible = false;

		Hide();

		Log.Debug(MODULE_NAME, "TransitionManager initialized");
	}

	public async Task FadeToBlack()
	{
		Log.Debug(MODULE_NAME, "Fading to black");
		Show();
		KillFadeTween();

		_fadeTween = CreateTween();
		_fadeTween.TweenProperty(_colorRect, "color", new Color(0, 0, 0, 1.0f), FADE_DURATION);

		await ToSignal(_fadeTween, Tween.SignalName.Finished);
		EmitSignal(SignalName.FadeToBlackFinished);
	}

	public void SnapToBlack()
	{
		if (_colorRect == null) return;
		KillFadeTween();
		_colorRect.Color = new Color(0, 0, 0, 1.0f);
		Show();
	}

	public void SnapFromBlack()
	{
		if (_colorRect == null) return;
		KillFadeTween();
		_colorRect.Color = new Color(0, 0, 0, 0f);
		Hide();
	}

	public void SnapFromKaleidoscope()
	{
		if (_kaleidoscopeMaterial != null)
			_kaleidoscopeMaterial.SetShaderParameter("alpha", 0.0f);
		if (_kaleidoscopeRect != null)
			_kaleidoscopeRect.Visible = false;
	}

	public async Task FadeToBlack(float duration)
	{
		Log.Debug(MODULE_NAME, $"Fading to black over {duration}s");
		Show();
		KillFadeTween();

		_fadeTween = CreateTween();
		_fadeTween.TweenProperty(_colorRect, "color", new Color(0, 0, 0, 1.0f), duration);

		await ToSignal(_fadeTween, Tween.SignalName.Finished);
		EmitSignal(SignalName.FadeToBlackFinished);
	}

	public async Task FadeFromBlack(float duration)
	{
		Log.Debug(MODULE_NAME, $"Fading from black over {duration}s");
		Show();
		KillFadeTween();

		_fadeTween = CreateTween();
		_fadeTween.TweenProperty(_colorRect, "color", new Color(0, 0, 0, 0), duration);

		await ToSignal(_fadeTween, Tween.SignalName.Finished);
		Hide();
		EmitSignal(SignalName.FadeFromBlackFinished);
	}

	public async Task FadeFromBlack()
	{
		Log.Debug(MODULE_NAME, "Fading from black");
		Show();
		KillFadeTween();

		_fadeTween = CreateTween();
		_fadeTween.TweenProperty(_colorRect, "color", new Color(0, 0, 0, 0), FADE_DURATION);

		await ToSignal(_fadeTween, Tween.SignalName.Finished);
		Hide();
		EmitSignal(SignalName.FadeFromBlackFinished);
	}

	public async Task FadeToKaleidoscope()
	{
		if (_kaleidoscopeMaterial == null)
		{
			await FadeToBlack();
			return;
		}

		Log.Debug(MODULE_NAME, "Fading to kaleidoscope");
		Show();
		_kaleidoscopeRect.Visible = true;

		var tween = CreateTween();
		tween.TweenMethod(Callable.From<float>(v => _kaleidoscopeMaterial.SetShaderParameter("alpha", v)), 0.0f, 1.0f, FADE_DURATION);

		await ToSignal(tween, Tween.SignalName.Finished);
	}

	public async Task FadeFromKaleidoscope()
	{
		if (_kaleidoscopeMaterial == null)
		{
			await FadeFromBlack();
			return;
		}

		Log.Debug(MODULE_NAME, "Fading from kaleidoscope");
		Show();

		var tween = CreateTween();
		tween.TweenMethod(Callable.From<float>(v => _kaleidoscopeMaterial.SetShaderParameter("alpha", v)), 1.0f, 0.0f, FADE_DURATION);

		await ToSignal(tween, Tween.SignalName.Finished);
		_kaleidoscopeRect.Visible = false;
		Hide();
	}

	/// <summary>
	/// Display a transition message while screen is black. Call this after FadeToBlack.
	/// </summary>
	public async Task ShowTransitionMessage(string message)
	{
		if (TransitionMessageLabel == null || string.IsNullOrEmpty(message))
		{
			Log.Debug(MODULE_NAME, "No message label or empty message - skipping");
			return;
		}

		Log.Debug(MODULE_NAME, $"Showing transition message for {MESSAGE_DISPLAY_DURATION}s");

		TransitionMessageLabel.Text = message;
		TransitionMessageLabel.Visible = true;
		if (TransitionMessagePanel != null)
			TransitionMessagePanel.Visible = true;

		await ToSignal(GetTree().CreateTimer(MESSAGE_DISPLAY_DURATION), SceneTreeTimer.SignalName.Timeout);

		TransitionMessageLabel.Visible = false;
		TransitionMessageLabel.Text = "";
		if (TransitionMessagePanel != null)
			TransitionMessagePanel.Visible = false;
	}

	public async Task TransitionToCutscene(Action prepareCutsceneFunc, Action startCutsceneFunc, Action hideCurrentSceneFunc)
	{
		await FadeToBlack();

		hideCurrentSceneFunc?.Invoke();
		prepareCutsceneFunc?.Invoke();

		await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);

		startCutsceneFunc?.Invoke();

		await FadeFromBlack();
	}

	public async Task TransitionFromCutscene(Action prepareNextSceneFunc, Action hideCutsceneFunc, Action startNextSceneFunc)
	{
		await FadeToBlack();

		hideCutsceneFunc?.Invoke();
		prepareNextSceneFunc?.Invoke();

		await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);

		await FadeFromBlack();
		startNextSceneFunc?.Invoke();
	}

	public async Task TransitionToNextLevel(Action prepareLevelFunc, Action hideCurrentSceneFunc, Action startLevelFunc)
	{
		await FadeToBlack();

		hideCurrentSceneFunc?.Invoke();
		prepareLevelFunc?.Invoke();

		await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);

		await FadeFromBlack();
		startLevelFunc?.Invoke();
	}

	public async Task TransitionToShop(Action prepareFunc, Action startFunc, Action hideCurrentFunc)
	{
		await FadeToBlack();

		hideCurrentFunc?.Invoke();
		prepareFunc?.Invoke();

		await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);

		startFunc?.Invoke();

		await FadeFromBlack();
	}

	public async Task TransitionFromShop(Action hideShopFunc, Action showLevelCompleteFunc)
	{
		await FadeToBlack();

		hideShopFunc?.Invoke();
		showLevelCompleteFunc?.Invoke();

		await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);

		await FadeFromBlack();
	}

	/// <summary>
	/// Generic transition: fade out, run the hide/prepare callbacks while black,
	/// fade back in, then run the show callback.
	/// </summary>
	public async Task TransitionBetweenScenes(Action hideCurrentFunc, Action prepareNextFunc, Action showNextFunc)
	{
		await FadeToBlack();

		hideCurrentFunc?.Invoke();
		prepareNextFunc?.Invoke();

		await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);

		await FadeFromBlack();
		showNextFunc?.Invoke();
	}

	public void PlayTransitionStartSFX()
	{
		if (TransitionStartSFX != null && TransitionAudio != null)
		{
			TransitionAudio.Stream = TransitionStartSFX;
			TransitionAudio.Play();
		}
	}

	public void StartTransitionLoopSFX()
	{
		if (TransitionLoopSFX == null) return;

		if (_transitionLoopPlayer == null)
		{
			_transitionLoopPlayer = new AudioStreamPlayer();
			AddChild(_transitionLoopPlayer);
		}

		_transitionLoopPlayer.Stream = TransitionLoopSFX;
		_transitionLoopPlayer.Play();
	}

	public void StopTransitionLoopSFX()
	{
		if (_transitionLoopPlayer != null && _transitionLoopPlayer.Playing)
			_transitionLoopPlayer.Stop();
	}

	public void PlayTransitionEndSFX()
	{
		StopTransitionLoopSFX();
		if (TransitionEndSFX != null && TransitionAudio != null)
		{
			TransitionAudio.Stream = TransitionEndSFX;
			TransitionAudio.Play();
		}
	}

	/// <summary>
	/// Fade to black, load the target scene on a background thread, swap to it,
	/// then fade back in (unless a destination scene opted to own the fade-in).
	/// </summary>
	public async Task TransitionToScene(string nextScenePath)
	{
		Log.Info(MODULE_NAME, $"Transitioning to scene: {nextScenePath}");

		if (!ResourceLoader.Exists(nextScenePath))
		{
			Log.Error(MODULE_NAME, $"Scene not found: {nextScenePath}");
			return;
		}

		IsTransitioning = true;

		if (TransitionAudio != null && TransitionAudio.Stream != null)
		{
			TransitionAudio.Play();
		}

		await FadeToBlack();

		// Load the scene in a background thread while screen is black
		ResourceLoader.LoadThreadedRequest(nextScenePath);

		while (true)
		{
			var status = ResourceLoader.LoadThreadedGetStatus(nextScenePath);
			if (status == ResourceLoader.ThreadLoadStatus.Loaded)
				break;
			if (status == ResourceLoader.ThreadLoadStatus.Failed || status == ResourceLoader.ThreadLoadStatus.InvalidResource)
			{
				Log.Error(MODULE_NAME, $"Failed to load scene: {nextScenePath}");
				IsTransitioning = false;
				await FadeFromBlack();
				return;
			}
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		}

		var packedScene = ResourceLoader.LoadThreadedGet(nextScenePath) as PackedScene;
		if (packedScene == null)
		{
			Log.Error(MODULE_NAME, $"Failed to get packed scene: {nextScenePath}");
			IsTransitioning = false;
			await FadeFromBlack();
			return;
		}

		GetTree().ChangeSceneToPacked(packedScene);

		// Give the new scene a couple frames to initialize and render
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		IsTransitioning = false;

		if (SuppressAutoFadeFromBlack)
		{
			SuppressAutoFadeFromBlack = false;
			return;
		}

		await FadeFromBlack();
	}

	/// <summary>
	/// Reloads the current scene and fades from black. Call after FadeToBlack has completed.
	/// Must be called on the autoload since the caller may be destroyed during reload.
	/// </summary>
	public async void ReloadAndFadeIn()
	{
		GetTree().ReloadCurrentScene();
		await FadeFromBlack();
	}

	// Synchronous wrappers for cases where awaiting isn't needed
	public void FadeToBlackSync()
	{
		_ = FadeToBlack();
	}

	public void FadeFromBlackSync()
	{
		_ = FadeFromBlack();
	}

	public void TransitionToSceneSync(string nextScenePath)
	{
		_ = TransitionToScene(nextScenePath);
	}
}
