using System;
using HarmonyLib;
using SecretFlasherManakaVR.InputMapping;
using UnityEngine;

namespace SecretFlasherManakaVR;

[HarmonyPatch(typeof(Input), "GetAxisRaw", new Type[] { typeof(string) })]
internal static class InputGetAxisRawPatch
{
	private static void Postfix(string axisName, ref float __result)
	{
		if (InputMouseAxisPatchShared.ShouldSuppress(axisName))
		{
			__result = 0f;
		}
		else if (InputMouseAxisPatchShared.IsMouseScrollWheelAxis(axisName))
		{
			Quest3InputSystem.TryGetMouseScrollWheelAxis(ref __result);
		}
	}
}
