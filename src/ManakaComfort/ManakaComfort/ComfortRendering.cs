using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using SecretFlasherManakaVR;
using SecretFlasherManakaVR.Runtime;

namespace ManakaComfort;

[HarmonyPatch(typeof(VrRunnerHost), "BuildRuntimeSettings")]
internal static class ComfortRendering
{
	private static void Postfix(VrRuntimeSettings __result)
	{
		if (__result == null)
		{
			return;
		}
		__result.VrUiFollowMode = VrUiFollowMode.HeadLocked;
		if (__result.EnableVR)
		{
			__result.DisableSourceCameraRendering = false;
		}
		if (!Comfort.ConservativeRendering.Value)
		{
			return;
		}
		__result.EnableVrMirrorRenderer = false;
		__result.DisableMirrorManagersWhileVrActive = true;
		if (__result.EnableVR)
		{
			ManualLogSource logger = Comfort.Logger;
			bool isEnabled;
			BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(59, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExInfoLogInterpolatedStringHandler.AppendLiteral("Conservative VR rendering: scale=");
				bepInExInfoLogInterpolatedStringHandler.AppendFormatted(__result.RenderScale);
				bepInExInfoLogInterpolatedStringHandler.AppendLiteral(", VR reflections disabled.");
			}
			logger.LogInfo(bepInExInfoLogInterpolatedStringHandler);
		}
	}
}
