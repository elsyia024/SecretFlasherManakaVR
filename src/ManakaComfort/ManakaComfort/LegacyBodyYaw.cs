using HarmonyLib;
using SecretFlasherManakaVR;
using UnityEngine;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.PlayerHeadPoseController), "ApplyBodyYawCorrection")]
internal static class LegacyBodyYaw
{
	private static bool Prefix(ref float __result)
	{
		Transform cachedPlayerRoot = SecretFlasherManakaVR.PlayerHeadPoseController.CachedPlayerRoot;
		if (!PlayView.Active || cachedPlayerRoot == null)
		{
			return true;
		}
		__result = Mathf.DeltaAngle(cachedPlayerRoot.eulerAngles.y, SecretFlasherManakaVR.VrRuntimeState.HeadRotation.eulerAngles.y);
		return false;
	}
}
