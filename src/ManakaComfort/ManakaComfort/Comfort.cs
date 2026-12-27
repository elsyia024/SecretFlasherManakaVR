using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace ManakaComfort;

[BepInPlugin("local.manaka.comfort", "Manaka Comfort Input", "0.5.13")]
[BepInDependency("com.codex.secretflashermanaka.vr", BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency("randy.sfm.handcuffskillcheck", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Comfort : BasePlugin
{
	internal static ConfigEntry<bool> LeftHand;

	internal static ConfigEntry<bool> Legacy;

	internal static ConfigEntry<bool> ConservativeRendering;

	internal static ConfigEntry<bool> HeadTrackingDiagnostics;

	internal static ManualLogSource Logger;

	public override void Load()
	{
		Logger = base.Log;
		LeftHand = base.Config.Bind("Controls", "LeftPointer", defaultValue: false, "Use the left hand for pointing, selecting and interacting.");
		Legacy = base.Config.Bind("Controls", "OriginalControls", defaultValue: false, "Restore original mappings on next launch.");
		ConservativeRendering = base.Config.Bind("VR", "ConservativeRendering", defaultValue: true, "Disable VR reflections on next launch without changing the configured render scale.");
		HeadTrackingDiagnostics = base.Config.Bind("Diagnostics", "HeadTrackingDiagnostics", defaultValue: false, "Write low-frequency head-tracking state transitions to the BepInEx log.");
		if (Legacy.Value)
		{
			return;
		}
		HudTuning.Bind(base.Config);
		Harmony harmony = new Harmony("local.manaka.comfort");
		try
		{
			harmony.PatchAll(typeof(Comfort).Assembly);
			base.Log.LogInfo("Comfort input active: context pointer, capture drag, quick actions");
		}
		catch (Exception data)
		{
			harmony.UnpatchSelf();
			base.Log.LogError(data);
			throw;
		}
	}
}
