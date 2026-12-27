using System;
using System.Collections.Generic;
using AkilliMum.Standard.Mirror;
using SecretFlasherManakaVR.OpenVR;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecretFlasherManakaVR.Runtime;

public sealed class VrRuntimeManager
{
	private readonly struct DisabledCameraState
	{
		public Camera Camera { get; }

		public bool WasEnabled { get; }

		public DisabledCameraState(Camera camera, bool wasEnabled)
		{
			Camera = camera;
			WasEnabled = wasEnabled;
		}
	}

	private readonly struct DisabledBehaviourState
	{
		public Behaviour Behaviour { get; }

		public bool WasEnabled { get; }

		public DisabledBehaviourState(Behaviour behaviour, bool wasEnabled)
		{
			Behaviour = behaviour;
			WasEnabled = wasEnabled;
		}
	}

	private readonly struct DisabledProbeState
	{
		public ReflectionProbe Probe { get; }

		public bool WasEnabled { get; }

		public DisabledProbeState(ReflectionProbe probe, bool wasEnabled)
		{
			Probe = probe;
			WasEnabled = wasEnabled;
		}
	}

	private const float DefaultIpdMeters = 0.064f;

	private const float OpenVRRetrySeconds = 5f;

	private const float SourceBaseSmoothingSnapDistance = 2f;

	private const float SourceBaseSmoothingSnapAngleDegrees = 45f;

	private VrRuntimeSettings settings;

	private IOpenVRBridge bridge;

	private VrCameraRig rig;

	private VrUiBridge uiBridge;

	private EyeMaskFinalComposite eyeMaskFinalComposite;

	private EyeMaskWeatherFogSuppressor eyeMaskWeatherFogSuppressor;

	private NpcWorldSpaceUiFixer npcWorldSpaceUiFixer;

	private PlayerSkinningPreRenderRefresher playerSkinningPreRenderRefresher;

	private VrCameraPostProcessingSynchronizer cameraPostProcessingSynchronizer;

	private VrMirrorRenderer mirrorRenderer;

	private Camera sourceCamera;

	private readonly IVrRuntimeLogger logger;

	private RuntimePose lastPose;

	private Quaternion recenterYaw = Quaternion.identity;

	private Vector3 recenterPosition = Vector3.zero;

	private Quaternion recenterSourceYaw = Quaternion.identity;

	private bool recenterSet;

	private bool recenterPending;

	private bool initialized;

	private bool vrReady;

	private float nextOpenVRRetryTime;

	private float nextCameraSearchTime;

	private int renderWidth;

	private int renderHeight;

	private int lastSceneHandle = -1;

	private float sceneTransitionPauseUntil;

	private bool cameraPostProcessingSyncPending;

	private Vector3 smoothedSourceBasePosition;

	private Quaternion smoothedSourceBaseRotation = Quaternion.identity;

	private bool hasSmoothedSourceBasePose;

	private DisabledCameraState? disabledSourceCamera;

	private readonly List<DisabledProbeState> persistentlyDisabledReflectionProbes = new List<DisabledProbeState>();

	private readonly List<DisabledBehaviourState> persistentlyDisabledMirrorManagers = new List<DisabledBehaviourState>();

	private bool reflectionProbesDisabledForScene;

	public bool IsInitialized => initialized;

	public bool IsVrReady => vrReady;

	public Camera SourceCamera => sourceCamera;

	public RenderTexture LeftEyeTexture
	{
		get
		{
			if (rig != null)
			{
				return rig.LeftTexture;
			}
			return null;
		}
	}

	public RenderTexture RightEyeTexture
	{
		get
		{
			if (rig != null)
			{
				return rig.RightTexture;
			}
			return null;
		}
	}

	public VrRuntimeManager()
		: this(NullVrRuntimeLogger.Instance)
	{
	}

	public VrRuntimeManager(IVrRuntimeLogger logger)
	{
		this.logger = logger ?? NullVrRuntimeLogger.Instance;
		settings = new VrRuntimeSettings();
		lastPose = RuntimePose.Identity;
	}

	public void Initialize(IOpenVRBridge openVrBridge, VrRuntimeSettings runtimeSettings)
	{
		logger.Info("VrRuntimeManager.Initialize started.");
		Shutdown();
		settings = ((runtimeSettings == null) ? new VrRuntimeSettings() : runtimeSettings.Clone());
		settings.Sanitize();
		initialized = true;
		vrReady = false;
		logger.Info("Runtime settings sanitized. " + $"EnableVR={settings.EnableVR}, " + $"AutoStartSteamVR={settings.AutoStartSteamVR}, " + $"RenderScale={settings.RenderScale}, " + $"EnableVrUiBridge={settings.EnableVrUiBridge}.");
		if (!settings.EnableVR)
		{
			logger.Info("VrRuntimeManager.Initialize stopped because EnableVR is false.");
			return;
		}
		if (openVrBridge == null)
		{
			logger.Warning("VrRuntimeManager.Initialize stopped because OpenVR bridge is null.");
			return;
		}
		bridge = openVrBridge;
		TryInitializeOpenVR(firstAttempt: true);
	}

	public void Tick()
	{
		if (!vrReady)
		{
			if (initialized && settings.EnableVR && bridge != null && Time.unscaledTime >= nextOpenVRRetryTime)
			{
				TryInitializeOpenVR(firstAttempt: false);
			}
			return;
		}
		HandleSceneChange();
		DisableReflectionProbesForCurrentScene();
		if (settings.RecenteringKey != 0 && Input.GetKeyDown(settings.RecenteringKey))
		{
			Recenter();
		}
		if (VrRuntimeState.ConsumeRecenterRequest())
		{
			Recenter();
		}
	}

	public void LateTick()
	{
		if (!vrReady || bridge == null || !bridge.IsInitialized)
		{
			return;
		}
		HandleSceneChange();
		if (IsInSceneTransitionPause())
		{
			DisableReflectionProbesForCurrentScene();
			return;
		}
		if (!FindSourceCamera(force: false))
		{
			VrRuntimeState.SetSourceCamera(null);
			return;
		}
		VrRuntimeState.SetSourceCamera(sourceCamera);
		ApplySourceCameraRenderSuppression();
		RefreshRenderTargetSize(force: false);
		bridge.BeginFrame();
		TryGetHmdPose(out lastPose);
		if (!lastPose.IsValid)
		{
			lastPose = RuntimePose.Identity;
		}
		if (recenterPending)
		{
			ApplyRecenter(lastPose);
			recenterPending = false;
		}
		else if (settings.AutoRecenterOnStart && !recenterSet)
		{
			ApplyRecenter(lastPose);
		}
		rig.EnsureCreated();
		rig.EnsureRenderTextures(renderWidth, renderHeight, settings.AntiAliasing);
		DisableReflectionProbesForCurrentScene();
		rig.CopyFromSource(sourceCamera);
		ApplyPoseToRig();
		if (playerSkinningPreRenderRefresher != null)
		{
			playerSkinningPreRenderRefresher.RefreshBeforeManualRender();
		}
		SyncCameraPostProcessingIfNeeded();
		PlayerHeadPoseController.Apply();
		ApplyProjectionOrCameraFallback();
		if (npcWorldSpaceUiFixer != null)
		{
			npcWorldSpaceUiFixer.Tick(settings, sourceCamera, rig.HeadPosition, rig.HeadRotation);
		}
		int num = (settings.FixNpcWorldSpaceUi ? 1073741824 : 0);
		if (uiBridge != null)
		{
			uiBridge.Tick(settings, sourceCamera, rig.HeadPosition, rig.HeadRotation);
			num |= uiBridge.ConvertedLayerMask;
		}
		if (eyeMaskWeatherFogSuppressor != null)
		{
			eyeMaskWeatherFogSuppressor.Tick();
		}
		if (mirrorRenderer != null)
		{
			mirrorRenderer.Tick(settings, rig.LeftEyeCamera, rig.HeadPosition, RuntimeEye.Left);
		}
		rig.RenderLeftEye(num);
		if (mirrorRenderer != null)
		{
			mirrorRenderer.Tick(settings, rig.RightEyeCamera, rig.HeadPosition, RuntimeEye.Right);
		}
		rig.RenderRightEye(num);
		if (eyeMaskFinalComposite != null && uiBridge != null)
		{
			eyeMaskFinalComposite.Apply(rig.LeftTexture, rig.RightTexture, uiBridge.EyeMaskOverlayTexture);
		}
		SubmitEye(RuntimeEye.Left, rig.LeftSubmitTexturePtr, rig.LeftSubmitTextureType, out string error);
		SubmitEye(RuntimeEye.Right, rig.RightSubmitTexturePtr, rig.RightSubmitTextureType, out error);
		bridge.PostPresentHandoff();
	}

	private void HandleSceneChange()
	{
		int handle = SceneManager.GetActiveScene().handle;
		if (handle != lastSceneHandle)
		{
			RestorePersistentReflectionProbes();
			RestorePersistentMirrorManagers();
			RestoreSourceCameraRendering();
			reflectionProbesDisabledForScene = false;
			if (uiBridge != null)
			{
				uiBridge.OnSceneChanged(settings);
			}
			if (mirrorRenderer != null)
			{
				mirrorRenderer.OnSceneChanged();
			}
			ResetSourceBaseSmoothing();
			if (npcWorldSpaceUiFixer != null)
			{
				npcWorldSpaceUiFixer.Shutdown();
			}
			if (playerSkinningPreRenderRefresher != null)
			{
				playerSkinningPreRenderRefresher.Reset();
			}
			lastSceneHandle = handle;
			sourceCamera = null;
			nextCameraSearchTime = 0f;
			cameraPostProcessingSyncPending = true;
			if (cameraPostProcessingSynchronizer != null)
			{
				cameraPostProcessingSynchronizer.Clear();
			}
			DisableMirrorManagersForCurrentScene();
			sceneTransitionPauseUntil = ((settings.SceneTransitionVrPauseSeconds <= 0f) ? 0f : (Time.unscaledTime + settings.SceneTransitionVrPauseSeconds));
		}
	}

	private bool IsInSceneTransitionPause()
	{
		if (sceneTransitionPauseUntil > 0f)
		{
			return Time.unscaledTime < sceneTransitionPauseUntil;
		}
		return false;
	}

	private void DisableReflectionProbesForCurrentScene()
	{
		if (settings.DisableReflectionProbes && !reflectionProbesDisabledForScene)
		{
			DisableReflectionProbesEarly();
			reflectionProbesDisabledForScene = true;
		}
	}

	public void Shutdown()
	{
		logger.Info("VrRuntimeManager.Shutdown started.");
		RestorePersistentReflectionProbes();
		RestorePersistentMirrorManagers();
		RestoreSourceCameraRendering();
		if (uiBridge != null)
		{
			uiBridge.Shutdown();
			uiBridge = null;
		}
		if (eyeMaskFinalComposite != null)
		{
			eyeMaskFinalComposite.Shutdown();
			eyeMaskFinalComposite = null;
		}
		if (eyeMaskWeatherFogSuppressor != null)
		{
			eyeMaskWeatherFogSuppressor.Shutdown();
			eyeMaskWeatherFogSuppressor = null;
		}
		if (npcWorldSpaceUiFixer != null)
		{
			npcWorldSpaceUiFixer.Shutdown();
			npcWorldSpaceUiFixer = null;
		}
		if (playerSkinningPreRenderRefresher != null)
		{
			playerSkinningPreRenderRefresher.Reset();
			playerSkinningPreRenderRefresher = null;
		}
		if (cameraPostProcessingSynchronizer != null)
		{
			cameraPostProcessingSynchronizer.Clear();
			cameraPostProcessingSynchronizer = null;
		}
		if (mirrorRenderer != null)
		{
			mirrorRenderer.Shutdown();
			mirrorRenderer = null;
		}
		if (rig != null)
		{
			rig.Shutdown();
			rig = null;
		}
		if (bridge != null)
		{
			bridge.Shutdown();
			bridge = null;
		}
		sourceCamera = null;
		initialized = false;
		vrReady = false;
		VrRuntimeState.IsVrReady = false;
		VrRuntimeState.SetSourceCamera(null);
		VrRuntimeState.ClearHeadPose();
		recenterYaw = Quaternion.identity;
		recenterPosition = Vector3.zero;
		recenterSourceYaw = Quaternion.identity;
		recenterSet = false;
		recenterPending = false;
		renderWidth = 0;
		renderHeight = 0;
		nextCameraSearchTime = 0f;
		nextOpenVRRetryTime = 0f;
		sceneTransitionPauseUntil = 0f;
		cameraPostProcessingSyncPending = false;
		ResetSourceBaseSmoothing();
		reflectionProbesDisabledForScene = false;
		logger.Info("VrRuntimeManager.Shutdown completed.");
	}

	private bool TryInitializeOpenVR(bool firstAttempt)
	{
		if (bridge == null)
		{
			if (firstAttempt)
			{
				logger.Warning("OpenVR initialization skipped because bridge is null.");
			}
			return false;
		}
		if (firstAttempt)
		{
			logger.Info($"Initializing OpenVR. AutoStartSteamVR={settings.AutoStartSteamVR}.");
		}
		OpenVRInitResult openVRInitResult = bridge.Initialize(settings.AutoStartSteamVR);
		if (!openVRInitResult.IsSuccess)
		{
			vrReady = false;
			nextOpenVRRetryTime = Time.unscaledTime + 5f;
			if (firstAttempt)
			{
				logger.Warning("OpenVR initialization failed: " + openVRInitResult.Error);
			}
			return false;
		}
		if (rig == null)
		{
			rig = new VrCameraRig(logger);
			logger.Info("VR camera rig component created.");
		}
		if (uiBridge == null)
		{
			uiBridge = new VrUiBridge(logger);
			logger.Info("VR UI bridge component created.");
		}
		if (eyeMaskFinalComposite == null)
		{
			eyeMaskFinalComposite = new EyeMaskFinalComposite();
			logger.Info("Eye mask final composite component created.");
		}
		if (eyeMaskWeatherFogSuppressor == null)
		{
			eyeMaskWeatherFogSuppressor = new EyeMaskWeatherFogSuppressor();
			logger.Info("Eye mask weather fog suppressor component created.");
		}
		if (npcWorldSpaceUiFixer == null)
		{
			npcWorldSpaceUiFixer = new NpcWorldSpaceUiFixer(logger);
			logger.Info("NPC world-space UI fixer component created.");
		}
		if (playerSkinningPreRenderRefresher == null)
		{
			playerSkinningPreRenderRefresher = new PlayerSkinningPreRenderRefresher();
			logger.Info("Player skinning pre-render refresher component created.");
		}
		if (cameraPostProcessingSynchronizer == null)
		{
			cameraPostProcessingSynchronizer = new VrCameraPostProcessingSynchronizer();
			logger.Info("VR camera post-processing synchronizer component created.");
		}
		if (mirrorRenderer == null)
		{
			mirrorRenderer = new VrMirrorRenderer(logger);
			logger.Info("VR mirror renderer component created.");
		}
		vrReady = true;
		VrRuntimeState.IsVrReady = true;
		nextOpenVRRetryTime = 0f;
		lastSceneHandle = SceneManager.GetActiveScene().handle;
		reflectionProbesDisabledForScene = false;
		RefreshRenderTargetSize(force: true);
		FindSourceCamera(force: true);
		logger.Info("OpenVR initialization succeeded. " + $"RecommendedRenderTarget={openVRInitResult.RecommendedWidth}x{openVRInitResult.RecommendedHeight}, " + $"ActualRenderTarget={renderWidth}x{renderHeight}, " + "SourceCamera=" + ((sourceCamera == null) ? "not found" : sourceCamera.name) + ".");
		cameraPostProcessingSyncPending = true;
		DisableMirrorManagersForCurrentScene();
		return true;
	}

	public void Recenter()
	{
		recenterPending = true;
	}

	private void ApplyRecenter(RuntimePose pose)
	{
		recenterYaw = Quaternion.Inverse(Quaternion.Euler(0f, pose.Rotation.eulerAngles.y, 0f));
		recenterPosition = pose.Position * settings.WorldScale;
		recenterSourceYaw = ((sourceCamera == null) ? Quaternion.identity : ExtractYaw(sourceCamera.transform.rotation));
		recenterSet = true;
		VrRuntimeState.MarkRecentered();
	}

	private bool FindSourceCamera(bool force)
	{
		if (!force && sourceCamera != null && IsUsableSourceCamera(sourceCamera))
		{
			return true;
		}
		if (!force && Time.unscaledTime < nextCameraSearchTime)
		{
			return sourceCamera != null;
		}
		nextCameraSearchTime = Time.unscaledTime + settings.MissingCameraRetrySeconds;
		Camera camera = Camera.main;
		if (!IsUsableSourceCamera(camera))
		{
			camera = FindBestEnabledCamera();
		}
		if (camera == null)
		{
			sourceCamera = null;
			VrRuntimeState.SetSourceCamera(null);
			return false;
		}
		if (sourceCamera != camera)
		{
			RestoreSourceCameraRendering();
			sourceCamera = camera;
			cameraPostProcessingSyncPending = true;
			ResetSourceBaseSmoothing();
		}
		return true;
	}

	private void SyncCameraPostProcessingIfNeeded()
	{
		if (cameraPostProcessingSyncPending)
		{
			cameraPostProcessingSyncPending = false;
			if (cameraPostProcessingSynchronizer != null && rig != null)
			{
				cameraPostProcessingSynchronizer.Sync(sourceCamera, rig.LeftEyeCamera, rig.RightEyeCamera, settings);
			}
		}
	}

	private Camera FindBestEnabledCamera()
	{
		Camera[] array = UnityEngine.Object.FindObjectsOfType<Camera>();
		Camera result = null;
		float num = float.MinValue;
		foreach (Camera camera in array)
		{
			if (IsUsableSourceCamera(camera))
			{
				float num2 = camera.depth;
				if (camera.targetTexture == null)
				{
					num2 += 1000f;
				}
				if (camera.tag == "MainCamera")
				{
					num2 += 500f;
				}
				if (camera.pixelWidth > 1 && camera.pixelHeight > 1)
				{
					num2 += 100f;
				}
				if (num2 > num)
				{
					num = num2;
					result = camera;
				}
			}
		}
		return result;
	}

	private bool IsUsableSourceCamera(Camera camera)
	{
		if (camera == null)
		{
			return false;
		}
		if (rig != null && rig.IsOurCamera(camera))
		{
			return false;
		}
		GameObject gameObject = camera.gameObject;
		bool flag = settings.DisableSourceCameraRendering && sourceCamera == camera && disabledSourceCamera.HasValue && disabledSourceCamera.Value.Camera == camera;
		if ((camera.enabled || flag) && gameObject != null)
		{
			return gameObject.activeInHierarchy;
		}
		return false;
	}

	private void ApplySourceCameraRenderSuppression()
	{
		if (!settings.DisableSourceCameraRendering)
		{
			RestoreSourceCameraRendering();
		}
		else if (!(sourceCamera == null) && (rig == null || !rig.IsOurCamera(sourceCamera)) && (!disabledSourceCamera.HasValue || !(disabledSourceCamera.Value.Camera == sourceCamera)))
		{
			RestoreSourceCameraRendering();
			disabledSourceCamera = new DisabledCameraState(sourceCamera, sourceCamera.enabled);
			if (sourceCamera.enabled)
			{
				sourceCamera.enabled = false;
			}
		}
	}

	private void RestoreSourceCameraRendering()
	{
		if (disabledSourceCamera.HasValue)
		{
			DisabledCameraState value = disabledSourceCamera.Value;
			disabledSourceCamera = null;
			if (value.Camera != null)
			{
				value.Camera.enabled = value.WasEnabled;
			}
		}
	}

	private void DisableReflectionProbesEarly()
	{
		ReflectionProbe[] array = UnityEngine.Object.FindObjectsOfType<ReflectionProbe>();
		foreach (ReflectionProbe probe in array)
		{
			if (IsReflectionProbeCandidate(probe))
			{
				PersistentlyDisableReflectionProbe(probe);
			}
		}
	}

	private bool IsReflectionProbeCandidate(ReflectionProbe probe)
	{
		if (probe != null && probe.enabled && probe.gameObject != null)
		{
			return probe.gameObject.activeInHierarchy;
		}
		return false;
	}

	private void PersistentlyDisableReflectionProbe(ReflectionProbe probe)
	{
		if (probe == null)
		{
			return;
		}
		if (IsPersistentlyDisabled(probe))
		{
			if (probe.enabled)
			{
				probe.enabled = false;
			}
		}
		else
		{
			persistentlyDisabledReflectionProbes.Add(new DisabledProbeState(probe, probe.enabled));
			probe.enabled = false;
		}
	}

	private bool IsPersistentlyDisabled(ReflectionProbe probe)
	{
		for (int i = 0; i < persistentlyDisabledReflectionProbes.Count; i++)
		{
			if (persistentlyDisabledReflectionProbes[i].Probe == probe)
			{
				return true;
			}
		}
		return false;
	}

	private void RestorePersistentReflectionProbes()
	{
		for (int i = 0; i < persistentlyDisabledReflectionProbes.Count; i++)
		{
			DisabledProbeState disabledProbeState = persistentlyDisabledReflectionProbes[i];
			if (disabledProbeState.Probe != null)
			{
				disabledProbeState.Probe.enabled = disabledProbeState.WasEnabled;
			}
		}
		persistentlyDisabledReflectionProbes.Clear();
	}

	private void DisableMirrorManagersForCurrentScene()
	{
		if (!settings.DisableMirrorManagersWhileVrActive)
		{
			return;
		}
		MirrorManager[] array = UnityEngine.Object.FindObjectsOfType<MirrorManager>();
		foreach (MirrorManager manager in array)
		{
			if (IsMirrorManagerCandidate(manager))
			{
				PersistentlyDisableMirrorManager(manager);
			}
		}
	}

	private bool IsMirrorManagerCandidate(MirrorManager manager)
	{
		try
		{
			return manager != null && manager.enabled && manager.gameObject != null && manager.gameObject.activeInHierarchy;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void PersistentlyDisableMirrorManager(MirrorManager manager)
	{
		if (manager == null)
		{
			return;
		}
		if (IsPersistentlyDisabled(manager))
		{
			if (manager.enabled)
			{
				manager.enabled = false;
			}
		}
		else
		{
			persistentlyDisabledMirrorManagers.Add(new DisabledBehaviourState(manager, manager.enabled));
			manager.enabled = false;
		}
	}

	private bool IsPersistentlyDisabled(Behaviour behaviour)
	{
		for (int i = 0; i < persistentlyDisabledMirrorManagers.Count; i++)
		{
			if (persistentlyDisabledMirrorManagers[i].Behaviour == behaviour)
			{
				return true;
			}
		}
		return false;
	}

	private void RestorePersistentMirrorManagers()
	{
		VrRuntimeState.BeginSuppressedObjectRestore();
		try
		{
			for (int i = 0; i < persistentlyDisabledMirrorManagers.Count; i++)
			{
				DisabledBehaviourState disabledBehaviourState = persistentlyDisabledMirrorManagers[i];
				if (disabledBehaviourState.Behaviour != null)
				{
					disabledBehaviourState.Behaviour.enabled = disabledBehaviourState.WasEnabled;
				}
			}
		}
		finally
		{
			VrRuntimeState.EndSuppressedObjectRestore();
		}
		persistentlyDisabledMirrorManagers.Clear();
	}

	private void RefreshRenderTargetSize(bool force)
	{
		if (force || renderWidth <= 0 || renderHeight <= 0)
		{
			if (bridge != null && bridge.TryGetRecommendedRenderTargetSize(out uint width, out uint height, out string _))
			{
				int num = (int)width;
				int num2 = (int)height;
				renderWidth = Mathf.RoundToInt((float)num * settings.RenderScale);
				renderHeight = Mathf.RoundToInt((float)num2 * settings.RenderScale);
			}
			else
			{
				renderWidth = Mathf.RoundToInt((float)settings.FallbackRenderWidth * settings.RenderScale);
				renderHeight = Mathf.RoundToInt((float)settings.FallbackRenderHeight * settings.RenderScale);
			}
			renderWidth = Mathf.Clamp(renderWidth, 256, 8192);
			renderHeight = Mathf.Clamp(renderHeight, 256, 8192);
		}
	}

	private void ApplyPoseToRig()
	{
		RuntimePose runtimePose = lastPose;
		Vector3 vector = runtimePose.Position * settings.WorldScale;
		Quaternion quaternion = runtimePose.Rotation;
		if (recenterSet)
		{
			vector = recenterYaw * (vector - recenterPosition);
			quaternion = recenterYaw * quaternion;
		}
		if (settings.IgnoreHeadPositionForVrCamera)
		{
			vector = new Vector3(Mathf.Clamp(vector.x, settings.HeadPositionCameraOffsetMinX, settings.HeadPositionCameraOffsetMaxX), Mathf.Clamp(vector.y, settings.HeadPositionCameraOffsetMinY, settings.HeadPositionCameraOffsetMaxY), Mathf.Clamp(vector.z, settings.HeadPositionCameraOffsetMinZ, settings.HeadPositionCameraOffsetMaxZ));
		}
		Vector3 basePosition = sourceCamera.transform.position + sourceCamera.transform.up * settings.CameraHeightOffset;
		Quaternion baseRotation = GetSourceBaseRotation();
		ApplySourceBaseSmoothing(ref basePosition, ref baseRotation);
		VrRuntimeState.SetTrackingToWorldTransform(basePosition, baseRotation, recenterPosition, recenterYaw, settings.WorldScale, recenterSet);
		Vector3 vector2 = basePosition + baseRotation * vector;
		Quaternion quaternion2 = baseRotation * quaternion;
		float ipdMeters = ((bridge == null) ? 0.064f : GetIpdMeters(0.064f));
		rig.ApplyPose(vector2, quaternion2, ipdMeters, settings.IPDScale, settings.WorldScale);
		VrRuntimeState.SetHeadPose(vector2, quaternion2, quaternion);
	}

	private Quaternion GetSourceBaseRotation()
	{
		if (sourceCamera == null)
		{
			return Quaternion.identity;
		}
		return settings.SourceRotationMode switch
		{
			VrSourceRotationMode.FullSourceCamera => sourceCamera.transform.rotation, 
			VrSourceRotationMode.RecenterYaw => recenterSourceYaw, 
			VrSourceRotationMode.HmdOnly => Quaternion.identity, 
			_ => ExtractYaw(sourceCamera.transform.rotation), 
		};
	}

	private static Quaternion ExtractYaw(Quaternion rotation)
	{
		return Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
	}

	private void ApplySourceBaseSmoothing(ref Vector3 basePosition, ref Quaternion baseRotation)
	{
		float vrCameraBasePositionSmoothFactor = settings.VrCameraBasePositionSmoothFactor;
		float vrCameraBaseRotationSmoothFactor = settings.VrCameraBaseRotationSmoothFactor;
		if (vrCameraBasePositionSmoothFactor <= 0f && vrCameraBaseRotationSmoothFactor <= 0f)
		{
			ResetSourceBaseSmoothing();
			return;
		}
		if (!hasSmoothedSourceBasePose || Vector3.Distance(smoothedSourceBasePosition, basePosition) > 2f || Quaternion.Angle(smoothedSourceBaseRotation, baseRotation) > 45f)
		{
			smoothedSourceBasePosition = basePosition;
			smoothedSourceBaseRotation = baseRotation;
			hasSmoothedSourceBasePose = true;
			return;
		}
		if (vrCameraBasePositionSmoothFactor > 0f)
		{
			smoothedSourceBasePosition = Vector3.Lerp(smoothedSourceBasePosition, basePosition, SmoothingStep(vrCameraBasePositionSmoothFactor));
			basePosition = smoothedSourceBasePosition;
		}
		else
		{
			smoothedSourceBasePosition = basePosition;
		}
		if (vrCameraBaseRotationSmoothFactor > 0f)
		{
			smoothedSourceBaseRotation = Quaternion.Slerp(smoothedSourceBaseRotation, baseRotation, SmoothingStep(vrCameraBaseRotationSmoothFactor));
			baseRotation = smoothedSourceBaseRotation;
		}
		else
		{
			smoothedSourceBaseRotation = baseRotation;
		}
	}

	private static float SmoothingStep(float speed)
	{
		return Mathf.Clamp01(1f - Mathf.Exp((0f - speed) * Time.unscaledDeltaTime));
	}

	private void ResetSourceBaseSmoothing()
	{
		smoothedSourceBasePosition = Vector3.zero;
		smoothedSourceBaseRotation = Quaternion.identity;
		hasSmoothedSourceBasePose = false;
	}

	private void ApplyProjectionOrCameraFallback()
	{
		if (!settings.UseOpenVRProjection || settings.OpenVRProjectionMode == OpenVRProjectionMode.SourceCamera)
		{
			if (rig.LeftEyeCamera != null)
			{
				rig.LeftEyeCamera.ResetProjectionMatrix();
			}
			if (rig.RightEyeCamera != null)
			{
				rig.RightEyeCamera.ResetProjectionMatrix();
			}
			rig.ResetCullingMatrices();
			return;
		}
		if (bridge != null && bridge.TryGetEyeProjection(OpenVREye.Left, sourceCamera.nearClipPlane, sourceCamera.farClipPlane, settings.OpenVRProjectionMode, out Matrix4x4 projection, out string error))
		{
			rig.ApplyProjection(RuntimeEye.Left, projection);
		}
		else if (rig.LeftEyeCamera != null)
		{
			rig.LeftEyeCamera.ResetProjectionMatrix();
		}
		if (bridge != null && bridge.TryGetEyeProjection(OpenVREye.Right, sourceCamera.nearClipPlane, sourceCamera.farClipPlane, settings.OpenVRProjectionMode, out projection, out error))
		{
			rig.ApplyProjection(RuntimeEye.Right, projection);
		}
		else if (rig.RightEyeCamera != null)
		{
			rig.RightEyeCamera.ResetProjectionMatrix();
		}
		if (settings.UseSourceProjectionForCulling)
		{
			rig.ApplyCullingFromSourceProjection(sourceCamera);
		}
		else
		{
			rig.ResetCullingMatrices();
		}
	}

	private bool TryGetHmdPose(out RuntimePose pose)
	{
		pose = RuntimePose.Identity;
		if (bridge == null || !bridge.TryGetHmdPose(out OpenVRPose pose2, out string _))
		{
			return false;
		}
		pose = new RuntimePose
		{
			Position = pose2.Position,
			Rotation = pose2.Rotation,
			IsValid = pose2.IsValid
		};
		return pose.IsValid;
	}

	private float GetIpdMeters(float fallback)
	{
		if (bridge == null || !bridge.TryGetEyeToHeadTransform(OpenVREye.Left, out Vector3 position, out Quaternion rotation, out Matrix4x4 matrix, out string error) || !bridge.TryGetEyeToHeadTransform(OpenVREye.Right, out Vector3 position2, out rotation, out matrix, out error))
		{
			return fallback;
		}
		return Mathf.Abs(position2.x - position.x);
	}

	private bool SubmitEye(RuntimeEye eye, IntPtr nativeTexturePtr, OpenVRTextureSubmitType submitType, out string error)
	{
		error = string.Empty;
		if (bridge == null || nativeTexturePtr == IntPtr.Zero)
		{
			error = "Bridge or native texture pointer is null.";
			return false;
		}
		return bridge.Submit((eye == RuntimeEye.Right) ? OpenVREye.Right : OpenVREye.Left, nativeTexturePtr, submitType, QualitySettings.activeColorSpace == ColorSpace.Linear, settings.FlipSubmitV, out error);
	}
}
