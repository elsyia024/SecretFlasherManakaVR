using System;
using ExposureUnnoticed2.Scripts.Base;
using HarmonyLib;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(InputManager), "IsDownFrame", new Type[] { typeof(InputManager.InputType) })]
internal static class Quest3InputManagerIsDownFramePatch
{
	private static void Postfix(InputManager.InputType type, ref bool __result)
	{
		Quest3InputSystem.TryApplyInputDownFrame(type, ref __result);
	}
}
