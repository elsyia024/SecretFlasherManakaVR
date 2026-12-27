using System;

namespace SecretFlasherManakaVR.Runtime;

public interface IVrRuntimeLogger
{
	void Info(string message);

	void Warning(string message);

	void Error(string message);

	void Error(string message, Exception exception);
}
