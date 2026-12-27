using System;
using System.IO;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using SecretFlasherManakaVR.OpenVR;
using UnityEngine;
using Valve.VR;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3OpenVrInputSource
{
	private delegate EVRInputError HandleGetter(string path, ref ulong handle);

	private struct ActionHandles
	{
		public ulong A;

		public ulong B;

		public ulong X;

		public ulong Y;

		public ulong LeftMenu;

		public ulong LeftGrip;

		public ulong RightGrip;

		public ulong LeftTrigger;

		public ulong RightTrigger;

		public ulong LeftTriggerValue;

		public ulong RightTriggerValue;

		public ulong L3;

		public ulong R3;

		public ulong LeftStick;

		public ulong RightStick;

		public ulong LeftPose;

		public ulong RightPose;
	}

	private const string ActionSetPath = "/actions/quest3";

	private const string LeftHandPath = "/user/hand/left";

	private const string RightHandPath = "/user/hand/right";

	private readonly ModConfig settings;

	private bool triedActionInit;

	private bool actionInputReady;

	private bool actionReadExceptionReported;

	private string manifestPath = string.Empty;

	private ulong actionSet;

	private ulong leftHand;

	private ulong rightHand;

	private ActionHandles actions;

	private readonly VRActiveActionSet_t[] activeSets = new VRActiveActionSet_t[1];

	public Quest3OpenVrInputSource(ModConfig settings)
	{
		this.settings = settings;
	}

	public Quest3InputSnapshot Read()
	{
		if (!VrRuntimeState.IsVrReady)
		{
			return new Quest3InputSnapshot(Quest3ControllerState.Disconnected, Quest3ControllerState.Disconnected, isFresh: false, "vr-not-ready");
		}
		if (TryReadActions(out var snapshot))
		{
			return snapshot;
		}
		return ReadLegacyControllerState();
	}

	private bool TryReadActions(out Quest3InputSnapshot snapshot)
	{
		snapshot = default(Quest3InputSnapshot);
		if (!EnsureActionInputReady())
		{
			return false;
		}
		try
		{
			activeSets[0] = new VRActiveActionSet_t
			{
				ulActionSet = actionSet,
				ulRestrictedToDevice = 0uL,
				ulSecondaryActionSet = 0uL,
				unPadding = 0u,
				nPriority = 0
			};
			CVRInput input = Valve.VR.OpenVR.Input;
			if (input.UpdateActionState(activeSets, (uint)Marshal.SizeOf<VRActiveActionSet_t>()) != 0)
			{
				return false;
			}
			OpenVRPose pose;
			bool active;
			bool active2;
			bool active3;
			bool active4;
			float value;
			bool active5;
			bool active6;
			bool active7;
			Quest3ControllerState left = new Quest3ControllerState(isConnected: true, TryGetPose(input, actions.LeftPose, leftHand, out pose), pose, GetDigital(input, actions.X, leftHand, out active), GetDigital(input, actions.Y, leftHand, out active2), GetDigital(input, actions.LeftMenu, leftHand, out active3), GetDigital(input, actions.LeftGrip, leftHand, out active4), IsTriggerPressed(input, actions.LeftTrigger, actions.LeftTriggerValue, leftHand, settings.Quest3TriggerPressThreshold.Value, out value, out active5), value, GetDigital(input, actions.L3, leftHand, out active6), GetAnalog2(input, actions.LeftStick, leftHand, out active7));
			OpenVRPose pose2;
			bool active8;
			bool active9;
			bool active10;
			float value2;
			bool active11;
			bool active12;
			bool active13;
			Quest3ControllerState right = new Quest3ControllerState(isConnected: true, TryGetPose(input, actions.RightPose, rightHand, out pose2), pose2, GetDigital(input, actions.A, rightHand, out active8), GetDigital(input, actions.B, rightHand, out active9), menuButton: false, GetDigital(input, actions.RightGrip, rightHand, out active10), IsTriggerPressed(input, actions.RightTrigger, actions.RightTriggerValue, rightHand, settings.Quest3TriggerPressThreshold.Value, out value2, out active11), value2, GetDigital(input, actions.R3, rightHand, out active12), GetAnalog2(input, actions.RightStick, rightHand, out active13));
			if (!(left.HasPose || right.HasPose || active || active2 || active3 || active4 || active5 || active6 || active7 || active8 || active9 || active10 || active11 || active12 || active13))
			{
				return false;
			}
			snapshot = new Quest3InputSnapshot(left, right, isFresh: true, "steamvr-actions");
			return true;
		}
		catch (Exception t)
		{
			if (!actionReadExceptionReported)
			{
				actionReadExceptionReported = true;
				ManualLogSource logger = Plugin.Logger;
				bool isEnabled;
				BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(77, 1, out isEnabled);
				if (isEnabled)
				{
					bepInExErrorLogInterpolatedStringHandler.AppendLiteral("Quest 3 SteamVR action read failed. Falling back to legacy controller state. ");
					bepInExErrorLogInterpolatedStringHandler.AppendFormatted(t);
				}
				logger.LogError(bepInExErrorLogInterpolatedStringHandler);
			}
			return false;
		}
	}

	private bool EnsureActionInputReady()
	{
		if (actionInputReady)
		{
			return true;
		}
		if (triedActionInit)
		{
			return false;
		}
		triedActionInit = true;
		manifestPath = ResolveManifestPath();
		ManualLogSource logger = Plugin.Logger;
		bool isEnabled;
		BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(44, 1, out isEnabled);
		if (isEnabled)
		{
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral("Quest 3 SteamVR input action manifest path: ");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(manifestPath);
		}
		logger.LogInfo(bepInExInfoLogInterpolatedStringHandler);
		if (string.IsNullOrEmpty(manifestPath) || !File.Exists(manifestPath))
		{
			Plugin.Logger.LogWarning("Quest 3 SteamVR input action manifest was not found. Falling back to legacy controller state.");
			return false;
		}
		try
		{
			CVRInput input = Valve.VR.OpenVR.Input;
			EVRInputError eVRInputError = input.SetActionManifestPath(manifestPath);
			if (eVRInputError != 0)
			{
				ManualLogSource logger2 = Plugin.Logger;
				BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(80, 1, out isEnabled);
				if (isEnabled)
				{
					bepInExWarningLogInterpolatedStringHandler.AppendLiteral("Quest 3 SetActionManifestPath failed: ");
					bepInExWarningLogInterpolatedStringHandler.AppendFormatted(eVRInputError);
					bepInExWarningLogInterpolatedStringHandler.AppendLiteral(". Falling back to legacy controller state.");
				}
				logger2.LogWarning(bepInExWarningLogInterpolatedStringHandler);
				return false;
			}
			if (!GetHandle(input.GetActionSetHandle, "/actions/quest3", out actionSet) || !GetHandle(input.GetInputSourceHandle, "/user/hand/left", out leftHand) || !GetHandle(input.GetInputSourceHandle, "/user/hand/right", out rightHand) || !TryResolveActionHandles(input, out actions))
			{
				Plugin.Logger.LogWarning("Quest 3 SteamVR input action handles could not be resolved. Falling back to legacy controller state.");
				return false;
			}
			actionInputReady = true;
			Plugin.Logger.LogInfo("Quest 3 SteamVR input actions initialized.");
			return true;
		}
		catch (Exception t)
		{
			ManualLogSource logger3 = Plugin.Logger;
			bool isEnabled2;
			BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(93, 1, out isEnabled2);
			if (isEnabled2)
			{
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("Quest 3 SteamVR input action initialization failed. Falling back to legacy controller state. ");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger3.LogError(bepInExErrorLogInterpolatedStringHandler);
			return false;
		}
	}

	private string ResolveManifestPath()
	{
		string value = settings.Quest3InputActionManifestPath.Value;
		if (!string.IsNullOrWhiteSpace(value))
		{
			return Path.GetFullPath(value);
		}
		return Path.Combine(Paths.PluginPath, "SecretFlasherManakaVR_Input", "actions.json");
	}

	private static bool TryResolveActionHandles(CVRInput input, out ActionHandles resolved)
	{
		resolved = default(ActionHandles);
		if (GetHandle(input.GetActionHandle, "/actions/quest3/in/a", out resolved.A) && GetHandle(input.GetActionHandle, "/actions/quest3/in/b", out resolved.B) && GetHandle(input.GetActionHandle, "/actions/quest3/in/x", out resolved.X) && GetHandle(input.GetActionHandle, "/actions/quest3/in/y", out resolved.Y) && GetHandle(input.GetActionHandle, "/actions/quest3/in/left_menu", out resolved.LeftMenu) && GetHandle(input.GetActionHandle, "/actions/quest3/in/left_grip", out resolved.LeftGrip) && GetHandle(input.GetActionHandle, "/actions/quest3/in/right_grip", out resolved.RightGrip) && GetHandle(input.GetActionHandle, "/actions/quest3/in/left_trigger", out resolved.LeftTrigger) && GetHandle(input.GetActionHandle, "/actions/quest3/in/right_trigger", out resolved.RightTrigger) && GetHandle(input.GetActionHandle, "/actions/quest3/in/left_trigger_value", out resolved.LeftTriggerValue) && GetHandle(input.GetActionHandle, "/actions/quest3/in/right_trigger_value", out resolved.RightTriggerValue) && GetHandle(input.GetActionHandle, "/actions/quest3/in/l3", out resolved.L3) && GetHandle(input.GetActionHandle, "/actions/quest3/in/r3", out resolved.R3) && GetHandle(input.GetActionHandle, "/actions/quest3/in/left_stick", out resolved.LeftStick) && GetHandle(input.GetActionHandle, "/actions/quest3/in/right_stick", out resolved.RightStick) && GetHandle(input.GetActionHandle, "/actions/quest3/in/left_pose", out resolved.LeftPose))
		{
			return GetHandle(input.GetActionHandle, "/actions/quest3/in/right_pose", out resolved.RightPose);
		}
		return false;
	}

	private static bool GetHandle(HandleGetter getter, string path, out ulong handle)
	{
		handle = 0uL;
		if (getter(path, ref handle) == EVRInputError.None)
		{
			return handle != 0;
		}
		return false;
	}

	private static bool GetDigital(CVRInput input, ulong action, ulong hand, out bool active)
	{
		active = false;
		InputDigitalActionData_t pActionData = default(InputDigitalActionData_t);
		EVRInputError digitalActionData = input.GetDigitalActionData(action, ref pActionData, (uint)Marshal.SizeOf<InputDigitalActionData_t>(), hand);
		active = digitalActionData == EVRInputError.None && pActionData.bActive;
		if (active)
		{
			return pActionData.bState;
		}
		return false;
	}

	private static Vector2 GetAnalog2(CVRInput input, ulong action, ulong hand, out bool active)
	{
		active = false;
		InputAnalogActionData_t pActionData = default(InputAnalogActionData_t);
		EVRInputError analogActionData = input.GetAnalogActionData(action, ref pActionData, (uint)Marshal.SizeOf<InputAnalogActionData_t>(), hand);
		active = analogActionData == EVRInputError.None && pActionData.bActive;
		if (!active)
		{
			return Vector2.zero;
		}
		return new Vector2(pActionData.x, pActionData.y);
	}

	private static bool IsTriggerPressed(CVRInput input, ulong digitalAction, ulong analogAction, ulong hand, float threshold, out float value, out bool active)
	{
		value = Mathf.Clamp01(GetAnalog1(input, analogAction, hand, out var active2));
		bool active3;
		bool digital = GetDigital(input, digitalAction, hand, out active3);
		active = active2 || active3;
		if (!digital)
		{
			return value >= Mathf.Clamp(threshold, 0.01f, 0.95f);
		}
		return true;
	}

	private static float GetAnalog1(CVRInput input, ulong action, ulong hand, out bool active)
	{
		active = false;
		InputAnalogActionData_t pActionData = default(InputAnalogActionData_t);
		EVRInputError analogActionData = input.GetAnalogActionData(action, ref pActionData, (uint)Marshal.SizeOf<InputAnalogActionData_t>(), hand);
		active = analogActionData == EVRInputError.None && pActionData.bActive;
		if (!active)
		{
			return 0f;
		}
		return pActionData.x;
	}

	private static bool TryGetPose(CVRInput input, ulong action, ulong hand, out OpenVRPose pose)
	{
		pose = OpenVRPose.Invalid("NoPose");
		InputPoseActionData_t pActionData = default(InputPoseActionData_t);
		if (input.GetPoseActionDataForNextFrame(action, ETrackingUniverseOrigin.TrackingUniverseStanding, ref pActionData, (uint)Marshal.SizeOf<InputPoseActionData_t>(), hand) != 0 || !pActionData.bActive || !pActionData.pose.bPoseIsValid)
		{
			return false;
		}
		pose = ToOpenVRPose(pActionData.pose);
		return pose.IsValid;
	}

	private Quest3InputSnapshot ReadLegacyControllerState()
	{
		CVRSystem system = Valve.VR.OpenVR.System;
		if (system == null)
		{
			return new Quest3InputSnapshot(Quest3ControllerState.Disconnected, Quest3ControllerState.Disconnected, isFresh: false, "legacy-no-system");
		}
		Quest3ControllerState left = ReadLegacyHand(system, ETrackedControllerRole.LeftHand, isLeft: true);
		Quest3ControllerState right = ReadLegacyHand(system, ETrackedControllerRole.RightHand, isLeft: false);
		return new Quest3InputSnapshot(left, right, isFresh: true, "legacy-controller-state");
	}

	private static Quest3ControllerState ReadLegacyHand(CVRSystem system, ETrackedControllerRole role, bool isLeft)
	{
		uint trackedDeviceIndexForControllerRole = system.GetTrackedDeviceIndexForControllerRole(role);
		if (trackedDeviceIndexForControllerRole == uint.MaxValue)
		{
			return Quest3ControllerState.Disconnected;
		}
		VRControllerState_t pControllerState = default(VRControllerState_t);
		TrackedDevicePose_t pTrackedDevicePose = default(TrackedDevicePose_t);
		if (!system.GetControllerStateWithPose(ETrackingUniverseOrigin.TrackingUniverseStanding, trackedDeviceIndexForControllerRole, ref pControllerState, (uint)Marshal.SizeOf<VRControllerState_t>(), ref pTrackedDevicePose))
		{
			return Quest3ControllerState.Disconnected;
		}
		bool flag = IsPressed(pControllerState, EVRButtonId.k_EButton_ApplicationMenu);
		bool primaryButton = IsPressed(pControllerState, EVRButtonId.k_EButton_A);
		bool trigger = IsPressed(pControllerState, EVRButtonId.k_EButton_Axis1) || pControllerState.rAxis1.x > 0.55f;
		float triggerValue = Mathf.Clamp01(pControllerState.rAxis1.x);
		bool grip = IsPressed(pControllerState, EVRButtonId.k_EButton_Grip);
		bool stickClick = IsPressed(pControllerState, EVRButtonId.k_EButton_Axis0) || IsPressed(pControllerState, EVRButtonId.k_EButton_Axis3);
		return new Quest3ControllerState(stick: new Vector2(pControllerState.rAxis0.x, pControllerState.rAxis0.y), isConnected: true, hasPose: pTrackedDevicePose.bPoseIsValid, pose: ToOpenVRPose(pTrackedDevicePose), primaryButton: primaryButton, secondaryButton: flag, menuButton: isLeft && flag, grip: grip, trigger: trigger, triggerValue: triggerValue, stickClick: stickClick);
	}

	private static bool IsPressed(VRControllerState_t state, EVRButtonId button)
	{
		return (state.ulButtonPressed & (ulong)(1L << (int)button)) != 0;
	}

	private static OpenVRPose ToOpenVRPose(TrackedDevicePose_t nativePose)
	{
		if (!nativePose.bDeviceIsConnected || !nativePose.bPoseIsValid)
		{
			return OpenVRPose.Invalid(nativePose.eTrackingResult.ToString());
		}
		Matrix4x4 matrix4x = ToUnityMatrix(nativePose.mDeviceToAbsoluteTracking);
		return new OpenVRPose(isValid: true, nativePose.bDeviceIsConnected, MatrixPosition(matrix4x), MatrixRotation(matrix4x), matrix4x, nativePose.eTrackingResult.ToString());
	}

	private static Matrix4x4 ToUnityMatrix(HmdMatrix34_t source)
	{
		Matrix4x4 identity = Matrix4x4.identity;
		identity[0, 0] = source.m0;
		identity[0, 1] = source.m1;
		identity[0, 2] = 0f - source.m2;
		identity[0, 3] = source.m3;
		identity[1, 0] = source.m4;
		identity[1, 1] = source.m5;
		identity[1, 2] = 0f - source.m6;
		identity[1, 3] = source.m7;
		identity[2, 0] = 0f - source.m8;
		identity[2, 1] = 0f - source.m9;
		identity[2, 2] = source.m10;
		identity[2, 3] = 0f - source.m11;
		identity[3, 3] = 1f;
		return identity;
	}

	private static Vector3 MatrixPosition(Matrix4x4 matrix)
	{
		return new Vector3(matrix[0, 3], matrix[1, 3], matrix[2, 3]);
	}

	private static Quaternion MatrixRotation(Matrix4x4 matrix)
	{
		Vector3 vector = new Vector3(matrix[0, 2], matrix[1, 2], matrix[2, 2]);
		Vector3 vector2 = new Vector3(matrix[0, 1], matrix[1, 1], matrix[2, 1]);
		if (!(vector.sqrMagnitude < 1E-06f) && !(vector2.sqrMagnitude < 1E-06f))
		{
			return Quaternion.LookRotation(vector.normalized, vector2.normalized);
		}
		return Quaternion.identity;
	}
}
