using System;
using ExposureUnnoticed2.Scripts.Base;
using HarmonyLib;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(InputManager), "GetShortUp", new Type[]
{
	typeof(InputManager.InputType),
	typeof(int)
})]
internal static class Quest3InputManagerGetShortUpPatch
{
	private static void Postfix(InputManager.InputType type, ref bool __result)
	{
		Quest3InputSystem.TryApplyInputUpFrame(type, ref __result);
	}
}
