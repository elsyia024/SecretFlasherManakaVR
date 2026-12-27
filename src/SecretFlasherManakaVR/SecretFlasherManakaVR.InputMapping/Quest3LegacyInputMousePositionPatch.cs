using HarmonyLib;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(Input), "get_mousePosition")]
internal static class Quest3LegacyInputMousePositionPatch
{
	private static void Postfix(ref Vector3 __result)
	{
		Quest3InputSystem.TryGetMousePosition(ref __result);
	}
}
