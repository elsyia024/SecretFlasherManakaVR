using System;
using ExposureUnnoticed2.Scripts.Base;
using HarmonyLib;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(InputManager), "GetLongDown", new Type[]
{
	typeof(InputManager.InputType),
	typeof(int)
})]
internal static class Quest3InputManagerGetLongDownPatch
{
	private static void Postfix(InputManager.InputType type, int longCount, ref bool __result)
	{
		Quest3InputSystem.TryApplyInputLongDown(type, longCount, ref __result);
	}
}
