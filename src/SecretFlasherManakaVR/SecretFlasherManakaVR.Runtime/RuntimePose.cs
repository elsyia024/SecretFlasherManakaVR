using UnityEngine;

namespace SecretFlasherManakaVR.Runtime;

internal struct RuntimePose
{
	public Vector3 Position;

	public Quaternion Rotation;

	public bool IsValid;

	public static RuntimePose Identity
	{
		get
		{
			RuntimePose result = default(RuntimePose);
			result.Position = Vector3.zero;
			result.Rotation = Quaternion.identity;
			result.IsValid = true;
			return result;
		}
	}
}
