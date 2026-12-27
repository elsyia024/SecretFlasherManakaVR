using System;
using HarmonyLib;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(Input), "GetMouseButtonDown", new Type[] { typeof(int) })]
internal static class Quest3LegacyInputGetMouseButtonDownPatch
{
	private static void Postfix(int button, ref bool __result)
	{
		__result = __result || Quest3InputSystem.IsMouseButtonDownFrame(button);
	}
}
