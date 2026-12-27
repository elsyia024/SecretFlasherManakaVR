using ExposureUnnoticed2.Object3D.Player.Scripts;
using HarmonyLib;

namespace ManakaComfort;

[HarmonyPatch(typeof(PlayerLocomotion), "OnUpdate")]
internal static class ComfortBody
{
	private static void Postfix(PlayerLocomotion __instance)
	{
		PlayView.Face(__instance);
	}
}
