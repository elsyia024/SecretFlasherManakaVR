using ExposureUnnoticed2.Object3D.Player.Scripts;
using HarmonyLib;

namespace SecretFlasherManakaVR;

[HarmonyPatch(typeof(PlayerController), "Initialize")]
internal static class PlayerHeadPoseInitializePatch
{
	private static void Postfix(PlayerController __instance)
	{
		PlayerHeadPoseController.CapturePlayer(__instance);
	}
}
