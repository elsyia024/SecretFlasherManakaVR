using HarmonyLib;
using SecretFlasherManakaVR.Runtime;

namespace ManakaComfort;

[HarmonyPatch(typeof(VrRuntimeManager), "TryInitializeOpenVR")]
internal static class BackgroundPlay
{
	private static void Postfix(bool __result)
	{
		if (__result)
		{
			PlayView.Start();
		}
	}
}
