using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using ExposureUnnoticed2.Object3D.Camera;
using ExposureUnnoticed2.Object3D.Player.Scripts;
using ExposureUnnoticed2.Object3D.Player.Scripts.Other;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace SecretFlasherManakaVR;

internal static class PlayerHeadPoseController
{
	private struct BoneOffsetState
	{
		private const float RotationMatchDot = 0.9999f;

		private Transform? bone;

		private Quaternion weightedOffset;

		private Quaternion finalRotation;

		private bool hasAppliedOffset;

		public void Save(Transform bone, Quaternion weightedOffset, Quaternion finalRotation)
		{
			this.bone = bone;
			this.weightedOffset = weightedOffset;
			this.finalRotation = finalRotation;
			hasAppliedOffset = true;
		}

		public void RestoreIfStillApplied()
		{
			if (!hasAppliedOffset || bone == null)
			{
				Clear();
				return;
			}
			if (!ApproximatelySameRotation(bone.rotation, finalRotation))
			{
				Clear();
				return;
			}
			bone.rotation *= Quaternion.Inverse(weightedOffset);
			Clear();
		}

		public void Clear()
		{
			bone = null;
			weightedOffset = Quaternion.identity;
			finalRotation = Quaternion.identity;
			hasAppliedOffset = false;
		}

		private static bool ApproximatelySameRotation(Quaternion left, Quaternion right)
		{
			return Mathf.Abs(Quaternion.Dot(left, right)) >= 0.9999f;
		}
	}

	private const float MovementThreshold = 0.001f;

	private const float MovementVelocityThreshold = 0.02f;

	private const float DefaultBodyYawTurnDegreesPerSecond = 180f;

	private static IntPtr cachedPlayerPtr = IntPtr.Zero;

	private static Quaternion resetHmdRotation = Quaternion.identity;

	private static Quaternion smoothedDelta = Quaternion.identity;

	private static float resetBodyYawDegrees;

	private static float lastObservedBodyYawDegrees;

	private static float consumedBodyYawDegrees;

	private static float lastConsumedBodyYawStepDegrees;

	private static int resetRecenterSerial = -1;

	private static int lastActiveFrame = -10000;

	private static bool hasReset;

	private static bool hasBodyYawObservation;

	private static BaseCameraController? cachedBaseCameraController;

	private static Transform? cachedPlayerRoot;

	private static CharacterController? cachedCharacterController;

	private static Rigidbody? cachedRigidbody;

	private static PlayerMoveCalculator? cachedMoveCalculator;

	private static Transform? cachedChest;

	private static Transform? cachedNeck;

	private static Transform? cachedHead;

	private static Transform? cachedFpCameraTarget;

	private static Transform? cachedCameraTarget;

	private static BoneOffsetState chestOffsetState;

	private static BoneOffsetState neckOffsetState;

	private static BoneOffsetState headOffsetState;

	public static bool IsActiveRecently => Time.frameCount - lastActiveFrame <= 2;

	public static bool ShouldSuppressMode0RightStickY => CanApply();

	public static Transform? CachedPlayerRoot => cachedPlayerRoot;

	public static void CapturePlayer(PlayerController player)
	{
		bool isEnabled;
		try
		{
			if (player == null)
			{
				return;
			}
			PlayerAvatarObjectReferencer playerAvatarObjectReferencer = player.PlayerAvatarObjectReferencer;
			if (!(playerAvatarObjectReferencer == null) && !(playerAvatarObjectReferencer.Head == null) && !(playerAvatarObjectReferencer.Neck == null) && !(playerAvatarObjectReferencer.Chest == null))
			{
				RestoreAppliedOffsets();
				cachedPlayerPtr = GetObjectPointer(player);
				CachePlayerMovementReferences(player);
				cachedChest = playerAvatarObjectReferencer.Chest;
				cachedNeck = playerAvatarObjectReferencer.Neck;
				cachedHead = playerAvatarObjectReferencer.Head;
				cachedFpCameraTarget = playerAvatarObjectReferencer.FPCameraTarget;
				cachedCameraTarget = playerAvatarObjectReferencer.CameraTarget;
				PlayerNeckVisibilityController.CapturePlayer(playerAvatarObjectReferencer);
				hasReset = false;
				ManualLogSource logger = Plugin.Logger;
				BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(46, 1, out isEnabled);
				if (isEnabled)
				{
					bepInExInfoLogInterpolatedStringHandler.AppendLiteral("Player head pose controller captured player: ");
					bepInExInfoLogInterpolatedStringHandler.AppendFormatted(player.name);
					bepInExInfoLogInterpolatedStringHandler.AppendLiteral(".");
				}
				logger.LogInfo(bepInExInfoLogInterpolatedStringHandler);
			}
		}
		catch (Exception t)
		{
			ManualLogSource logger2 = Plugin.Logger;
			BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(76, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("Player head pose controller failed to capture player during initialization. ");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger2.LogError(bepInExErrorLogInterpolatedStringHandler);
		}
	}

	public static bool IsCachedPlayer(PlayerController player)
	{
		if (cachedPlayerPtr != IntPtr.Zero && player != null)
		{
			return GetObjectPointer(player) == cachedPlayerPtr;
		}
		return false;
	}

	public static void Apply()
	{
		if (!CanApply())
		{
			RestoreAppliedOffsets();
			PlayerNeckVisibilityController.SetDesired(shouldHide: false);
			hasReset = false;
			return;
		}
		RestoreAppliedOffsets();
		if (!hasReset || resetRecenterSerial != VrRuntimeState.RecenterSerial)
		{
			resetHmdRotation = VrRuntimeState.HeadTrackingRotation;
			ResetBodyYawBaseline();
			smoothedDelta = Quaternion.identity;
			resetRecenterSerial = VrRuntimeState.RecenterSerial;
			hasReset = true;
		}
		SyncNativeBodyYawBaseline();
		Quaternion delta = Quaternion.Inverse(resetHmdRotation) * VrRuntimeState.HeadTrackingRotation;
		float num = NormalizeAngle(delta.eulerAngles.y);
		float yaw = num;
		float clampedYaw;
		Quaternion target = LimitDelta(delta, yaw, out clampedYaw);
		lastConsumedBodyYawStepDegrees = 0f;
		if (Plugin.Settings.PlayerHeadPoseYawTurnsBodyWhileMoving.Value && IsPlayerActuallyMoving())
		{
			float yaw2 = ApplyBodyYawCorrection(num);
			target = LimitDelta(delta, yaw2, out var _);
			smoothedDelta = ConsumeSmoothedYaw(smoothedDelta, lastConsumedBodyYawStepDegrees);
		}
		smoothedDelta = Smooth(smoothedDelta, target);
		ApplyWeightedOffset(cachedChest, smoothedDelta, Plugin.Settings.PlayerHeadPoseChestWeight.Value, ref chestOffsetState);
		ApplyWeightedOffset(cachedNeck, smoothedDelta, Plugin.Settings.PlayerHeadPoseNeckWeight.Value, ref neckOffsetState);
		ApplyWeightedOffset(cachedHead, smoothedDelta, Plugin.Settings.PlayerHeadPoseHeadWeight.Value, ref headOffsetState);
		PlayerNeckVisibilityController.SetDesired(shouldHide: true);
		lastActiveFrame = Time.frameCount;
	}

	private static bool CanApply()
	{
		if (!VrRuntimeState.IsVrReady || !VrRuntimeState.HasHeadPose || Plugin.Settings == null || !Plugin.Settings.EnablePlayerHeadPoseControl.Value || cachedHead == null || cachedNeck == null || cachedChest == null)
		{
			return false;
		}
		try
		{
			return IsFirstPersonCameraFollowingPlayer();
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool IsFirstPersonCameraFollowingPlayer()
	{
		Camera camera = ((VrRuntimeState.SourceCamera != null) ? VrRuntimeState.SourceCamera : Camera.main);
		if (camera == null)
		{
			return false;
		}
		if (!IsFirstPersonView(camera))
		{
			return false;
		}
		Transform transform = cachedFpCameraTarget;
		if (transform == null)
		{
			transform = cachedCameraTarget;
		}
		if (transform == null)
		{
			transform = cachedHead;
		}
		if (transform == null)
		{
			return false;
		}
		float num = Mathf.Max(2f, Plugin.Settings.PlayerHeadPoseFollowDistance.Value);
		return Vector3.Distance(camera.transform.position, transform.position) <= num;
	}

	private static bool IsFirstPersonView(Camera sourceCamera)
	{
		BaseCameraController baseCameraController = GetBaseCameraController();
		if (baseCameraController == null)
		{
			return true;
		}
		if (baseCameraController.IsActiveInventoryCamera)
		{
			return false;
		}
		Camera camera = ((baseCameraController.Camera != null) ? baseCameraController.Camera : baseCameraController.camera);
		int num = ((camera == null) ? sourceCamera.cullingMask : camera.cullingMask);
		if (baseCameraController.fpsCameraMask != 0 && num == baseCameraController.fpsCameraMask)
		{
			return true;
		}
		if (baseCameraController.tpsCameraMask != 0 && num == baseCameraController.tpsCameraMask)
		{
			return false;
		}
		return true;
	}

	private static BaseCameraController? GetBaseCameraController()
	{
		if (cachedBaseCameraController != null)
		{
			return cachedBaseCameraController;
		}
		cachedBaseCameraController = UnityEngine.Object.FindObjectOfType<BaseCameraController>();
		return cachedBaseCameraController;
	}

	private static Quaternion LimitDelta(Quaternion delta, out float yaw)
	{
		Vector3 eulerAngles = delta.eulerAngles;
		float x = Mathf.Clamp(NormalizeAngle(eulerAngles.x), 0f - Plugin.Settings.PlayerHeadPosePitchLimitDegrees.Value, Plugin.Settings.PlayerHeadPosePitchLimitDegrees.Value);
		yaw = Mathf.Clamp(NormalizeAngle(eulerAngles.y), 0f - Plugin.Settings.PlayerHeadPoseYawLimitDegrees.Value, Plugin.Settings.PlayerHeadPoseYawLimitDegrees.Value);
		return Quaternion.Euler(z: Mathf.Clamp(NormalizeAngle(eulerAngles.z), 0f - Plugin.Settings.PlayerHeadPoseRollLimitDegrees.Value, Plugin.Settings.PlayerHeadPoseRollLimitDegrees.Value), x: x, y: yaw);
	}

	private static Quaternion LimitDelta(Quaternion delta, float yaw, out float clampedYaw)
	{
		Vector3 eulerAngles = delta.eulerAngles;
		float x = Mathf.Clamp(NormalizeAngle(eulerAngles.x), 0f - Plugin.Settings.PlayerHeadPosePitchLimitDegrees.Value, Plugin.Settings.PlayerHeadPosePitchLimitDegrees.Value);
		clampedYaw = Mathf.Clamp(yaw, 0f - Plugin.Settings.PlayerHeadPoseYawLimitDegrees.Value, Plugin.Settings.PlayerHeadPoseYawLimitDegrees.Value);
		float z = Mathf.Clamp(NormalizeAngle(eulerAngles.z), 0f - Plugin.Settings.PlayerHeadPoseRollLimitDegrees.Value, Plugin.Settings.PlayerHeadPoseRollLimitDegrees.Value);
		return Quaternion.Euler(x, clampedYaw, z);
	}

	private static Quaternion LimitDelta(Quaternion delta, float yaw)
	{
		Vector3 eulerAngles = delta.eulerAngles;
		float x = Mathf.Clamp(NormalizeAngle(eulerAngles.x), 0f - Plugin.Settings.PlayerHeadPosePitchLimitDegrees.Value, Plugin.Settings.PlayerHeadPosePitchLimitDegrees.Value);
		float y = Mathf.Clamp(yaw, 0f - Plugin.Settings.PlayerHeadPoseYawLimitDegrees.Value, Plugin.Settings.PlayerHeadPoseYawLimitDegrees.Value);
		float z = Mathf.Clamp(NormalizeAngle(eulerAngles.z), 0f - Plugin.Settings.PlayerHeadPoseRollLimitDegrees.Value, Plugin.Settings.PlayerHeadPoseRollLimitDegrees.Value);
		return Quaternion.Euler(x, y, z);
	}

	private static void CachePlayerMovementReferences(PlayerController player)
	{
		try
		{
			PlayerClassAccessor pca = player.pca;
			if (pca == null)
			{
				cachedPlayerRoot = player.transform;
				cachedCharacterController = null;
				cachedRigidbody = null;
				cachedMoveCalculator = null;
			}
			else
			{
				cachedPlayerRoot = ((pca._Transform_k__BackingField != null) ? pca._Transform_k__BackingField : player.transform);
				cachedCharacterController = pca._CharacterController_k__BackingField;
				cachedRigidbody = pca._Rigidbody_k__BackingField;
				cachedMoveCalculator = pca._PlayerMoveCalculator_k__BackingField;
			}
		}
		catch (Exception t)
		{
			ManualLogSource logger = Plugin.Logger;
			bool isEnabled;
			BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(81, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("Player movement reference cache failed; falling back to transform-only tracking. ");
				bepInExWarningLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger.LogWarning(bepInExWarningLogInterpolatedStringHandler);
			cachedPlayerRoot = player.transform;
			cachedCharacterController = null;
			cachedRigidbody = null;
			cachedMoveCalculator = null;
		}
	}

	private static bool IsPlayerActuallyMoving()
	{
		float? num = null;
		float? num2 = null;
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		bool flag4 = false;
		try
		{
			if (cachedMoveCalculator != null)
			{
				num = Mathf.Abs(cachedMoveCalculator._JustMoveAmountRealtime_k__BackingField);
				num2 = Mathf.Abs(cachedMoveCalculator._LastUpdateJustMoveAmount_k__BackingField);
				flag = num.Value > 0.001f;
				flag2 = num2.Value > 0.001f;
				return flag;
			}
			if (cachedCharacterController != null)
			{
				Vector3 velocity = cachedCharacterController.velocity;
				velocity.y = 0f;
				flag3 = velocity.sqrMagnitude > 0.0004f;
			}
			if (cachedRigidbody != null)
			{
				Vector3 velocity2 = cachedRigidbody.velocity;
				velocity2.y = 0f;
				flag4 = velocity2.sqrMagnitude > 0.0004f;
			}
		}
		catch (Exception)
		{
		}
		return flag || flag2 || flag3 || flag4;
	}

	private static void ResetBodyYawBaseline()
	{
		resetBodyYawDegrees = ((cachedPlayerRoot == null) ? 0f : GetYawDegrees(cachedPlayerRoot.rotation));
		lastObservedBodyYawDegrees = resetBodyYawDegrees;
		consumedBodyYawDegrees = 0f;
		lastConsumedBodyYawStepDegrees = 0f;
		hasBodyYawObservation = cachedPlayerRoot != null;
	}

	private static void SyncNativeBodyYawBaseline()
	{
		if (cachedPlayerRoot == null)
		{
			hasBodyYawObservation = false;
			consumedBodyYawDegrees = 0f;
			lastConsumedBodyYawStepDegrees = 0f;
			return;
		}
		float yawDegrees = GetYawDegrees(cachedPlayerRoot.rotation);
		if (!hasBodyYawObservation)
		{
			resetBodyYawDegrees = yawDegrees;
			lastObservedBodyYawDegrees = yawDegrees;
			consumedBodyYawDegrees = 0f;
			lastConsumedBodyYawStepDegrees = 0f;
			hasBodyYawObservation = true;
		}
		else
		{
			float num = Mathf.DeltaAngle(lastObservedBodyYawDegrees, yawDegrees);
			if (Mathf.Abs(num) > 0.001f)
			{
				resetBodyYawDegrees = NormalizeAngle(resetBodyYawDegrees + num);
			}
			lastObservedBodyYawDegrees = yawDegrees;
		}
	}

	private static float ApplyBodyYawCorrection(float bodyYaw)
	{
		if (cachedPlayerRoot == null)
		{
			lastConsumedBodyYawStepDegrees = 0f;
			return bodyYaw;
		}
		float yawDegrees = GetYawDegrees(cachedPlayerRoot.rotation);
		float num = resetBodyYawDegrees + bodyYaw;
		float num2 = ((Plugin.Settings == null) ? 180f : Plugin.Settings.PlayerHeadPoseBodyYawTurnSpeedDegreesPerSecond.Value);
		float num3 = ((num2 <= 0f) ? num : Mathf.MoveTowardsAngle(yawDegrees, num, num2 * Time.unscaledDeltaTime));
		SetYaw(cachedPlayerRoot, num3);
		ConsumeBodyYawBaseline(Mathf.DeltaAngle(yawDegrees, num3));
		lastObservedBodyYawDegrees = num3;
		hasBodyYawObservation = true;
		return Mathf.DeltaAngle(num3, num);
	}

	private static void ConsumeBodyYawBaseline(float appliedYawDelta)
	{
		lastConsumedBodyYawStepDegrees = appliedYawDelta;
		if (!(Mathf.Abs(appliedYawDelta) <= 0.001f))
		{
			resetBodyYawDegrees = NormalizeAngle(resetBodyYawDegrees + appliedYawDelta);
			consumedBodyYawDegrees = NormalizeAngle(consumedBodyYawDegrees + appliedYawDelta);
			resetHmdRotation = Quaternion.AngleAxis(appliedYawDelta, Vector3.up) * resetHmdRotation;
		}
	}

	private static Quaternion ConsumeSmoothedYaw(Quaternion current, float appliedYawDelta)
	{
		if (Mathf.Abs(appliedYawDelta) <= 0.001f)
		{
			return current;
		}
		Vector3 eulerAngles = current.eulerAngles;
		float x = NormalizeAngle(eulerAngles.x);
		float angle = NormalizeAngle(eulerAngles.y) - appliedYawDelta;
		float z = NormalizeAngle(eulerAngles.z);
		return Quaternion.Euler(x, NormalizeAngle(angle), z);
	}

	private static float GetYawDegrees(Quaternion rotation)
	{
		Vector3 vector = rotation * Vector3.forward;
		vector.y = 0f;
		if (vector.sqrMagnitude <= 0.0001f)
		{
			return 0f;
		}
		vector.Normalize();
		return Mathf.Atan2(vector.x, vector.z) * 57.29578f;
	}

	private static void SetYaw(Transform transform, float yaw)
	{
		Vector3 eulerAngles = transform.rotation.eulerAngles;
		transform.rotation = Quaternion.Euler(eulerAngles.x, yaw, eulerAngles.z);
	}

	private static Quaternion Smooth(Quaternion current, Quaternion target)
	{
		float value = Plugin.Settings.PlayerHeadPoseSmoothFactor.Value;
		if (value <= 0f)
		{
			return target;
		}
		float value2 = 1f - Mathf.Exp((0f - value) * Time.unscaledDeltaTime);
		return Quaternion.Slerp(current, target, Mathf.Clamp01(value2));
	}

	private static void RestoreAppliedOffsets()
	{
		chestOffsetState.RestoreIfStillApplied();
		neckOffsetState.RestoreIfStillApplied();
		headOffsetState.RestoreIfStillApplied();
	}

	private static void ApplyWeightedOffset(Transform? bone, Quaternion delta, float weight, ref BoneOffsetState state)
	{
		if (bone == null || weight <= 0f)
		{
			state.Clear();
			return;
		}
		Quaternion quaternion = Quaternion.Slerp(Quaternion.identity, delta, Mathf.Clamp01(weight));
		state.Save(bone, quaternion, bone.rotation *= quaternion);
	}

	private static float NormalizeAngle(float angle)
	{
		angle %= 360f;
		if (angle > 180f)
		{
			angle -= 360f;
		}
		else if (angle < -180f)
		{
			angle += 360f;
		}
		return angle;
	}

	private static IntPtr GetObjectPointer(Il2CppObjectBase? value)
	{
		if (value != null)
		{
			return IL2CPP.Il2CppObjectBaseToPtr(value);
		}
		return IntPtr.Zero;
	}
}
