using SecretFlasherManakaVR.OpenVR;
using UnityEngine;

namespace SecretFlasherManakaVR.Runtime;

public sealed class VrRuntimeSettings
{
	public bool EnableVR = true;

	public bool AutoStartSteamVR = true;

	public float IPDScale = 1f;

	public float WorldScale = 1f;

	public float CameraHeightOffset;

	public KeyCode RecenteringKey = KeyCode.F12;

	public bool AutoRecenterOnStart = true;

	public bool SuppressMouseLookInput = true;

	public bool IgnoreHeadPositionForVrCamera = true;

	public float HeadPositionCameraOffsetMinX = -1f;

	public float HeadPositionCameraOffsetMaxX = 1f;

	public float HeadPositionCameraOffsetMinY = -1f;

	public float HeadPositionCameraOffsetMaxY = 1f;

	public float HeadPositionCameraOffsetMinZ = -1f;

	public float HeadPositionCameraOffsetMaxZ = 1f;

	public float VrCameraBasePositionSmoothFactor = 18f;

	public float VrCameraBaseRotationSmoothFactor = 24f;

	public VrSourceRotationMode SourceRotationMode = VrSourceRotationMode.SourceYawOnly;

	public float SceneTransitionVrPauseSeconds = 1.5f;

	public bool UseOpenVRProjection = true;

	public OpenVRProjectionMode OpenVRProjectionMode = OpenVRProjectionMode.RawSwapVertical;

	public bool UseSourceProjectionForCulling = true;

	public bool FlipSubmitV = true;

	public bool DisableSourceCameraRendering;

	public bool DisableMirrorManagersWhileVrActive = true;

	public bool DisableTargetTextureCameras = true;

	public bool PreventReflectionReenableWhileVrActive = true;

	public bool BlockReflectionCameraRenderWhileVrActive = true;

	public bool BlockNestedCameraRenderDuringVrRender = true;

	public bool DisableReflectionProbes;

	public string ReflectionCameraNameKeywords = "mirror,reflect,reflection,planar,water";

	public bool EnableVrMirrorRenderer = true;

	public int VrMirrorUpdateIntervalFrames = 1;

	public int VrMirrorMaxUpdatesPerFrame = 1;

	public float VrMirrorMaxDistance = 12f;

	public bool EnableVrCameraPostProcessing = true;

	public string VrCameraPostProcessingWhitelist = "UB.VignettesPE,UB.ExposuresPE,UB.BleachsBypassPE,UB.VintagesPE";

	public string VrPp2EffectWhitelist = string.Empty;

	public int VrPp2VolumeLayer = 30;

	public bool EnableVrUiBridge = true;

	public bool ConvertOverlayCanvasToWorldSpace = true;

	public bool EnableCustomMissionCameraPreviewFix = true;

	public VrUiFollowMode VrUiFollowMode;

	public bool IgnoreHeadRollForVrUi = true;

	public float VrUiDistance = 1.4f;

	public float VrUiVerticalOffset = -0.1f;

	public float VrUiPanelScale = 1.05f;

	public float VrUiPanelPixelOffsetY = -100f;

	public float VrUiStatusInfoOffsetX = -150f;

	public float VrUiStatusInfoOffsetY;

	public bool EnableVrFullscreenEffectLayer = true;

	public float VrFullscreenEffectPanelScale = 1.08f;

	public float VrFullscreenEffectCurveDegrees = 36f;

	public float VrFullscreenEffectDepthOffset = 0.01f;

	public float VrFullscreenEffectHeartBeatAlphaBoost = 8f;

	public float VrUiFaceRtOffsetX;

	public float VrUiFaceRtOffsetY;

	public float VrUiFaceRtScale = 1f;

	public float VrUiBodyRtOffsetX;

	public float VrUiBodyRtOffsetY;

	public float VrUiBodyRtScale = 1f;

	public float VrUiMaxScanInterval = 1f;

	public string VrUiCanvasNameWhitelist = string.Empty;

	public string VrUiCanvasNameBlacklist = string.Empty;

	public bool FixNpcWorldSpaceUi = true;

	public float NpcWorldSpaceUiVerticalOffset = 0.25f;

	public float NpcWorldSpaceUiScale = 0.0015f;

	public float NpcWorldSpaceUiMinScaleDistance = 3f;

	public float NpcWorldSpaceUiMaxScaleDistance = 7f;

	public float RenderScale = 1f;

	public int FallbackRenderWidth = 1512;

	public int FallbackRenderHeight = 1680;

	public int AntiAliasing = 1;

	public float MissingCameraRetrySeconds = 1f;

	public void Sanitize()
	{
		IPDScale = Mathf.Clamp(IPDScale, 0.1f, 4f);
		WorldScale = Mathf.Clamp(WorldScale, 0.01f, 100f);
		RenderScale = Mathf.Clamp(RenderScale, 0.25f, 2f);
		SceneTransitionVrPauseSeconds = Mathf.Clamp(SceneTransitionVrPauseSeconds, 0f, 10f);
		VrPp2VolumeLayer = Mathf.Clamp(VrPp2VolumeLayer, 0, 31);
		FallbackRenderWidth = Mathf.Clamp(FallbackRenderWidth, 256, 8192);
		FallbackRenderHeight = Mathf.Clamp(FallbackRenderHeight, 256, 8192);
		AntiAliasing = Mathf.Clamp(AntiAliasing, 1, 8);
		MissingCameraRetrySeconds = Mathf.Clamp(MissingCameraRetrySeconds, 0.1f, 10f);
		VrMirrorUpdateIntervalFrames = Mathf.Clamp(VrMirrorUpdateIntervalFrames, 1, 30);
		VrMirrorMaxUpdatesPerFrame = Mathf.Clamp(VrMirrorMaxUpdatesPerFrame, 1, 4);
		VrMirrorMaxDistance = Mathf.Clamp(VrMirrorMaxDistance, 0f, 100f);
		SanitizeRange(ref HeadPositionCameraOffsetMinX, ref HeadPositionCameraOffsetMaxX);
		SanitizeRange(ref HeadPositionCameraOffsetMinY, ref HeadPositionCameraOffsetMaxY);
		SanitizeRange(ref HeadPositionCameraOffsetMinZ, ref HeadPositionCameraOffsetMaxZ);
		VrCameraBasePositionSmoothFactor = Mathf.Clamp(VrCameraBasePositionSmoothFactor, 0f, 120f);
		VrCameraBaseRotationSmoothFactor = Mathf.Clamp(VrCameraBaseRotationSmoothFactor, 0f, 120f);
		VrUiDistance = Mathf.Clamp(VrUiDistance, 0.25f, 5f);
		VrUiVerticalOffset = Mathf.Clamp(VrUiVerticalOffset, -2f, 2f);
		VrUiPanelScale = Mathf.Clamp(VrUiPanelScale, 0.25f, 3f);
		VrUiPanelPixelOffsetY = Mathf.Clamp(VrUiPanelPixelOffsetY, -2160f, 2160f);
		VrUiStatusInfoOffsetX = Mathf.Clamp(VrUiStatusInfoOffsetX, -4096f, 4096f);
		VrUiStatusInfoOffsetY = Mathf.Clamp(VrUiStatusInfoOffsetY, -4096f, 4096f);
		VrFullscreenEffectPanelScale = Mathf.Clamp(VrFullscreenEffectPanelScale, 0.25f, 3f);
		VrFullscreenEffectCurveDegrees = Mathf.Clamp(VrFullscreenEffectCurveDegrees, 0f, 120f);
		VrFullscreenEffectDepthOffset = Mathf.Clamp(VrFullscreenEffectDepthOffset, -0.25f, 0.25f);
		VrFullscreenEffectHeartBeatAlphaBoost = Mathf.Clamp(VrFullscreenEffectHeartBeatAlphaBoost, 1f, 30f);
		VrUiFaceRtOffsetX = Mathf.Clamp(VrUiFaceRtOffsetX, -4096f, 4096f);
		VrUiFaceRtOffsetY = Mathf.Clamp(VrUiFaceRtOffsetY, -4096f, 4096f);
		VrUiFaceRtScale = Mathf.Clamp(VrUiFaceRtScale, 0.1f, 5f);
		VrUiBodyRtOffsetX = Mathf.Clamp(VrUiBodyRtOffsetX, -4096f, 4096f);
		VrUiBodyRtOffsetY = Mathf.Clamp(VrUiBodyRtOffsetY, -4096f, 4096f);
		VrUiBodyRtScale = Mathf.Clamp(VrUiBodyRtScale, 0.1f, 5f);
		VrUiMaxScanInterval = Mathf.Clamp(VrUiMaxScanInterval, 0.25f, 10f);
		NpcWorldSpaceUiVerticalOffset = Mathf.Clamp(NpcWorldSpaceUiVerticalOffset, -1f, 2f);
		NpcWorldSpaceUiScale = Mathf.Clamp(NpcWorldSpaceUiScale, 0.0002f, 0.02f);
		NpcWorldSpaceUiMinScaleDistance = Mathf.Clamp(NpcWorldSpaceUiMinScaleDistance, 0.25f, 50f);
		NpcWorldSpaceUiMaxScaleDistance = Mathf.Clamp(NpcWorldSpaceUiMaxScaleDistance, NpcWorldSpaceUiMinScaleDistance, 100f);
		if (string.IsNullOrWhiteSpace(ReflectionCameraNameKeywords))
		{
			ReflectionCameraNameKeywords = "mirror,reflect,reflection,planar,water";
		}
		if (string.IsNullOrWhiteSpace(VrCameraPostProcessingWhitelist))
		{
			EnableVrCameraPostProcessing = false;
		}
	}

	private static void SanitizeRange(ref float minimum, ref float maximum)
	{
		minimum = Mathf.Clamp(minimum, -10f, 10f);
		maximum = Mathf.Clamp(maximum, -10f, 10f);
		if (!(minimum <= maximum))
		{
			float num = minimum;
			minimum = maximum;
			maximum = num;
		}
	}

	public VrRuntimeSettings Clone()
	{
		return (VrRuntimeSettings)MemberwiseClone();
	}
}
