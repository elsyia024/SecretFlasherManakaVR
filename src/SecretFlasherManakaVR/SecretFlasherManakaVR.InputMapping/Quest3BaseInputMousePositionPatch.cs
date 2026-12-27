using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(BaseInput), "get_mousePosition")]
internal static class Quest3BaseInputMousePositionPatch
{
	private static void Postfix(ref Vector2 __result)
	{
		Vector3 result = new Vector3(__result.x, __result.y, 0f);
		if (Quest3InputSystem.TryGetMousePosition(ref result))
		{
			__result = new Vector2(result.x, result.y);
		}
	}
}
