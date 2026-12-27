using System;
using System.Reflection;
using HarmonyLib;

namespace SecretFlasherManakaVR;

[HarmonyPatch]
internal static class BlackCensorControllerOnChangePatch
{
	private const string ControllerTypeName = "ExposureUnnoticed2.Object3D.Player.Scripts.Other.BlackCensorController";

	private const string EventTypeName = "ExposureUnnoticed2.Scripts.Base.OptionChangeEvent";

	private static MethodBase? targetMethod;

	private static bool Prepare()
	{
		Type type = AccessTools.TypeByName("ExposureUnnoticed2.Object3D.Player.Scripts.Other.BlackCensorController");
		Type type2 = AccessTools.TypeByName("ExposureUnnoticed2.Scripts.Base.OptionChangeEvent");
		if (type == null || type2 == null)
		{
			return false;
		}
		targetMethod = AccessTools.Method(type, "OnChange", new Type[1] { type2 });
		return targetMethod != null;
	}

	private static MethodBase? TargetMethod()
	{
		return targetMethod;
	}

	private static Exception? Finalizer(Exception? __exception)
	{
		if (__exception == null)
		{
			return null;
		}
		if (!ShouldSuppress(__exception))
		{
			return __exception;
		}
		return null;
	}

	private static bool ShouldSuppress(Exception exception)
	{
		if (Plugin.Settings == null || !Plugin.Settings.SuppressBlackCensorOnChangeNullRefs.Value)
		{
			return false;
		}
		if (exception is NullReferenceException)
		{
			return true;
		}
		string text = exception.ToString();
		if (exception.GetType().FullName == "Il2CppInterop.Runtime.Il2CppException")
		{
			return text.IndexOf("System.NullReferenceException", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return false;
	}
}
