using System;
using ExposureUnnoticed2.Scripts.Base;
using HarmonyLib;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(InputManager), "GetVector2", new Type[] { typeof(InputManager.InputType) })]
internal static class Quest3InputManagerGetVector2Patch
{
	private static void Postfix(InputManager.InputType type, ref Vector2 __result)
	{
		Quest3InputSystem.TryApplyVector2(type, ref __result);
	}
}
