using System;
using HarmonyLib;
using SecretFlasherManakaVR.InputMapping;
using UnityEngine;

namespace SecretFlasherManakaVR;

[HarmonyPatch(typeof(Input), "GetAxis", new Type[] { typeof(string) })]
internal static class InputGetAxisPatch
{
	private static void Postfix(string axisName, ref float __result)
	{
		if (ShouldSuppress(axisName))
		{
			__result = 0f;
		}
		else if (InputMouseAxisPatchShared.IsMouseScrollWheelAxis(axisName))
		{
			Quest3InputSystem.TryGetMouseScrollWheelAxis(ref __result);
		}
	}

	private static bool ShouldSuppress(string axisName)
	{
		return InputMouseAxisPatchShared.ShouldSuppress(axisName);
	}
}
