using HarmonyLib;
using SecretFlasherManakaVR;
using SecretFlasherManakaVR.InputMapping;
using UnityEngine;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.InputMapping.Quest3CursorRay), "TryCreate")]
internal static class LeftRay
{
	private static bool Prefix(SecretFlasherManakaVR.InputMapping.Quest3VirtualInputState state, ref SecretFlasherManakaVR.InputMapping.Quest3CursorRay ray, ref bool __result)
	{
		if (!Comfort.LeftHand.Value)
		{
			return true;
		}
		ray = default(SecretFlasherManakaVR.InputMapping.Quest3CursorRay);
		__result = false;
		SecretFlasherManakaVR.InputMapping.Quest3ControllerState left = state.Snapshot.Left;
		if (!state.IsCursorMode || !left.HasPose)
		{
			return false;
		}
		if (SecretFlasherManakaVR.VrRuntimeState.TryTransformTrackingPose(left.Pose.Position, left.Pose.Rotation, out var worldPosition, out var worldRotation))
		{
			ray = new SecretFlasherManakaVR.InputMapping.Quest3CursorRay(worldPosition, worldRotation * Vector3.forward, 6f);
			__result = true;
		}
		return false;
	}
}
