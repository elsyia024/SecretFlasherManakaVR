using System;
using ExposureUnnoticed2.Scripts.Base;
using HarmonyLib;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(InputManager), "IsUpFrame", new Type[] { typeof(InputManager.InputType) })]
internal static class Quest3InputManagerIsUpFramePatch
{
	private static void Postfix(InputManager.InputType type, ref bool __result)
	{
		Quest3InputSystem.TryApplyInputUpFrame(type, ref __result);
	}
}
