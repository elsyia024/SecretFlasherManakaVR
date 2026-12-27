using UnityEngine;

namespace SecretFlasherManakaVR.OpenVR;

public readonly struct OpenVRPose
{
	public bool IsValid { get; }

	public bool IsConnected { get; }

	public Vector3 Position { get; }

	public Quaternion Rotation { get; }

	public Matrix4x4 DeviceToAbsoluteTracking { get; }

	public string TrackingResult { get; }

	public OpenVRPose(bool isValid, bool isConnected, Vector3 position, Quaternion rotation, Matrix4x4 deviceToAbsoluteTracking, string trackingResult)
	{
		IsValid = isValid;
		IsConnected = isConnected;
		Position = position;
		Rotation = rotation;
		DeviceToAbsoluteTracking = deviceToAbsoluteTracking;
		TrackingResult = trackingResult ?? string.Empty;
	}

	public static OpenVRPose Invalid(string trackingResult)
	{
		return new OpenVRPose(isValid: false, isConnected: false, Vector3.zero, Quaternion.identity, Matrix4x4.identity, trackingResult);
	}
}
