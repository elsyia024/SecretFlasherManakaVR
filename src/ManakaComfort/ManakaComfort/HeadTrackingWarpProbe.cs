using ExposureUnnoticed2.Object3D.Player.Scripts;
using HarmonyLib;

namespace ManakaComfort;

[HarmonyPatch(typeof(PlayerLocomotion), "OnWarp")]
internal static class HeadTrackingWarpProbe
{
	private static void Postfix()
	{
		HeadTrackingProbe.LogState("after-warp");
	}
}
