using HarmonyLib;
using SecretFlasherManakaVR;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.PlayerHeadPoseController), "Apply")]
internal static class HeadTrackingApplyProbe
{
	private static void Prefix()
	{
		HeadTrackingProbe.LogState("before-apply");
	}

	private static void Postfix()
	{
		HeadTrackingProbe.LogState("after-apply");
	}
}
