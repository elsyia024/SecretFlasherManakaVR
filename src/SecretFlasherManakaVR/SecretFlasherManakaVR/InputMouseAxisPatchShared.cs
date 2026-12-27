using System;

namespace SecretFlasherManakaVR;

internal static class InputMouseAxisPatchShared
{
	public static bool ShouldSuppress(string axisName)
	{
		if (VrRuntimeState.IsVrReady && Plugin.Settings != null && Plugin.Settings.SuppressMouseLookInput.Value)
		{
			return IsMouseLookAxis(axisName);
		}
		return false;
	}

	public static bool IsMouseScrollWheelAxis(string axisName)
	{
		if (!string.IsNullOrEmpty(axisName))
		{
			return axisName.Equals("Mouse ScrollWheel", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private static bool IsMouseLookAxis(string axisName)
	{
		if (!string.IsNullOrEmpty(axisName))
		{
			if (!axisName.Equals("Mouse X", StringComparison.OrdinalIgnoreCase))
			{
				return axisName.Equals("Mouse Y", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		return false;
	}
}
