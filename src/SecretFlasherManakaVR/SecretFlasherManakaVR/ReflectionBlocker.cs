using System;
using UnityEngine;

namespace SecretFlasherManakaVR;

internal static class ReflectionBlocker
{
	public static bool IsReflectionCameraCandidate(Camera camera)
	{
		if (camera == null || camera.gameObject == null || IsPluginEyeCamera(camera) || IsUiPreviewCamera(camera) || IsCustomMissionSnapshotCamera(camera))
		{
			return false;
		}
		if (NameContainsReflectionKeyword(camera.gameObject.name))
		{
			return true;
		}
		RenderTexture targetTexture = camera.targetTexture;
		if (Plugin.Settings != null && Plugin.Settings.DisableTargetTextureCameras.Value && targetTexture != null)
		{
			return !IsPluginEyeTexture(targetTexture);
		}
		return false;
	}

	public static bool IsCustomMissionSnapshotCamera(Camera camera)
	{
		if (camera == null || camera.gameObject == null || camera.targetTexture == null)
		{
			return false;
		}
		if (NameContainsReflectionKeyword(camera.gameObject.name))
		{
			return false;
		}
		if (camera.clearFlags == CameraClearFlags.Skybox && camera.cullingMask == 205520855)
		{
			return Math.Abs(camera.farClipPlane - 1000f) < 0.01f;
		}
		return false;
	}

	public static bool IsUiPreviewCamera(Camera camera)
	{
		if (camera == null || camera.gameObject == null)
		{
			return false;
		}
		if (NameEqualsAny(camera.gameObject.name ?? string.Empty, "BodyCamera", "FaceCamera"))
		{
			return true;
		}
		RenderTexture targetTexture = camera.targetTexture;
		return NameContainsAny((targetTexture == null) ? string.Empty : (targetTexture.name ?? string.Empty), "BodyCamera", "FaceCamera");
	}

	public static bool IsReflectionProbeCandidate(ReflectionProbe probe)
	{
		if (probe != null && probe.gameObject != null && Plugin.Settings != null)
		{
			return Plugin.Settings.DisableReflectionProbes.Value;
		}
		return false;
	}

	public static bool IsMirrorManagerCandidate(Behaviour behaviour)
	{
		if (behaviour != null && Plugin.Settings != null && Plugin.Settings.DisableMirrorManagersWhileVrActive.Value)
		{
			return string.Equals(behaviour.GetType().FullName, "AkilliMum.Standard.Mirror.MirrorManager", StringComparison.Ordinal);
		}
		return false;
	}

	public static bool NameContainsReflectionKeyword(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return false;
		}
		string[] array = ((Plugin.Settings == null) ? "mirror,reflect,reflection,planar,water" : Plugin.Settings.ReflectionCameraNameKeywords.Value).Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0 && value.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	public static string CameraDescription(Camera camera)
	{
		if (camera == null || camera.gameObject == null)
		{
			return "<null>";
		}
		RenderTexture targetTexture = camera.targetTexture;
		string text = ((targetTexture == null) ? "none" : (string.IsNullOrEmpty(targetTexture.name) ? "<unnamed>" : targetTexture.name));
		string text2 = ((targetTexture == null) ? string.Empty : (" " + targetTexture.width + "x" + targetTexture.height));
		return camera.gameObject.name + " targetTexture=" + text + text2;
	}

	public static string ProbeDescription(ReflectionProbe probe)
	{
		if (probe == null || probe.gameObject == null)
		{
			return "<null>";
		}
		return GetPath(probe.gameObject) + " enabled=" + probe.enabled + " mode=" + probe.mode.ToString() + " refreshMode=" + probe.refreshMode.ToString() + " timeSlicing=" + probe.timeSlicingMode.ToString() + " resolution=" + probe.resolution + " cullingMask=0x" + probe.cullingMask.ToString("X");
	}

	public static string GetPath(GameObject gameObject)
	{
		if (gameObject == null)
		{
			return "<null>";
		}
		Transform transform = gameObject.transform;
		string text = gameObject.name;
		while (transform.parent != null)
		{
			transform = transform.parent;
			text = transform.gameObject.name + "/" + text;
		}
		return text;
	}

	private static bool IsPluginEyeCamera(Camera camera)
	{
		string name = camera.gameObject.name;
		if (!string.Equals(name, "Left Eye", StringComparison.Ordinal) && !string.Equals(name, "Right Eye", StringComparison.Ordinal) && !string.Equals(name, "Left UI Overlay", StringComparison.Ordinal) && !string.Equals(name, "Right UI Overlay", StringComparison.Ordinal))
		{
			return string.Equals(name, "SecretFlasherManakaVR UI Capture Camera", StringComparison.Ordinal);
		}
		return true;
	}

	private static bool IsPluginEyeTexture(Texture texture)
	{
		if (texture != null && !string.IsNullOrEmpty(texture.name))
		{
			return texture.name.IndexOf("SecretFlasherManakaVR", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return false;
	}

	private static bool NameEqualsAny(string value, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			if (string.Equals(value, names[i], StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static bool NameContainsAny(string value, params string[] names)
	{
		if (string.IsNullOrEmpty(value))
		{
			return false;
		}
		for (int i = 0; i < names.Length; i++)
		{
			if (value.IndexOf(names[i], StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}
}
