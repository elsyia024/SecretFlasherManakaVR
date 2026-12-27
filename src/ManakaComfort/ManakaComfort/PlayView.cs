using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using ExposureUnnoticed2.Object3D.Camera;
using ExposureUnnoticed2.Object3D.Player.Scripts;
using SecretFlasherManakaVR;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ManakaComfort;

internal static class PlayView
{
	private const float DeadZone = 0.2f;

	private const float TurnSpeed = 95f;

	private const float BodySpeed = 360f;

	private static bool ready;

	private static bool background;

	private static bool previous;

	private static bool anchored;

	private static float yaw;

	private static float heading;

	private static float turnStep;

	private static int inputFrame = -1;

	private static int bodyFrame = -1;

	private static int playerId;

	private static int cameraId;

	private static int scene;

	private static string lastFaceBlock = "";

	private static float nextFaceDiagnostic;

	private static Camera viewCamera;

	private static BaseCameraController viewController;

	private static Vector3 walk;

	internal static bool Active
	{
		get
		{
			if (anchored && SecretFlasherManakaVR.VrRuntimeState.IsVrReady && SecretFlasherManakaVR.VrRuntimeState.HasHeadPose && PlayerController.Instance != null)
			{
				return IsFirstPerson(SecretFlasherManakaVR.VrRuntimeState.SourceCamera);
			}
			return false;
		}
	}

	internal static void Disarm()
	{
		ready = true;
		turnStep = 0f;
		walk = Vector3.zero;
	}

	internal static void Center()
	{
		Disarm();
	}

	internal static void Forget()
	{
		anchored = false;
		Disarm();
	}

	private static bool IsFirstPerson(Camera camera)
	{
		if (camera == null)
		{
			return false;
		}
		if (camera != viewCamera || viewController == null)
		{
			viewCamera = camera;
			viewController = camera.GetComponentInParent<BaseCameraController>();
			if (viewController == null)
			{
				BaseCameraController baseCameraController = UnityEngine.Object.FindObjectOfType<BaseCameraController>();
				if (baseCameraController != null && baseCameraController.Camera == camera)
				{
					viewController = baseCameraController;
				}
			}
		}
		if (viewController != null && viewController.Camera == camera)
		{
			return camera.cullingMask == viewController.fpsCameraMask;
		}
		return false;
	}

	internal static void Base(ref Quaternion rotation)
	{
		PlayerController instance = PlayerController.Instance;
		Camera sourceCamera = SecretFlasherManakaVR.VrRuntimeState.SourceCamera;
		if (instance == null || !IsFirstPerson(sourceCamera))
		{
			Forget();
			return;
		}
		int instanceID = instance.GetInstanceID();
		int instanceID2 = sourceCamera.GetInstanceID();
		int handle = SceneManager.GetActiveScene().handle;
		if (!anchored || playerId != instanceID || cameraId != instanceID2 || scene != handle)
		{
			playerId = instanceID;
			cameraId = instanceID2;
			scene = handle;
			yaw = rotation.eulerAngles.y;
			heading = yaw;
			anchored = true;
		}
		rotation = Quaternion.AngleAxis(yaw, Vector3.up);
	}

	internal static void Turn(float x)
	{
		if (inputFrame != Time.frameCount)
		{
			inputFrame = Time.frameCount;
			turnStep = 0f;
			float num = Math.Abs(x);
			if (num <= 0.2f)
			{
				ready = true;
			}
			else if (ready && Active)
			{
				turnStep = (float)Math.Sign(x) * Mathf.Clamp01((num - 0.2f) / 0.8f) * 95f * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
				yaw = Mathf.Repeat(yaw + turnStep, 360f);
			}
		}
	}

	internal static Vector2 Move(Vector2 stick)
	{
		walk = Vector3.zero;
		if (!Active || SecretFlasherManakaVR.VrRuntimeState.SourceCamera == null)
		{
			return stick;
		}
		Vector3 vector = Quaternion.AngleAxis(yaw, Vector3.up) * SecretFlasherManakaVR.VrRuntimeState.HeadTrackingRotation * Vector3.forward;
		if (vector.x * vector.x + vector.z * vector.z > 0.0025f)
		{
			heading = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
		}
		if (stick.sqrMagnitude < 0.04f)
		{
			return Vector2.zero;
		}
		walk = Quaternion.AngleAxis(heading, Vector3.up) * new Vector3(stick.x, 0f, stick.y);
		Vector3 vector2 = Quaternion.AngleAxis(0f - SecretFlasherManakaVR.VrRuntimeState.SourceCamera.transform.eulerAngles.y, Vector3.up) * walk;
		return new Vector2(vector2.x, vector2.z);
	}

	internal static void Face(PlayerLocomotion loco)
	{
		if (!Active || inputFrame != Time.frameCount || bodyFrame == Time.frameCount)
		{
			return;
		}
		PlayerStateModel playerStateModel = loco.playerStateModel;
		GameObject root = loco.root;
		if (playerStateModel == null || root == null)
		{
			LogFaceBlock("missing-state-or-root", playerStateModel);
			return;
		}
		bool num = playerStateModel.IsSit || playerStateModel.IsFixedPositionRotation || playerStateModel.IsFixedWarpPositionRotation || playerStateModel.IsAutoChase || playerStateModel.IsAutoRun;
		bool flag = playerStateModel.InvalidLocomotionTime > 0f;
		bool flag2 = playerStateModel.CurrentState != 0 || playerStateModel.IsPlayingSomeNonMoveAction;
		if (num)
		{
			LogFaceBlock("hard-lock", playerStateModel);
			return;
		}
		Vector3 eulerAngles = root.transform.eulerAngles;
		if (turnStep != 0f)
		{
			eulerAngles.y += turnStep;
		}
		else
		{
			if (flag2 || flag || !(walk.sqrMagnitude > 0.04f))
			{
				LogFaceBlock(flag2 ? "action-without-turn-input" : (flag ? "invalid-locomotion" : "no-steering"), playerStateModel);
				return;
			}
			eulerAngles.y = Mathf.MoveTowardsAngle(eulerAngles.y, Mathf.Atan2(walk.x, walk.z) * 57.29578f, 360f * Time.deltaTime);
		}
		bodyFrame = Time.frameCount;
		LogFaceBlock("", playerStateModel);
		root.transform.eulerAngles = eulerAngles;
	}

	private static void LogFaceBlock(string reason, PlayerStateModel state)
	{
		if (!Comfort.HeadTrackingDiagnostics.Value || (reason == lastFaceBlock && Time.unscaledTime < nextFaceDiagnostic))
		{
			return;
		}
		lastFaceBlock = reason;
		nextFaceDiagnostic = Time.unscaledTime + 2f;
		bool isEnabled;
		BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler;
		if (state == null)
		{
			ManualLogSource logger = Comfort.Logger;
			bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(14, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExInfoLogInterpolatedStringHandler.AppendLiteral("Face blocked: ");
				bepInExInfoLogInterpolatedStringHandler.AppendFormatted(reason);
			}
			logger.LogInfo(bepInExInfoLogInterpolatedStringHandler);
			return;
		}
		ManualLogSource logger2 = Comfort.Logger;
		bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(76, 11, out isEnabled);
		if (isEnabled)
		{
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral("Face ");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted((reason.Length == 0) ? "steering active" : ("blocked: " + reason));
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" state=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(state.CurrentState);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" sit=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(state.IsSit);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" fixed=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(state.IsFixedPositionRotation);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" warp=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(state.IsFixedWarpPositionRotation);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" invalid=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(state.InvalidLocomotionTime, "0.000");
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" nonMove=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(state.IsPlayingSomeNonMoveAction);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" chase=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(state.IsAutoChase);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" autoRun=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(state.IsAutoRun);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" walk=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(walk.sqrMagnitude, "0.000");
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" turn=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(turnStep, "0.000");
		}
		logger2.LogInfo(bepInExInfoLogInterpolatedStringHandler);
	}

	internal static void Start()
	{
		if (!background)
		{
			previous = Application.runInBackground;
			background = true;
		}
		Application.runInBackground = true;
		Forget();
	}

	internal static void Stop()
	{
		if (background)
		{
			Application.runInBackground = previous;
			background = false;
		}
		viewCamera = null;
		viewController = null;
		Forget();
	}
}
