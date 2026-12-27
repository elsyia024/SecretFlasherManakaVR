using ExposureUnnoticed2.Object3D.Player.Scripts;
using HarmonyLib;

namespace ManakaComfort;

[HarmonyPatch(typeof(PlayerLocomotion), "OnWarp")]
internal static class ComfortWarp
{
	private static void Postfix()
	{
		PlayView.Forget();
	}
}
