using System;
using System.Runtime.InteropServices;
using HarmonyLib;
using SecretFlasherManakaVR;
using SecretFlasherManakaVR.InputMapping;
using UnityEngine;
using Valve.VR;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.InputMapping.Quest3OpenVrInputSource), "Read")]
internal static class PicoStick
{
	private static uint device = uint.MaxValue;

	private static int slot = -1;

	private static float retry;

	private static bool noted;

	private static bool fault;

	private static void Postfix(ref SecretFlasherManakaVR.InputMapping.Quest3InputSnapshot __result)
	{
		SprintInput.Held = false;
		if (!__result.IsFresh || !SecretFlasherManakaVR.VrRuntimeState.IsVrReady)
		{
			return;
		}
		try
		{
			CVRSystem system = OpenVR.System;
			if (system == null)
			{
				return;
			}
			if (!system.IsInputAvailable())
			{
				__result = new SecretFlasherManakaVR.InputMapping.Quest3InputSnapshot(default(SecretFlasherManakaVR.InputMapping.Quest3ControllerState), default(SecretFlasherManakaVR.InputMapping.Quest3ControllerState), isFresh: false, "runtime-input-unavailable");
				return;
			}
			if (__result.Source == "steamvr-actions")
			{
				SprintInput.Sample();
			}
			SecretFlasherManakaVR.InputMapping.Quest3ControllerState right = __result.Right;
			if (!right.IsConnected)
			{
				return;
			}
			if (right.Stick.sqrMagnitude > 0.02f)
			{
				Log(__result.Source);
				return;
			}
			uint trackedDeviceIndexForControllerRole = system.GetTrackedDeviceIndexForControllerRole(ETrackedControllerRole.RightHand);
			if (trackedDeviceIndexForControllerRole == uint.MaxValue)
			{
				return;
			}
			if (trackedDeviceIndexForControllerRole != device || Time.unscaledTime >= retry)
			{
				device = trackedDeviceIndexForControllerRole;
				retry = Time.unscaledTime + 4f;
				slot = -1;
				for (int i = 0; i < 5; i++)
				{
					ETrackedPropertyError pError = ETrackedPropertyError.TrackedProp_Success;
					ETrackedDeviceProperty prop = (ETrackedDeviceProperty)(3002 + i);
					if (system.GetInt32TrackedDeviceProperty(trackedDeviceIndexForControllerRole, prop, ref pError) == 2 && pError == ETrackedPropertyError.TrackedProp_Success)
					{
						slot = i;
						break;
					}
				}
			}
			if (slot < 0)
			{
				return;
			}
			VRControllerState_t pControllerState = default(VRControllerState_t);
			if (system.GetControllerState(trackedDeviceIndexForControllerRole, ref pControllerState, (uint)Marshal.SizeOf<VRControllerState_t>()))
			{
				VRControllerAxis_t vRControllerAxis_t = slot switch
				{
					0 => pControllerState.rAxis0, 
					1 => pControllerState.rAxis1, 
					2 => pControllerState.rAxis2, 
					3 => pControllerState.rAxis3, 
					_ => pControllerState.rAxis4, 
				};
				Vector2 stick = new Vector2(vRControllerAxis_t.x, vRControllerAxis_t.y);
				if (!(stick.sqrMagnitude < 0.0225f))
				{
					__result = new SecretFlasherManakaVR.InputMapping.Quest3InputSnapshot(right: new SecretFlasherManakaVR.InputMapping.Quest3ControllerState(isConnected: true, right.HasPose, right.Pose, right.PrimaryButton, right.SecondaryButton, right.MenuButton, right.Grip, right.Trigger, right.TriggerValue, right.StickClick, stick), left: __result.Left, isFresh: true, source: __result.Source);
					Log("device joystick axis " + slot);
				}
			}
		}
		catch (Exception ex)
		{
			if (!fault)
			{
				fault = true;
				Comfort.Logger.LogWarning("PICO stick fallback: " + ex.Message);
			}
		}
	}

	private static void Log(string source)
	{
		if (!noted)
		{
			noted = true;
			Comfort.Logger.LogInfo("PICO right stick motion: " + source);
		}
	}
}
