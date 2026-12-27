using System;
using BepInEx.Configuration;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using ExposureUnnoticed2.Object3D.Camera;
using ExposureUnnoticed2.Object3D.Player.Scripts;
using SecretFlasherManakaVR;
using UnityEngine;

namespace ManakaComfort;

internal static class HeadTrackingProbe
{
	private static string lastSignature = "";

	private static float nextHeartbeat;

	private static bool warned;

	internal static void LogState(string source)
	{
		ConfigEntry<bool> headTrackingDiagnostics = Comfort.HeadTrackingDiagnostics;
		if (headTrackingDiagnostics == null || !headTrackingDiagnostics.Value || Comfort.Logger == null)
		{
			return;
		}
		try
		{
			PlayerController instance = PlayerController.Instance;
			Camera sourceCamera = SecretFlasherManakaVR.VrRuntimeState.SourceCamera;
			bool value = false;
			string value2 = "";
			try
			{
				value = SecretFlasherManakaVR.PlayerHeadPoseController.ShouldSuppressMode0RightStickY;
			}
			catch (Exception ex)
			{
				value2 = ex.GetType().Name + ":" + ex.Message;
			}
			bool value3 = instance != null && SecretFlasherManakaVR.PlayerHeadPoseController.IsCachedPlayer(instance);
			BaseCameraController baseCameraController = UnityEngine.Object.FindObjectOfType<BaseCameraController>();
			string value4 = ((sourceCamera == null) ? "null" : $"{sourceCamera.name}#{sourceCamera.GetInstanceID()} active={sourceCamera.gameObject.activeInHierarchy} enabled={sourceCamera.enabled} mask={sourceCamera.cullingMask} pos={sourceCamera.transform.position}");
			string value5 = ((baseCameraController == null) ? "null" : $"cam={((baseCameraController.Camera == null) ? "null" : baseCameraController.Camera.name)} fpsMask={baseCameraController.fpsCameraMask} tpsMask={baseCameraController.tpsCameraMask} inventory={baseCameraController.IsActiveInventoryCamera}");
			string value6 = ((instance == null) ? "null" : $"{instance.name}#{instance.GetInstanceID()} scene={instance.gameObject.scene.name}");
			string text = $"vr={SecretFlasherManakaVR.VrRuntimeState.IsVrReady} pose={SecretFlasherManakaVR.VrRuntimeState.HasHeadPose} can={value} active={SecretFlasherManakaVR.PlayerHeadPoseController.IsActiveRecently} cached={value3} player={value6} source={value4} base={value5} err={value2}";
			if (text != lastSignature || Time.unscaledTime >= nextHeartbeat)
			{
				ManualLogSource logger = Comfort.Logger;
				bool isEnabled;
				BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(20, 2, out isEnabled);
				if (isEnabled)
				{
					bepInExInfoLogInterpolatedStringHandler.AppendLiteral("HeadTrackingProbe ");
					bepInExInfoLogInterpolatedStringHandler.AppendFormatted(source);
					bepInExInfoLogInterpolatedStringHandler.AppendLiteral(": ");
					bepInExInfoLogInterpolatedStringHandler.AppendFormatted(text);
				}
				logger.LogInfo(bepInExInfoLogInterpolatedStringHandler);
				lastSignature = text;
				nextHeartbeat = Time.unscaledTime + 2f;
			}
		}
		catch (Exception ex2)
		{
			if (!warned)
			{
				warned = true;
				Comfort.Logger.LogWarning("HeadTrackingProbe failed: " + ex2);
			}
		}
	}
}
