using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SecretFlasherManakaVR;

[HarmonyPatch]
internal static class CameraRenderPatch
{
	private static MethodBase TargetMethod()
	{
		return AccessTools.Method(typeof(Camera), "Render", Type.EmptyTypes);
	}

	private static bool Prefix(Camera __instance)
	{
		return !ShouldBlock(__instance);
	}

	private static bool ShouldBlock(Camera camera)
	{
		if (!VrRuntimeState.IsVrReady || Plugin.Settings == null || camera == null)
		{
			return false;
		}
		if (VrRuntimeState.IsAllowedVrEyeRenderCamera(camera))
		{
			return false;
		}
		if (VrRuntimeState.IsRenderingVrMirror)
		{
			return false;
		}
		bool num = VrRuntimeState.IsRenderingVrEyes && Plugin.Settings.BlockNestedCameraRenderDuringVrRender.Value;
		bool flag = Plugin.Settings.BlockReflectionCameraRenderWhileVrActive.Value && ReflectionBlocker.IsReflectionCameraCandidate(camera);
		return num || flag;
	}
}
