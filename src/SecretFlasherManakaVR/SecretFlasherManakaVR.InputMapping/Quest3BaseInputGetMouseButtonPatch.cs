using System;
using HarmonyLib;
using UnityEngine.EventSystems;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(BaseInput), "GetMouseButton", new Type[] { typeof(int) })]
internal static class Quest3BaseInputGetMouseButtonPatch
{
	private static void Postfix(int button, ref bool __result)
	{
		__result = __result || Quest3InputSystem.IsMouseButtonDown(button);
	}
}
