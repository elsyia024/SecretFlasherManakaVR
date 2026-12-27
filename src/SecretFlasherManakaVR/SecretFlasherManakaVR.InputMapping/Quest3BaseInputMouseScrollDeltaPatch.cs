using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(BaseInput), "get_mouseScrollDelta")]
internal static class Quest3BaseInputMouseScrollDeltaPatch
{
	private static void Postfix(ref Vector2 __result)
	{
		Quest3InputSystem.TryGetMouseScrollDelta(ref __result);
	}
}
