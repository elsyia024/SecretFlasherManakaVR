using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class BepInExVrRuntimeLogger : IVrRuntimeLogger
{
	private readonly ManualLogSource log;

	public BepInExVrRuntimeLogger(ManualLogSource log)
	{
		this.log = log;
	}

	public void Info(string message)
	{
		log.LogInfo(message);
	}

	public void Warning(string message)
	{
		log.LogWarning(message);
	}

	public void Error(string message)
	{
		log.LogError(message);
	}

	public void Error(string message, Exception exception)
	{
		ManualLogSource manualLogSource = log;
		bool isEnabled;
		BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(1, 2, out isEnabled);
		if (isEnabled)
		{
			bepInExErrorLogInterpolatedStringHandler.AppendFormatted(message);
			bepInExErrorLogInterpolatedStringHandler.AppendLiteral(" ");
			bepInExErrorLogInterpolatedStringHandler.AppendFormatted(exception);
		}
		manualLogSource.LogError(bepInExErrorLogInterpolatedStringHandler);
	}
}
