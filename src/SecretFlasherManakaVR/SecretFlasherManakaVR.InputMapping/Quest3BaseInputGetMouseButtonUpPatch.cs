using System;
using HarmonyLib;
using UnityEngine.EventSystems;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(BaseInput), "GetMouseButtonUp", new Type[] { typeof(int) })]
internal static class Quest3BaseInputGetMouseButtonUpPatch
{
	private static void Postfix(int button, ref bool __result)
	{
		__result = __result || Quest3InputSystem.IsMouseButtonUpFrame(button);
	}
}
