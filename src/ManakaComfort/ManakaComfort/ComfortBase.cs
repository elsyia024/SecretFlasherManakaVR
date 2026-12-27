using HarmonyLib;
using SecretFlasherManakaVR.Runtime;
using UnityEngine;

namespace ManakaComfort;

[HarmonyPatch(typeof(VrRuntimeManager), "ApplySourceBaseSmoothing")]
internal static class ComfortBase
{
	private static void Postfix(ref Quaternion baseRotation)
	{
		PlayView.Base(ref baseRotation);
	}
}
