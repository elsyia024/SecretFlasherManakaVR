using HarmonyLib;
using SecretFlasherManakaVR;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.PlayerHeadPoseController), "ShouldSuppressMode0RightStickY", MethodType.Getter)]
internal static class RingVerticalAxis
{
	private static void Postfix(ref bool __result)
	{
		if (Router.RingNavigation)
		{
			__result = false;
		}
	}
}
