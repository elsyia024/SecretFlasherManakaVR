using HarmonyLib;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(Input), "get_mouseScrollDelta")]
internal static class Quest3LegacyInputMouseScrollDeltaPatch
{
	private static void Postfix(ref Vector2 __result)
	{
		Quest3InputSystem.TryGetMouseScrollDelta(ref __result);
	}
}
