using System;
using HarmonyLib;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(Input), "GetMouseButton", new Type[] { typeof(int) })]
internal static class Quest3LegacyInputGetMouseButtonPatch
{
	private static void Postfix(int button, ref bool __result)
	{
		__result = __result || Quest3InputSystem.IsMouseButtonDown(button);
	}
}
