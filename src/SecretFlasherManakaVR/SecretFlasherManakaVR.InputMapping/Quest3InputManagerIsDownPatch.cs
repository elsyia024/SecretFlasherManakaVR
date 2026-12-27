using System;
using ExposureUnnoticed2.Scripts.Base;
using HarmonyLib;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(InputManager), "IsDown", new Type[] { typeof(InputManager.InputType) })]
internal static class Quest3InputManagerIsDownPatch
{
	private static void Postfix(InputManager.InputType type, ref bool __result)
	{
		Quest3InputSystem.TryApplyInputDown(type, ref __result);
	}
}
