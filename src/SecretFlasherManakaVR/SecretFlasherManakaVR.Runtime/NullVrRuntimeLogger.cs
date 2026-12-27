using System;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class NullVrRuntimeLogger : IVrRuntimeLogger
{
	public static readonly NullVrRuntimeLogger Instance = new NullVrRuntimeLogger();

	private NullVrRuntimeLogger()
	{
	}

	public void Info(string message)
	{
	}

	public void Warning(string message)
	{
	}

	public void Error(string message)
	{
	}

	public void Error(string message, Exception exception)
	{
	}
}
