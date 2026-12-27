using System;
using ExposureUnnoticed2.Scripts.Base;
using HarmonyLib;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(InputManager), "IsDownLongRepeat", new Type[]
{
	typeof(InputManager.InputType),
	typeof(int),
	typeof(int)
})]
internal static class Quest3InputManagerIsDownLongRepeatPatch
{
	private static void Postfix(InputManager.InputType type, int overCount, int interval, ref bool __result)
	{
		Quest3InputSystem.TryApplyInputDownLongRepeat(type, overCount, interval, ref __result);
	}
}
