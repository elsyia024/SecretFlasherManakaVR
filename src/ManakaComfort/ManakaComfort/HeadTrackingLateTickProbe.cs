using HarmonyLib;
using SecretFlasherManakaVR.Runtime;

namespace ManakaComfort;

[HarmonyPatch(typeof(VrRuntimeManager), "LateTick")]
internal static class HeadTrackingLateTickProbe
{
	private static void Postfix()
	{
		HeadTrackingProbe.LogState("after-late-tick");
	}
}
