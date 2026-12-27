using System;
using BepInEx;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace SecretFlasherManakaVR;

[BepInPlugin("com.codex.secretflashermanaka.vr", "SecretFlasherManaka VR", "0.1.0")]
public sealed class Plugin : BasePlugin
{
	public const string PluginGuid = "com.codex.secretflashermanaka.vr";

	public const string PluginName = "SecretFlasherManaka VR";

	public const string PluginVersion = "0.1.0";

	private Harmony? _harmony;

	private GameObject? _runnerObject;

	internal static ManualLogSource Logger { get; private set; }

	internal static ModConfig Settings { get; private set; }

	public override void Load()
	{
		Logger = base.Log;
		ManualLogSource logger = Logger;
		BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(10, 2, out var isEnabled);
		if (isEnabled)
		{
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted("SecretFlasherManaka VR");
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" ");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted("0.1.0");
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" loading.");
		}
		logger.LogInfo(bepInExInfoLogInterpolatedStringHandler);
		try
		{
			Logger.LogInfo("Binding configuration.");
			Settings = ModConfig.Bind(base.Config);
			Logger.LogInfo("Configuration loaded. " + $"EnableVR={Settings.EnableVR.Value}, " + $"AutoStartSteamVR={Settings.AutoStartSteamVR.Value}, " + $"Quest3Input={Settings.EnableQuest3InputMapping.Value}, " + $"RenderScale={Settings.RenderScale.Value}.");
			RegisterHarmonyPatches();
			StartRunner();
			ManualLogSource logger2 = Logger;
			bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(15, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExInfoLogInterpolatedStringHandler.AppendFormatted("SecretFlasherManaka VR");
				bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" load complete.");
			}
			logger2.LogInfo(bepInExInfoLogInterpolatedStringHandler);
		}
		catch (Exception t)
		{
			ManualLogSource logger3 = Logger;
			BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(21, 2, out isEnabled);
			if (isEnabled)
			{
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted("SecretFlasherManaka VR");
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral(" failed during Load. ");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger3.LogError(bepInExErrorLogInterpolatedStringHandler);
			throw;
		}
	}

	private void RegisterHarmonyPatches()
	{
		try
		{
			Logger.LogInfo("Registering Harmony patches.");
			_harmony = new Harmony("com.codex.secretflashermanaka.vr");
			_harmony.PatchAll();
			Logger.LogInfo("Harmony patches registered.");
		}
		catch (Exception t)
		{
			ManualLogSource logger = Logger;
			bool isEnabled;
			BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(85, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("Failed to register Harmony patches. VR mod will continue with reduced functionality. ");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger.LogError(bepInExErrorLogInterpolatedStringHandler);
		}
	}

	private void StartRunner()
	{
		try
		{
			Logger.LogInfo("Starting VR runner host.");
			RegisterRunnerType();
			_runnerObject = new GameObject("SecretFlasherManakaVR.Runner");
			UnityEngine.Object.DontDestroyOnLoad(_runnerObject);
			_runnerObject.hideFlags = HideFlags.DontSave;
			_runnerObject.AddComponent<VrRunnerHost>().Initialize(this, Settings);
			Logger.LogInfo("VR runner host created and initialized.");
		}
		catch (Exception t)
		{
			ManualLogSource logger = Logger;
			bool isEnabled;
			BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(32, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("Failed to start VR runner host. ");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger.LogError(bepInExErrorLogInterpolatedStringHandler);
		}
	}

	private static void RegisterRunnerType()
	{
		try
		{
			Logger.LogInfo("Registering VrRunnerHost IL2CPP type.");
			ClassInjector.RegisterTypeInIl2Cpp<VrRunnerHost>();
			Logger.LogInfo("VrRunnerHost IL2CPP type registered.");
		}
		catch (Exception t)
		{
			ManualLogSource logger = Logger;
			bool isEnabled;
			BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(95, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("VrRunnerHost IL2CPP type registration did not complete normally. It may already be registered. ");
				bepInExWarningLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger.LogWarning(bepInExWarningLogInterpolatedStringHandler);
		}
	}
}
