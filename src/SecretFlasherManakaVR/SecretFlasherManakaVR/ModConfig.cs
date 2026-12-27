using BepInEx.Configuration;
using SecretFlasherManakaVR.OpenVR;
using SecretFlasherManakaVR.Runtime;
using UnityEngine;

namespace SecretFlasherManakaVR;

public sealed class ModConfig
{
	private const string CoreSection = "01 Core - 核心启动";

	private const string StereoSection = "02 Stereo Rendering - 立体渲染";

	private const string InputSection = "03 Input - 输入";

	private const string BodySection = "04 Body And View - 身体与视角";

	private const string VrUiSection = "05 VR UI Panel - VR界面面板";

	private const string NpcUiSection = "06 NPC UI - NPC标记界面";

	public ConfigEntry<bool> EnableVR { get; }

	public ConfigEntry<bool> AutoStartSteamVR { get; }

	public FixedConfigValue<float> IPDScale { get; }

	public FixedConfigValue<float> WorldScale { get; }

	public ConfigEntry<float> CameraHeightOffset { get; }

	public ConfigEntry<KeyCode> RecenteringKey { get; }

	public FixedConfigValue<bool> AutoRecenterOnStart { get; }

	public FixedConfigValue<bool> SuppressMouseLookInput { get; }

	public ConfigEntry<bool> EnableQuest3InputMapping { get; }

	public FixedConfigValue<string> Quest3InputActionManifestPath { get; }

	public FixedConfigValue<float> Quest3LongPressSeconds { get; }

	public ConfigEntry<float> Quest3RightStickDeadzone { get; }

	public FixedConfigValue<float> Quest3RightStickDiagonalGuardDegrees { get; }

	public FixedConfigValue<float> Quest3TriggerPressThreshold { get; }

	public FixedConfigValue<Quest3CursorRayDirection> Quest3CursorRayDirection { get; }

	public FixedConfigValue<float> Quest3CursorRayLength { get; }

	public FixedConfigValue<float> Quest3CursorRayPitchOffsetDegrees { get; }

	public FixedConfigValue<float> Quest3CursorRayYawOffsetDegrees { get; }

	public FixedConfigValue<float> Quest3CursorRayRollOffsetDegrees { get; }

	public ConfigEntry<bool> EnablePlayerHeadPoseControl { get; }

	public ConfigEntry<float> PlayerHeadPoseFollowDistance { get; }

	public ConfigEntry<float> PlayerHeadPoseYawLimitDegrees { get; }

	public ConfigEntry<float> PlayerHeadPosePitchLimitDegrees { get; }

	public ConfigEntry<float> PlayerHeadPoseRollLimitDegrees { get; }

	public ConfigEntry<bool> PlayerHeadPoseYawTurnsBodyWhileMoving { get; }

	public ConfigEntry<float> PlayerHeadPoseBodyYawTurnSpeedDegreesPerSecond { get; }

	public ConfigEntry<bool> IgnoreHeadPositionForVrCamera { get; }

	public ConfigEntry<float> HeadPositionCameraOffsetMinX { get; }

	public ConfigEntry<float> HeadPositionCameraOffsetMaxX { get; }

	public ConfigEntry<float> HeadPositionCameraOffsetMinY { get; }

	public ConfigEntry<float> HeadPositionCameraOffsetMaxY { get; }

	public ConfigEntry<float> HeadPositionCameraOffsetMinZ { get; }

	public ConfigEntry<float> HeadPositionCameraOffsetMaxZ { get; }

	public ConfigEntry<float> VrCameraBasePositionSmoothFactor { get; }

	public ConfigEntry<float> VrCameraBaseRotationSmoothFactor { get; }

	public ConfigEntry<float> PlayerHeadPoseChestWeight { get; }

	public ConfigEntry<float> PlayerHeadPoseNeckWeight { get; }

	public ConfigEntry<float> PlayerHeadPoseHeadWeight { get; }

	public ConfigEntry<float> PlayerHeadPoseSmoothFactor { get; }

	public ConfigEntry<bool> HidePlayerNeckInVrFirstPerson { get; }

	public FixedConfigValue<VrSourceRotationMode> SourceRotationMode { get; }

	public ConfigEntry<bool> EnableVrMirrorRenderer { get; }

	public ConfigEntry<int> VrMirrorUpdateIntervalFrames { get; }

	public ConfigEntry<int> VrMirrorMaxUpdatesPerFrame { get; }

	public ConfigEntry<float> VrMirrorMaxDistance { get; }

	public FixedConfigValue<float> SceneTransitionVrPauseSeconds { get; }

	public ConfigEntry<float> RenderScale { get; }

	public ConfigEntry<bool> EnableVrCameraPostProcessing { get; }

	public ConfigEntry<string> VrCameraPostProcessingWhitelist { get; }

	public ConfigEntry<string> VrPp2EffectWhitelist { get; }

	public ConfigEntry<int> VrPp2VolumeLayer { get; }

	public FixedConfigValue<bool> UseOpenVRProjection { get; }

	public FixedConfigValue<OpenVRProjectionMode> OpenVRProjectionMode { get; }

	public FixedConfigValue<bool> UseSourceProjectionForCulling { get; }

	public FixedConfigValue<bool> FlipSubmitV { get; }

	public FixedConfigValue<bool> SuppressBlackCensorOnChangeNullRefs { get; }

	public FixedConfigValue<bool> DisableSourceCameraRendering { get; }

	public FixedConfigValue<bool> DisableMirrorManagersWhileVrActive { get; }

	public FixedConfigValue<bool> DisableTargetTextureCameras { get; }

	public FixedConfigValue<bool> PreventReflectionReenableWhileVrActive { get; }

	public FixedConfigValue<bool> BlockReflectionCameraRenderWhileVrActive { get; }

	public FixedConfigValue<bool> BlockNestedCameraRenderDuringVrRender { get; }

	public FixedConfigValue<bool> DisableReflectionProbes { get; }

	public FixedConfigValue<string> ReflectionCameraNameKeywords { get; }

	public ConfigEntry<bool> EnableVrUiBridge { get; }

	public ConfigEntry<bool> ConvertOverlayCanvasToWorldSpace { get; }

	public ConfigEntry<bool> EnableCustomMissionCameraPreviewFix { get; }

	public ConfigEntry<VrUiFollowMode> VrUiFollowMode { get; }

	public ConfigEntry<bool> IgnoreHeadRollForVrUi { get; }

	public ConfigEntry<float> VrUiDistance { get; }

	public ConfigEntry<float> VrUiVerticalOffset { get; }

	public ConfigEntry<float> VrUiPanelScale { get; }

	public ConfigEntry<float> VrUiPanelPixelOffsetY { get; }

	public ConfigEntry<float> VrUiStatusInfoOffsetX { get; }

	public ConfigEntry<float> VrUiStatusInfoOffsetY { get; }

	public ConfigEntry<bool> EnableVrFullscreenEffectLayer { get; }

	public ConfigEntry<float> VrFullscreenEffectPanelScale { get; }

	public ConfigEntry<float> VrFullscreenEffectCurveDegrees { get; }

	public ConfigEntry<float> VrFullscreenEffectDepthOffset { get; }

	public ConfigEntry<float> VrFullscreenEffectHeartBeatAlphaBoost { get; }

	public ConfigEntry<float> VrUiFaceRtOffsetX { get; }

	public ConfigEntry<float> VrUiFaceRtOffsetY { get; }

	public ConfigEntry<float> VrUiFaceRtScale { get; }

	public ConfigEntry<float> VrUiBodyRtOffsetX { get; }

	public ConfigEntry<float> VrUiBodyRtOffsetY { get; }

	public ConfigEntry<float> VrUiBodyRtScale { get; }

	public ConfigEntry<float> VrUiMaxScanInterval { get; }

	public ConfigEntry<string> VrUiCanvasNameWhitelist { get; }

	public ConfigEntry<string> VrUiCanvasNameBlacklist { get; }

	public ConfigEntry<bool> FixNpcWorldSpaceUi { get; }

	public ConfigEntry<float> NpcWorldSpaceUiVerticalOffset { get; }

	public ConfigEntry<float> NpcWorldSpaceUiScale { get; }

	public ConfigEntry<float> NpcWorldSpaceUiMinScaleDistance { get; }

	public ConfigEntry<float> NpcWorldSpaceUiMaxScaleDistance { get; }

	private static FixedConfigValue<T> Fixed<T>(T value)
	{
		return new FixedConfigValue<T>(value);
	}

	private ModConfig(ConfigFile config)
	{
		EnableVR = config.Bind("01 Core - 核心启动", "EnableVR", defaultValue: true, "Enable the SteamVR/OpenVR runtime. If initialization fails, the plugin logs the error and leaves the normal game running.");
		AutoStartSteamVR = config.Bind("01 Core - 核心启动", "AutoStartSteamVR", defaultValue: true, "Allow the runtime layer to ask OpenVR to start SteamVR if it is not already running.");
		IPDScale = Fixed(1f);
		WorldScale = Fixed(1f);
		CameraHeightOffset = config.Bind("02 Stereo Rendering - 立体渲染", "CameraHeightOffset", 0f, new ConfigDescription("Additional vertical offset in Unity world units applied to the VR camera rig.", new AcceptableValueRange<float>(-5f, 5f)));
		RecenteringKey = config.Bind("03 Input - 输入", "RecenteringKey", KeyCode.F12, "Keyboard key used to recenter the current HMD forward direction.");
		AutoRecenterOnStart = Fixed(value: true);
		SuppressMouseLookInput = Fixed(value: true);
		EnableQuest3InputMapping = config.Bind("03 Input - 输入", "EnableQuest3InputMapping", defaultValue: true, "Enable Quest 3 controller mapping through SteamVR/OpenVR input. Disable to leave the game's original input untouched.");
		Quest3InputActionManifestPath = Fixed(string.Empty);
		Quest3LongPressSeconds = Fixed(0.5f);
		Quest3RightStickDeadzone = config.Bind("03 Input - 输入", "Quest3RightStickDeadzone", 0.35f, new ConfigDescription("Deadzone for cursor-mode right-stick Q/E/scroll mapping.", new AcceptableValueRange<float>(0f, 0.95f)));
		Quest3RightStickDiagonalGuardDegrees = Fixed(15f);
		Quest3TriggerPressThreshold = Fixed(0.35f);
		Quest3CursorRayDirection = Fixed(SecretFlasherManakaVR.Quest3CursorRayDirection.Forward);
		Quest3CursorRayLength = Fixed(6f);
		Quest3CursorRayPitchOffsetDegrees = Fixed(0f);
		Quest3CursorRayYawOffsetDegrees = Fixed(0f);
		Quest3CursorRayRollOffsetDegrees = Fixed(0f);
		EnablePlayerHeadPoseControl = config.Bind("04 Body And View - 身体与视角", "EnablePlayerHeadPoseControl", defaultValue: true, "While VR is active and the game camera is attached to the first-person player camera target, add HMD-relative rotation to the player head/neck/chest bones.");
		PlayerHeadPoseFollowDistance = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPoseFollowDistance", 0.75f, new ConfigDescription("Maximum distance from the source camera to the player's first-person camera target for HMD head pose control to activate. GameOver detached cameras should exceed this.", new AcceptableValueRange<float>(0.05f, 3f)));
		PlayerHeadPoseYawLimitDegrees = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPoseYawLimitDegrees", 70f, new ConfigDescription("Maximum left/right HMD yaw applied to the player body rig.", new AcceptableValueRange<float>(0f, 120f)));
		PlayerHeadPosePitchLimitDegrees = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPosePitchLimitDegrees", 55f, new ConfigDescription("Maximum up/down HMD pitch applied to the player body rig.", new AcceptableValueRange<float>(0f, 90f)));
		PlayerHeadPoseRollLimitDegrees = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPoseRollLimitDegrees", 20f, new ConfigDescription("Maximum HMD roll applied to the player head. Keep this small to avoid exaggerated sideways head tilt.", new AcceptableValueRange<float>(0f, 45f)));
		PlayerHeadPoseYawTurnsBodyWhileMoving = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPoseYawTurnsBodyWhileMoving", defaultValue: true, "When enabled, HMD yaw keeps driving head bones while standing still, but turns the player's body toward the HMD facing direction while the game reports actual player movement.");
		PlayerHeadPoseBodyYawTurnSpeedDegreesPerSecond = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPoseBodyYawTurnSpeedDegreesPerSecond", 180f, new ConfigDescription("Maximum degrees per second used when HMD yaw turns the player body while moving. The consumed HMD yaw is matched to the actual interpolated body yaw step.", new AcceptableValueRange<float>(0f, 1080f)));
		IgnoreHeadPositionForVrCamera = config.Bind("04 Body And View - 身体与视角", "IgnoreHeadPositionForVrCamera", defaultValue: true, "When enabled, HMD positional movement is clamped before it is added to the VR camera. HMD rotation, IPD, and player head bone control still apply.");
		HeadPositionCameraOffsetMinX = config.Bind("04 Body And View - 身体与视角", "HeadPositionCameraOffsetMinX", -1f, new ConfigDescription("Minimum local X HMD positional offset applied to the VR camera when IgnoreHeadPositionForVrCamera is enabled.", new AcceptableValueRange<float>(-10f, 10f)));
		HeadPositionCameraOffsetMaxX = config.Bind("04 Body And View - 身体与视角", "HeadPositionCameraOffsetMaxX", 1f, new ConfigDescription("Maximum local X HMD positional offset applied to the VR camera when IgnoreHeadPositionForVrCamera is enabled.", new AcceptableValueRange<float>(-10f, 10f)));
		HeadPositionCameraOffsetMinY = config.Bind("04 Body And View - 身体与视角", "HeadPositionCameraOffsetMinY", -1f, new ConfigDescription("Minimum local Y HMD positional offset applied to the VR camera when IgnoreHeadPositionForVrCamera is enabled.", new AcceptableValueRange<float>(-10f, 10f)));
		HeadPositionCameraOffsetMaxY = config.Bind("04 Body And View - 身体与视角", "HeadPositionCameraOffsetMaxY", 1f, new ConfigDescription("Maximum local Y HMD positional offset applied to the VR camera when IgnoreHeadPositionForVrCamera is enabled.", new AcceptableValueRange<float>(-10f, 10f)));
		HeadPositionCameraOffsetMinZ = config.Bind("04 Body And View - 身体与视角", "HeadPositionCameraOffsetMinZ", -1f, new ConfigDescription("Minimum local Z HMD positional offset applied to the VR camera when IgnoreHeadPositionForVrCamera is enabled.", new AcceptableValueRange<float>(-10f, 10f)));
		HeadPositionCameraOffsetMaxZ = config.Bind("04 Body And View - 身体与视角", "HeadPositionCameraOffsetMaxZ", 1f, new ConfigDescription("Maximum local Z HMD positional offset applied to the VR camera when IgnoreHeadPositionForVrCamera is enabled.", new AcceptableValueRange<float>(-10f, 10f)));
		VrCameraBasePositionSmoothFactor = config.Bind("04 Body And View - 身体与视角", "VrCameraBasePositionSmoothFactor", 18f, new ConfigDescription("Smoothing speed for the source camera base position before HMD pose is applied. Higher values follow faster; 0 disables position smoothing.", new AcceptableValueRange<float>(0f, 120f)));
		VrCameraBaseRotationSmoothFactor = config.Bind("04 Body And View - 身体与视角", "VrCameraBaseRotationSmoothFactor", 24f, new ConfigDescription("Smoothing speed for the source camera base rotation/yaw before HMD pose is applied. Higher values follow faster; 0 disables rotation smoothing.", new AcceptableValueRange<float>(0f, 120f)));
		PlayerHeadPoseChestWeight = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPoseChestWeight", 0.15f, new ConfigDescription("Fraction of the limited HMD rotation added to the chest.", new AcceptableValueRange<float>(0f, 1f)));
		PlayerHeadPoseNeckWeight = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPoseNeckWeight", 0.3f, new ConfigDescription("Fraction of the limited HMD rotation added to the neck.", new AcceptableValueRange<float>(0f, 1f)));
		PlayerHeadPoseHeadWeight = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPoseHeadWeight", 0.55f, new ConfigDescription("Fraction of the limited HMD rotation added to the head.", new AcceptableValueRange<float>(0f, 1f)));
		PlayerHeadPoseSmoothFactor = config.Bind("04 Body And View - 身体与视角", "PlayerHeadPoseSmoothFactor", 18f, new ConfigDescription("Smoothing speed for HMD-to-body head rotation. Higher values follow faster.", new AcceptableValueRange<float>(0f, 60f)));
		HidePlayerNeckInVrFirstPerson = config.Bind("04 Body And View - 身体与视角", "HidePlayerNeckInVrFirstPerson", defaultValue: true, "When enabled, hide neck-weighted triangles from the player body mesh while VR first-person head pose control is active.");
		SourceRotationMode = Fixed(VrSourceRotationMode.SourceYawOnly);
		EnableVrMirrorRenderer = config.Bind("02 Stereo Rendering - 立体渲染", "EnableVrMirrorRenderer", defaultValue: true, "Render scene mirrors by letting the original MirrorManager prepare cameras/materials, then rendering those cameras from VRMod's controlled loop.");
		VrMirrorUpdateIntervalFrames = config.Bind("02 Stereo Rendering - 立体渲染", "VrMirrorUpdateIntervalFrames", 1, new ConfigDescription("Render each scene mirror once every N frames per eye. Keep this at 1 for stable VR mirrors.", new AcceptableValueRange<int>(1, 30)));
		VrMirrorMaxUpdatesPerFrame = config.Bind("02 Stereo Rendering - 立体渲染", "VrMirrorMaxUpdatesPerFrame", 1, new ConfigDescription("Maximum number of scene mirrors rendered in a single VR frame.", new AcceptableValueRange<int>(1, 4)));
		VrMirrorMaxDistance = config.Bind("02 Stereo Rendering - 立体渲染", "VrMirrorMaxDistance", 12f, new ConfigDescription("Maximum distance from the HMD to a mirror before VRMod stops updating it. Set 0 to disable distance culling.", new AcceptableValueRange<float>(0f, 100f)));
		SceneTransitionVrPauseSeconds = Fixed(1.5f);
		RenderScale = config.Bind("02 Stereo Rendering - 立体渲染", "RenderScale", 0.5f, new ConfigDescription("Scale applied to the OpenVR recommended eye texture size. Lower values are safer while stabilizing the injected renderer.", new AcceptableValueRange<float>(0.25f, 1.5f)));
		EnableVrCameraPostProcessing = config.Bind("02 Stereo Rendering - 立体渲染", "EnableVrCameraPostProcessing", defaultValue: true, "Copy whitelisted source-camera post-processing components to the VR eye cameras only when the source camera changes or the scene changes.");
		VrCameraPostProcessingWhitelist = config.Bind("02 Stereo Rendering - 立体渲染", "VrCameraPostProcessingWhitelist", "UB.VignettesPE,UB.ExposuresPE,UB.BleachsBypassPE,UB.VintagesPE", "Comma-separated full component type names allowed to be copied from the source camera to the VR eye cameras. This is sync-on-source-camera-change / sync-on-scene-change only.");
		VrPp2EffectWhitelist = config.Bind("02 Stereo Rendering - 立体渲染", "VrPp2EffectWhitelist", string.Empty, "Comma-separated PPv2 effect names copied into VRmod-owned filtered PostProcessVolumes. Test one at a time, for example Bloom, then Bloom,ColorGrading. Leave empty to disable PPv2 copying.");
		VrPp2VolumeLayer = config.Bind("02 Stereo Rendering - 立体渲染", "VrPp2VolumeLayer", 30, new ConfigDescription("Unity layer used internally for VRmod-owned filtered PPv2 volumes. Use an otherwise unused layer.", new AcceptableValueRange<int>(0, 31)));
		UseOpenVRProjection = Fixed(value: true);
		OpenVRProjectionMode = Fixed(SecretFlasherManakaVR.OpenVR.OpenVRProjectionMode.RawSwapVertical);
		UseSourceProjectionForCulling = Fixed(value: true);
		FlipSubmitV = Fixed(value: true);
		SuppressBlackCensorOnChangeNullRefs = Fixed(value: true);
		DisableSourceCameraRendering = Fixed(value: false);
		DisableMirrorManagersWhileVrActive = Fixed(value: true);
		DisableTargetTextureCameras = Fixed(value: true);
		PreventReflectionReenableWhileVrActive = Fixed(value: true);
		BlockReflectionCameraRenderWhileVrActive = Fixed(value: true);
		BlockNestedCameraRenderDuringVrRender = Fixed(value: true);
		DisableReflectionProbes = Fixed(value: false);
		ReflectionCameraNameKeywords = Fixed("mirror,reflect,reflection,planar,water");
		EnableVrUiBridge = config.Bind("05 VR UI Panel - VR界面面板", "EnableVrUiBridge", defaultValue: true, "Convert supported game UI canvases so they are visible in the VR eye cameras.");
		ConvertOverlayCanvasToWorldSpace = config.Bind("05 VR UI Panel - VR界面面板", "ConvertOverlayCanvasToWorldSpace", defaultValue: true, "Capture supported screen-space canvases into a VR texture panel while VR is active.");
		EnableCustomMissionCameraPreviewFix = config.Bind("05 VR UI Panel - VR界面面板", "EnableCustomMissionCameraPreviewFix", defaultValue: true, "Enable compatibility for Custom Missions v2 CameraApp preview in VR UI. This lets its RenderTexture camera keep running and renders its RawImage with a standard Unity UI shader.");
		VrUiFollowMode = config.Bind("05 VR UI Panel - VR界面面板", "VrUiFollowMode", SecretFlasherManakaVR.Runtime.VrUiFollowMode.HeadLocked, "Controls where converted UI appears. HeadLocked keeps it in front of the headset.");
		IgnoreHeadRollForVrUi = config.Bind("05 VR UI Panel - VR界面面板", "IgnoreHeadRollForVrUi", defaultValue: true, "When enabled, headset roll does not tilt the converted VR HUD panel.");
		VrUiDistance = config.Bind("05 VR UI Panel - VR界面面板", "VrUiDistance", 1.4f, new ConfigDescription("Distance in Unity world units from the headset/source camera to the converted UI plane.", new AcceptableValueRange<float>(0.25f, 5f)));
		VrUiVerticalOffset = config.Bind("05 VR UI Panel - VR界面面板", "VrUiVerticalOffset", -0.1f, new ConfigDescription("Vertical offset in headset/source-camera local space for converted UI.", new AcceptableValueRange<float>(-2f, 2f)));
		VrUiPanelScale = config.Bind("05 VR UI Panel - VR界面面板", "VrUiPanelScale", 1.05f, new ConfigDescription("Additional multiplier for the captured VR UI panel size.", new AcceptableValueRange<float>(0.25f, 3f)));
		VrUiPanelPixelOffsetY = config.Bind("05 VR UI Panel - VR界面面板", "VrUiPanelPixelOffsetY", -100f, new ConfigDescription("Vertical panel offset in captured UI pixels. Negative values move the HUD downward.", new AcceptableValueRange<float>(-2160f, 2160f)));
		VrUiStatusInfoOffsetX = config.Bind("05 VR UI Panel - VR界面面板", "VrUiStatusInfoOffsetX", -150f, new ConfigDescription("Horizontal pixel offset for InGameCanvas/MiddleLayer/Right/StatusInfo in the captured VR HUD.", new AcceptableValueRange<float>(-4096f, 4096f)));
		VrUiStatusInfoOffsetY = config.Bind("05 VR UI Panel - VR界面面板", "VrUiStatusInfoOffsetY", 0f, new ConfigDescription("Vertical pixel offset for InGameCanvas/MiddleLayer/Right/StatusInfo in the captured VR HUD.", new AcceptableValueRange<float>(-4096f, 4096f)));
		EnableVrFullscreenEffectLayer = config.Bind("05 VR UI Panel - VR界面面板", "EnableVrFullscreenEffectLayer", defaultValue: true, "Render InGameCanvas fullscreen vignette/effect elements into a separate VR overlay texture.");
		VrFullscreenEffectPanelScale = config.Bind("05 VR UI Panel - VR界面面板", "VrFullscreenEffectPanelScale", 1.08f, new ConfigDescription("Additional multiplier for the separated fullscreen effect overlay size.", new AcceptableValueRange<float>(0.25f, 3f)));
		VrFullscreenEffectCurveDegrees = config.Bind("05 VR UI Panel - VR界面面板", "VrFullscreenEffectCurveDegrees", 36f, new ConfigDescription("Horizontal inward curvature, in degrees, for the separated fullscreen effect overlay.", new AcceptableValueRange<float>(0f, 120f)));
		VrFullscreenEffectDepthOffset = config.Bind("05 VR UI Panel - VR界面面板", "VrFullscreenEffectDepthOffset", 0.01f, new ConfigDescription("Local depth offset for the fullscreen effect overlay. Positive values move it slightly toward the headset.", new AcceptableValueRange<float>(-0.25f, 0.25f)));
		VrFullscreenEffectHeartBeatAlphaBoost = config.Bind("05 VR UI Panel - VR界面面板", "VrFullscreenEffectHeartBeatAlphaBoost", 8f, new ConfigDescription("Alpha multiplier applied only to InGameCanvas/MiddleLayer/HeartBeatPanel/Vignette while rendering the separated fullscreen effect overlay.", new AcceptableValueRange<float>(1f, 30f)));
		VrUiFaceRtOffsetX = config.Bind("05 VR UI Panel - VR界面面板", "VrUiFaceRtOffsetX", 0f, new ConfigDescription("Horizontal pixel offset for the HUD face RenderTexture image.", new AcceptableValueRange<float>(-4096f, 4096f)));
		VrUiFaceRtOffsetY = config.Bind("05 VR UI Panel - VR界面面板", "VrUiFaceRtOffsetY", 0f, new ConfigDescription("Vertical pixel offset for the HUD face RenderTexture image.", new AcceptableValueRange<float>(-4096f, 4096f)));
		VrUiFaceRtScale = config.Bind("05 VR UI Panel - VR界面面板", "VrUiFaceRtScale", 1f, new ConfigDescription("Scale multiplier for the HUD face RenderTexture image.", new AcceptableValueRange<float>(0.1f, 5f)));
		VrUiBodyRtOffsetX = config.Bind("05 VR UI Panel - VR界面面板", "VrUiBodyRtOffsetX", 0f, new ConfigDescription("Horizontal pixel offset for the HUD body RenderTexture image.", new AcceptableValueRange<float>(-4096f, 4096f)));
		VrUiBodyRtOffsetY = config.Bind("05 VR UI Panel - VR界面面板", "VrUiBodyRtOffsetY", 0f, new ConfigDescription("Vertical pixel offset for the HUD body RenderTexture image.", new AcceptableValueRange<float>(-4096f, 4096f)));
		VrUiBodyRtScale = config.Bind("05 VR UI Panel - VR界面面板", "VrUiBodyRtScale", 1f, new ConfigDescription("Scale multiplier for the HUD body RenderTexture image.", new AcceptableValueRange<float>(0.1f, 5f)));
		VrUiMaxScanInterval = config.Bind("05 VR UI Panel - VR界面面板", "VrUiMaxScanInterval", 1f, new ConfigDescription("How often the UI bridge scans for new overlay canvases after scene changes or menu changes.", new AcceptableValueRange<float>(0.25f, 10f)));
		VrUiCanvasNameWhitelist = config.Bind("05 VR UI Panel - VR界面面板", "VrUiCanvasNameWhitelist", string.Empty, "Optional comma-separated canvas name keywords. Leave empty for auto mode: capture InGameCanvas when present, otherwise capture title/menu canvases.");
		VrUiCanvasNameBlacklist = config.Bind("05 VR UI Panel - VR界面面板", "VrUiCanvasNameBlacklist", string.Empty, "Optional comma-separated canvas name keywords. Matching canvases are not converted.");
		FixNpcWorldSpaceUi = config.Bind("06 NPC UI - NPC标记界面", "FixNpcWorldSpaceUi", defaultValue: true, "Experimental. While VR is active, reproject NPC head markers with the HMD pose before the HUD is captured.");
		NpcWorldSpaceUiVerticalOffset = config.Bind("06 NPC UI - NPC标记界面", "NpcWorldSpaceUiVerticalOffset", 0.25f, new ConfigDescription("Additional world-space height above the NPC head for the NPC marker VR fix.", new AcceptableValueRange<float>(-1f, 2f)));
		NpcWorldSpaceUiScale = config.Bind("06 NPC UI - NPC标记界面", "NpcWorldSpaceUiScale", 0.0015f, new ConfigDescription("World-space scale for NPC circular/question UI when the VR NPC UI fix is enabled.", new AcceptableValueRange<float>(0.0002f, 0.02f)));
		NpcWorldSpaceUiMinScaleDistance = config.Bind("06 NPC UI - NPC标记界面", "NpcWorldSpaceUiMinScaleDistance", 3f, new ConfigDescription("Closest distance used for NPC world-space UI scale compensation.", new AcceptableValueRange<float>(0.25f, 50f)));
		NpcWorldSpaceUiMaxScaleDistance = config.Bind("06 NPC UI - NPC标记界面", "NpcWorldSpaceUiMaxScaleDistance", 7f, new ConfigDescription("Farthest distance used for NPC world-space UI scale compensation.", new AcceptableValueRange<float>(0.25f, 100f)));
	}

	public static ModConfig Bind(ConfigFile config)
	{
		return new ModConfig(config);
	}
}
