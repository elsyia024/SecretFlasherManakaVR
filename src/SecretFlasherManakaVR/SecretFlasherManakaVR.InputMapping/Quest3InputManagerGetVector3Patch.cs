using System;
using ExposureUnnoticed2.Scripts.Base;
using HarmonyLib;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

[HarmonyPatch(typeof(InputManager), "GetVector3", new Type[] { typeof(InputManager.InputType) })]
internal static class Quest3InputManagerGetVector3Patch
{
	private static void Postfix(InputManager.InputType type, ref Vector3 __result)
	{
		Quest3InputSystem.TryApplyVector3(type, ref __result);
	}
}
