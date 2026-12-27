using System.Runtime.InteropServices;
using Valve.VR;

namespace ManakaComfort;

internal static class SprintInput
{
	private const string Path = "/actions/quest3/in/sprint";

	private static readonly uint DataSize = (uint)Marshal.SizeOf<InputDigitalActionData_t>();

	private static ulong handle;

	private static bool resolved;

	internal static bool Held;

	internal static void Reset()
	{
		Held = (resolved = false);
		handle = 0uL;
	}

	internal static void Sample()
	{
		CVRInput input = OpenVR.Input;
		if (input == null)
		{
			return;
		}
		if (!resolved)
		{
			resolved = true;
			if (input.GetActionHandle("/actions/quest3/in/sprint", ref handle) != 0 || handle == 0L)
			{
				handle = 0uL;
				Comfort.Logger.LogWarning("SteamVR Sprint action unavailable: /actions/quest3/in/sprint");
			}
		}
		if (handle != 0L)
		{
			InputDigitalActionData_t pActionData = default(InputDigitalActionData_t);
			Held = input.GetDigitalActionData(handle, ref pActionData, DataSize, 0uL) == EVRInputError.None && pActionData.bActive && pActionData.bState;
		}
	}
}
