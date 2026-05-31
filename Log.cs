using Godot;

namespace SceneTransitions;

/// <summary>
/// Minimal standalone logging shim. Mirrors the signatures of a typical module
/// logger so the addon source stays close to its origin, but routes everything
/// through Godot's own print/push APIs — no external logger dependency.
/// </summary>
internal static class Log
{
	public static void RegisterModule(string module, bool enabled = true) { }

	public static void Debug(string module, string message) => GD.Print($"[{module}] {message}");
	public static void Info(string module, string message) => GD.Print($"[{module}] {message}");
	public static void Warning(string module, string message) => GD.PushWarning($"[{module}] {message}");
	public static void Error(string module, string message) => GD.PushError($"[{module}] {message}");
}
