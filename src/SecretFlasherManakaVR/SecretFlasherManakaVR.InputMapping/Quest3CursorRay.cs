using SecretFlasherManakaVR.OpenVR;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

internal readonly struct Quest3CursorRay
{
	public Vector3 Origin { get; }

	public Vector3 Direction { get; }

	public float Length { get; }

	public Vector3 End => Origin + Direction * Length;

	public Quest3CursorRay(Vector3 origin, Vector3 direction, float length)
	{
		Origin = origin;
		Direction = ((direction.sqrMagnitude <= 0.0001f) ? Vector3.forward : direction.normalized);
		Length = Mathf.Max(0.01f, length);
	}

	public static bool TryCreate(Quest3VirtualInputState state, out Quest3CursorRay ray)
	{
		ray = default(Quest3CursorRay);
		if (!state.IsCursorMode || !state.Snapshot.Right.HasPose)
		{
			return false;
		}
		OpenVRPose pose = state.Snapshot.Right.Pose;
		if (!VrRuntimeState.TryTransformTrackingPose(pose.Position, pose.Rotation, out var worldPosition, out var worldRotation))
		{
			return false;
		}
		ModConfig settings = Plugin.Settings;
		Vector3 vector = ResolveLocalDirection(settings?.Quest3CursorRayDirection.Value ?? Quest3CursorRayDirection.Forward);
		float length = ((settings == null) ? 6f : Mathf.Clamp(settings.Quest3CursorRayLength.Value, 0.25f, 30f));
		Quaternion quaternion = ((settings == null) ? Quaternion.identity : Quaternion.Euler(settings.Quest3CursorRayPitchOffsetDegrees.Value, settings.Quest3CursorRayYawOffsetDegrees.Value, settings.Quest3CursorRayRollOffsetDegrees.Value));
		ray = new Quest3CursorRay(worldPosition, worldRotation * quaternion * vector, length);
		return true;
	}

	private static Vector3 ResolveLocalDirection(Quest3CursorRayDirection direction)
	{
		return direction switch
		{
			Quest3CursorRayDirection.Forward => Vector3.forward, 
			Quest3CursorRayDirection.Up => Vector3.up, 
			Quest3CursorRayDirection.Down => Vector3.down, 
			Quest3CursorRayDirection.Right => Vector3.right, 
			Quest3CursorRayDirection.Left => Vector3.left, 
			_ => Vector3.back, 
		};
	}
}
