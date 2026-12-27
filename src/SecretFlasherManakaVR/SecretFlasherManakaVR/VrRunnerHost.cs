using System;
using System.Linq;
using System.Reflection;
using Il2CppSystem;
using SecretFlasherManakaVR.InputMapping;
using SecretFlasherManakaVR.OpenVR;
using SecretFlasherManakaVR.Runtime;
using UnityEngine;

namespace SecretFlasherManakaVR;

public sealed class VrRunnerHost : MonoBehaviour
{
	private static readonly string[] RuntimeTypeNames = new string[2] { "SecretFlasherManakaVR.Runtime.VrRuntimeManager", "SecretFlasherManakaVR.VrRuntimeManager" };

	private Plugin? _plugin;

	private ModConfig? _settings;

	private object? _runtime;

	private object? _openVrBridge;

	private IVrRuntimeLogger? _runtimeLogger;

	private MethodInfo? _updateMethod;

	private MethodInfo? _lateUpdateMethod;

	private MethodInfo? _shutdownMethod;

	private bool _startupAttempted;

	private bool _runtimeDisabled;

	private bool _runtimeShutdownAttempted;

	private bool _runtimeShutdownInProgress;

	private bool _missingRuntimeReported;

	private int _lastLateTickFrame = -1;

	private int _lastGameLateUpdateFrame = -1;

	private bool _gameLateUpdateObserved;

	public static VrRunnerHost? Instance { get; private set; }

	public bool IsRuntimeActive
	{
		get
		{
			if (_runtime != null)
			{
				return !_runtimeDisabled;
			}
			return false;
		}
	}

	public ModConfig? Settings => _settings;

	public VrRunnerHost(System.IntPtr pointer)
		: base(pointer)
	{
	}

	public void Initialize(Plugin plugin, ModConfig settings)
	{
		_plugin = plugin;
		_settings = settings;
		_runtimeLogger = new BepInExVrRuntimeLogger(Plugin.Logger);
		Instance = this;
		_runtimeLogger.Info("VrRunnerHost initialized.");
		_runtimeLogger.Info("Initial runtime settings: " + $"EnableVR={settings.EnableVR.Value}, " + $"AutoStartSteamVR={settings.AutoStartSteamVR.Value}, " + $"Quest3Input={settings.EnableQuest3InputMapping.Value}.");
		try
		{
			Quest3InputSystem.Configure(settings);
			_runtimeLogger.Info("Quest 3 input system configured.");
		}
		catch (System.Exception exception)
		{
			_runtimeLogger.Error("Quest 3 input system configuration failed.", exception);
		}
	}

	private void Awake()
	{
		Instance = this;
		UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		_runtimeLogger?.Info("VrRunnerHost Awake completed.");
	}

	private void Start()
	{
		_runtimeLogger?.Info("VrRunnerHost Start: attempting runtime startup.");
		TryStartRuntime();
	}

	private void Update()
	{
		if (!_startupAttempted)
		{
			TryStartRuntime();
		}
		Quest3InputSystem.Tick();
		InvokeLifecycle(_updateMethod, "update");
	}

	private void LateUpdate()
	{
		if (!_gameLateUpdateObserved || Time.frameCount > _lastGameLateUpdateFrame + 1)
		{
			InvokeLateTick("late update fallback");
		}
	}

	public void LateTickFromGameLateUpdate()
	{
		_gameLateUpdateObserved = true;
		_lastGameLateUpdateFrame = Time.frameCount;
		if (!_startupAttempted)
		{
			TryStartRuntime();
		}
		InvokeLateTick("game late update dispatcher");
	}

	private void OnDestroy()
	{
		_runtimeLogger?.Info("VrRunnerHost OnDestroy: shutting down runtime.");
		ShutdownRuntime("VR runner host destroyed.");
		Quest3InputSystem.Shutdown();
		if (Il2CppSystem.Object.ReferenceEquals(Instance, this))
		{
			Instance = null;
		}
	}

	public void DisableRuntime(string reason, System.Exception? exception = null)
	{
		if (exception == null)
		{
			_runtimeLogger?.Warning(reason);
		}
		else
		{
			_runtimeLogger?.Error(reason, exception);
		}
		_runtimeDisabled = true;
		ShutdownRuntime("VR runtime disabled.");
	}

	private void TryStartRuntime()
	{
		_startupAttempted = true;
		if (_runtimeDisabled || _settings == null)
		{
			if (_settings == null)
			{
				_runtimeLogger?.Warning("Runtime startup skipped because settings are not available.");
			}
			return;
		}
		if (!_settings.EnableVR.Value)
		{
			_runtimeLogger?.Info("Runtime startup skipped because EnableVR is false.");
			_runtimeDisabled = true;
			return;
		}
		try
		{
			_runtimeLogger?.Info("Searching for VR runtime type.");
			System.Type type = FindRuntimeType();
			if ((object)type == null)
			{
				if (!_missingRuntimeReported)
				{
					_missingRuntimeReported = true;
					_runtimeLogger?.Error("VR runtime type was not found in loaded assemblies. Expected SecretFlasherManakaVR.Runtime.VrRuntimeManager.");
				}
				return;
			}
			if (_runtimeLogger == null)
			{
				_runtimeLogger = new BepInExVrRuntimeLogger(Plugin.Logger);
			}
			_runtimeLogger.Info($"Found VR runtime type: {type.FullName} in {type.Assembly.GetName().Name}.");
			_runtimeLogger.Info("Creating OpenVR bridge.");
			_openVrBridge = new OpenVRBridge();
			_runtimeLogger.Info("Creating VR runtime instance.");
			_runtime = CreateRuntime(type, _runtimeLogger);
			CacheLifecycleMethods(type);
			LogLifecycleMethods(type);
			InvokeBestInitializeMethod(_runtime);
			_runtimeLogger.Info("VR runtime startup invocation completed.");
		}
		catch (System.Exception exception)
		{
			DisableRuntime("VR runtime initialization failed.", exception);
		}
	}

	private static System.Type? FindRuntimeType()
	{
		Assembly[] assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			string[] runtimeTypeNames = RuntimeTypeNames;
			foreach (string text in runtimeTypeNames)
			{
				System.Type type = assembly.GetType(text, throwOnError: false);
				if ((object)type != null)
				{
					return type;
				}
			}
		}
		return null;
	}

	private static object CreateRuntime(System.Type runtimeType, IVrRuntimeLogger runtimeLogger)
	{
		ConstructorInfo constructor = runtimeType.GetConstructor(new System.Type[1] { typeof(IVrRuntimeLogger) });
		if ((object)constructor != null)
		{
			return constructor.Invoke(new object[1] { runtimeLogger });
		}
		return System.Activator.CreateInstance(runtimeType) ?? throw new System.InvalidOperationException("Could not construct runtime type.");
	}

	private void InvokeBestInitializeMethod(object runtime)
	{
		System.Type type = runtime.GetType();
		foreach (MethodInfo item in from method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(delegate(MethodInfo method)
			{
				switch (method.Name)
				{
				case "Initialize":
				case "StartRuntime":
				case "Load":
					return true;
				default:
					return false;
				}
			})
			orderby method.GetParameters().Length descending
			select method)
		{
			if (TryBuildArguments(item, out object[] arguments))
			{
				_runtimeLogger?.Info($"Invoking runtime initialization method: {type.FullName}.{item.Name}({arguments.Length} args).");
				item.Invoke(runtime, arguments);
				return;
			}
		}
		_runtimeLogger?.Warning("No compatible initialization method was found on " + type.FullName + ".");
	}

	private bool TryBuildArguments(MethodInfo method, out object?[] arguments)
	{
		ParameterInfo[] parameters = method.GetParameters();
		arguments = new object[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			if (!TryResolveParameter(parameters[i].ParameterType, out arguments[i]))
			{
				arguments = System.Array.Empty<object>();
				return false;
			}
		}
		return true;
	}

	private bool TryResolveParameter(System.Type parameterType, out object? value)
	{
		object[] array = new object[6]
		{
			_openVrBridge,
			BuildRuntimeSettings(),
			_runtimeLogger,
			this,
			_plugin,
			_settings
		};
		foreach (object obj in array)
		{
			if (obj != null && parameterType.IsInstanceOfType(obj))
			{
				value = obj;
				return true;
			}
		}
		value = null;
		return false;
	}

	private VrRuntimeSettings BuildRuntimeSettings()
	{
		ModConfig settings = _settings;
		if (settings == null)
		{
			return new VrRuntimeSettings();
		}
		return new VrRuntimeSettings
		{
			EnableVR = settings.EnableVR.Value,
			AutoStartSteamVR = settings.AutoStartSteamVR.Value,
			IPDScale = settings.IPDScale.Value,
			WorldScale = settings.WorldScale.Value,
			CameraHeightOffset = settings.CameraHeightOffset.Value,
			RecenteringKey = settings.RecenteringKey.Value,
			AutoRecenterOnStart = settings.AutoRecenterOnStart.Value,
			SuppressMouseLookInput = settings.SuppressMouseLookInput.Value,
			IgnoreHeadPositionForVrCamera = settings.IgnoreHeadPositionForVrCamera.Value,
			HeadPositionCameraOffsetMinX = settings.HeadPositionCameraOffsetMinX.Value,
			HeadPositionCameraOffsetMaxX = settings.HeadPositionCameraOffsetMaxX.Value,
			HeadPositionCameraOffsetMinY = settings.HeadPositionCameraOffsetMinY.Value,
			HeadPositionCameraOffsetMaxY = settings.HeadPositionCameraOffsetMaxY.Value,
			HeadPositionCameraOffsetMinZ = settings.HeadPositionCameraOffsetMinZ.Value,
			HeadPositionCameraOffsetMaxZ = settings.HeadPositionCameraOffsetMaxZ.Value,
			VrCameraBasePositionSmoothFactor = settings.VrCameraBasePositionSmoothFactor.Value,
			VrCameraBaseRotationSmoothFactor = settings.VrCameraBaseRotationSmoothFactor.Value,
			SourceRotationMode = settings.SourceRotationMode.Value,
			SceneTransitionVrPauseSeconds = settings.SceneTransitionVrPauseSeconds.Value,
			RenderScale = settings.RenderScale.Value,
			EnableVrCameraPostProcessing = settings.EnableVrCameraPostProcessing.Value,
			VrCameraPostProcessingWhitelist = settings.VrCameraPostProcessingWhitelist.Value,
			VrPp2EffectWhitelist = settings.VrPp2EffectWhitelist.Value,
			VrPp2VolumeLayer = settings.VrPp2VolumeLayer.Value,
			UseOpenVRProjection = settings.UseOpenVRProjection.Value,
			OpenVRProjectionMode = settings.OpenVRProjectionMode.Value,
			UseSourceProjectionForCulling = settings.UseSourceProjectionForCulling.Value,
			FlipSubmitV = settings.FlipSubmitV.Value,
			DisableSourceCameraRendering = true,
			DisableMirrorManagersWhileVrActive = settings.DisableMirrorManagersWhileVrActive.Value,
			DisableTargetTextureCameras = settings.DisableTargetTextureCameras.Value,
			PreventReflectionReenableWhileVrActive = settings.PreventReflectionReenableWhileVrActive.Value,
			BlockReflectionCameraRenderWhileVrActive = settings.BlockReflectionCameraRenderWhileVrActive.Value,
			BlockNestedCameraRenderDuringVrRender = settings.BlockNestedCameraRenderDuringVrRender.Value,
			DisableReflectionProbes = settings.DisableReflectionProbes.Value,
			ReflectionCameraNameKeywords = settings.ReflectionCameraNameKeywords.Value,
			EnableVrMirrorRenderer = settings.EnableVrMirrorRenderer.Value,
			VrMirrorUpdateIntervalFrames = settings.VrMirrorUpdateIntervalFrames.Value,
			VrMirrorMaxUpdatesPerFrame = settings.VrMirrorMaxUpdatesPerFrame.Value,
			VrMirrorMaxDistance = settings.VrMirrorMaxDistance.Value,
			EnableVrUiBridge = settings.EnableVrUiBridge.Value,
			ConvertOverlayCanvasToWorldSpace = settings.ConvertOverlayCanvasToWorldSpace.Value,
			EnableCustomMissionCameraPreviewFix = settings.EnableCustomMissionCameraPreviewFix.Value,
			VrUiFollowMode = settings.VrUiFollowMode.Value,
			IgnoreHeadRollForVrUi = settings.IgnoreHeadRollForVrUi.Value,
			VrUiDistance = settings.VrUiDistance.Value,
			VrUiVerticalOffset = settings.VrUiVerticalOffset.Value,
			VrUiPanelScale = settings.VrUiPanelScale.Value,
			VrUiPanelPixelOffsetY = settings.VrUiPanelPixelOffsetY.Value,
			VrUiStatusInfoOffsetX = settings.VrUiStatusInfoOffsetX.Value,
			VrUiStatusInfoOffsetY = settings.VrUiStatusInfoOffsetY.Value,
			EnableVrFullscreenEffectLayer = settings.EnableVrFullscreenEffectLayer.Value,
			VrFullscreenEffectPanelScale = settings.VrFullscreenEffectPanelScale.Value,
			VrFullscreenEffectCurveDegrees = settings.VrFullscreenEffectCurveDegrees.Value,
			VrFullscreenEffectDepthOffset = settings.VrFullscreenEffectDepthOffset.Value,
			VrFullscreenEffectHeartBeatAlphaBoost = settings.VrFullscreenEffectHeartBeatAlphaBoost.Value,
			VrUiFaceRtOffsetX = settings.VrUiFaceRtOffsetX.Value,
			VrUiFaceRtOffsetY = settings.VrUiFaceRtOffsetY.Value,
			VrUiFaceRtScale = settings.VrUiFaceRtScale.Value,
			VrUiBodyRtOffsetX = settings.VrUiBodyRtOffsetX.Value,
			VrUiBodyRtOffsetY = settings.VrUiBodyRtOffsetY.Value,
			VrUiBodyRtScale = settings.VrUiBodyRtScale.Value,
			VrUiMaxScanInterval = settings.VrUiMaxScanInterval.Value,
			VrUiCanvasNameWhitelist = settings.VrUiCanvasNameWhitelist.Value,
			VrUiCanvasNameBlacklist = settings.VrUiCanvasNameBlacklist.Value,
			FixNpcWorldSpaceUi = settings.FixNpcWorldSpaceUi.Value,
			NpcWorldSpaceUiVerticalOffset = settings.NpcWorldSpaceUiVerticalOffset.Value,
			NpcWorldSpaceUiScale = settings.NpcWorldSpaceUiScale.Value,
			NpcWorldSpaceUiMinScaleDistance = settings.NpcWorldSpaceUiMinScaleDistance.Value,
			NpcWorldSpaceUiMaxScaleDistance = settings.NpcWorldSpaceUiMaxScaleDistance.Value
		};
	}

	private void CacheLifecycleMethods(System.Type runtimeType)
	{
		_updateMethod = FindLifecycleMethod(runtimeType, "UpdateRuntime", "OnUpdate", "Tick");
		_lateUpdateMethod = FindLifecycleMethod(runtimeType, "LateUpdateRuntime", "OnLateUpdate", "LateTick");
		_shutdownMethod = FindLifecycleMethod(runtimeType, "Shutdown", "Dispose", "OnShutdown");
	}

	private void LogLifecycleMethods(System.Type runtimeType)
	{
		_runtimeLogger?.Info("Runtime lifecycle methods: update=" + DescribeMethod(runtimeType, _updateMethod) + ", lateUpdate=" + DescribeMethod(runtimeType, _lateUpdateMethod) + ", shutdown=" + DescribeMethod(runtimeType, _shutdownMethod) + ".");
	}

	private static string DescribeMethod(System.Type runtimeType, MethodInfo? method)
	{
		if ((object)method != null)
		{
			return runtimeType.Name + "." + method.Name;
		}
		return "not found";
	}

	private static MethodInfo? FindLifecycleMethod(System.Type runtimeType, params string[] names)
	{
		System.Type runtimeType2 = runtimeType;
		return names.Select((string name) => runtimeType2.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, System.Type.EmptyTypes, null)).FirstOrDefault((MethodInfo method) => (object)method != null);
	}

	private void InvokeLifecycle(MethodInfo? method, string phase)
	{
		if (_runtime == null || _runtimeDisabled || (object)method == null)
		{
			return;
		}
		try
		{
			method.Invoke(_runtime, null);
		}
		catch (System.Exception exception)
		{
			DisableRuntime("VR runtime lifecycle failed during " + phase + ".", exception);
		}
	}

	private void ShutdownRuntime(string reason)
	{
		if (_runtimeShutdownInProgress)
		{
			return;
		}
		if (_runtime == null && _openVrBridge == null)
		{
			ClearRuntimeReferences();
			return;
		}
		if (_runtimeShutdownAttempted)
		{
			ClearRuntimeReferences();
			return;
		}
		_runtimeShutdownAttempted = true;
		_runtimeShutdownInProgress = true;
		try
		{
			_runtimeLogger?.Info("Shutting down VR runtime. Reason: " + reason);
			object openVrBridge = _openVrBridge;
			InvokeShutdown(_runtime, _shutdownMethod, reason, "runtime");
			InvokeShutdown(openVrBridge, (openVrBridge == null) ? null : FindLifecycleMethod(openVrBridge.GetType(), "Shutdown", "Dispose", "Stop"), reason, "OpenVR bridge");
		}
		finally
		{
			_runtimeShutdownInProgress = false;
			_runtimeLogger?.Info("Clearing VR runtime references.");
			ClearRuntimeReferences();
		}
	}

	private void InvokeShutdown(object? target, MethodInfo? shutdownMethod, string reason, string targetName)
	{
		if (target == null || (object)shutdownMethod == null)
		{
			return;
		}
		try
		{
			shutdownMethod.Invoke(target, null);
			_runtimeLogger?.Info(targetName + " shutdown completed. Reason: " + reason);
		}
		catch (System.Exception exception)
		{
			_runtimeLogger?.Error(targetName + " shutdown failed. Reason: " + reason, exception);
		}
	}

	private void ClearRuntimeReferences()
	{
		_runtime = null;
		_openVrBridge = null;
		_updateMethod = null;
		_lateUpdateMethod = null;
		_shutdownMethod = null;
	}

	private void InvokeLateTick(string phase)
	{
		int frameCount = Time.frameCount;
		if (_lastLateTickFrame != frameCount)
		{
			_lastLateTickFrame = frameCount;
			InvokeLifecycle(_lateUpdateMethod, phase);
		}
	}
}
