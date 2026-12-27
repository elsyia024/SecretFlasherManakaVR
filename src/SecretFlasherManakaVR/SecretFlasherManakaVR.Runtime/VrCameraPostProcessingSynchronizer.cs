using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class VrCameraPostProcessingSynchronizer
{
	private struct Pp2CopySummary
	{
		public int Volumes;

		public int Effects;
	}

	private readonly System.Collections.Generic.List<UnityEngine.Object> ownedObjects = new System.Collections.Generic.List<UnityEngine.Object>();

	public void Sync(Camera sourceCamera, Camera leftEye, Camera rightEye, VrRuntimeSettings settings)
	{
		if (sourceCamera == null || settings == null || !settings.EnableVrCameraPostProcessing)
		{
			Clear();
			return;
		}
		HashSet<string> hashSet = BuildWhitelist(settings.VrCameraPostProcessingWhitelist);
		HashSet<string> hashSet2 = BuildWhitelist(settings.VrPp2EffectWhitelist);
		if (hashSet.Count == 0 && hashSet2.Count == 0)
		{
			Clear();
		}
		else if (HasWhitelistedPostProcessing(sourceCamera, hashSet, hashSet2))
		{
			Clear();
			CopyWhitelistedComponents(sourceCamera, leftEye, hashSet);
			CopyWhitelistedComponents(sourceCamera, rightEye, hashSet);
			CopyFilteredPostProcessVolumes(sourceCamera, leftEye, settings, hashSet2);
			CopyFilteredPostProcessVolumes(sourceCamera, rightEye, settings, hashSet2);
		}
	}

	public void Clear()
	{
		for (int num = ownedObjects.Count - 1; num >= 0; num--)
		{
			UnityEngine.Object @object = ownedObjects[num];
			if (@object != null)
			{
				UnityEngine.Object.DestroyImmediate(@object);
			}
		}
		ownedObjects.Clear();
	}

	private int CopyWhitelistedComponents(Camera sourceCamera, Camera targetCamera, HashSet<string> whitelist)
	{
		int num = 0;
		if (sourceCamera == null || targetCamera == null || whitelist.Count == 0)
		{
			return num;
		}
		Il2CppArrayBase<Component> components = sourceCamera.GetComponents<Component>();
		for (int i = 0; i < components.Length; i++)
		{
			Component component = components[i];
			if (!(component == null))
			{
				string componentTypeName = GetComponentTypeName(component);
				if (IsWhitelisted(componentTypeName, whitelist) && CopyComponent(sourceCamera, component, targetCamera, componentTypeName))
				{
					num++;
				}
			}
		}
		return num;
	}

	private static bool HasWhitelistedPostProcessing(Camera sourceCamera, HashSet<string> componentWhitelist, HashSet<string> pp2Whitelist)
	{
		if (sourceCamera == null)
		{
			return false;
		}
		if (componentWhitelist.Count > 0)
		{
			Il2CppArrayBase<Component> components = sourceCamera.GetComponents<Component>();
			for (int i = 0; i < components.Length; i++)
			{
				Component component = components[i];
				if (component != null && IsWhitelisted(GetComponentTypeName(component), componentWhitelist))
				{
					return true;
				}
			}
		}
		if (pp2Whitelist.Count == 0)
		{
			return false;
		}
		PostProcessLayer component2 = sourceCamera.GetComponent<PostProcessLayer>();
		if (component2 == null || component2.m_Resources == null)
		{
			return false;
		}
		PostProcessVolume[] array = UnityEngine.Object.FindObjectsOfType<PostProcessVolume>();
		foreach (PostProcessVolume postProcessVolume in array)
		{
			if (!ShouldCopySourceVolume(component2, postProcessVolume))
			{
				continue;
			}
			PostProcessProfile postProcessProfile = postProcessVolume.sharedProfile;
			if (postProcessProfile == null)
			{
				postProcessProfile = postProcessVolume.profile;
			}
			if (postProcessProfile == null || postProcessProfile.settings == null)
			{
				continue;
			}
			Il2CppSystem.Collections.Generic.List<PostProcessEffectSettings> settings = postProcessProfile.settings;
			for (int k = 0; k < settings.Count; k++)
			{
				PostProcessEffectSettings postProcessEffectSettings = settings[k];
				if (postProcessEffectSettings != null && IsWhitelisted(GetObjectTypeName(postProcessEffectSettings), pp2Whitelist))
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool CopyComponent(Camera sourceCamera, Component sourceComponent, Camera targetCamera, string typeName)
	{
		try
		{
			Il2CppSystem.Type il2CppType = sourceComponent.GetIl2CppType();
			Component component = targetCamera.gameObject.AddComponent(il2CppType);
			if (component == null)
			{
				return false;
			}
			ownedObjects.Add(component);
			CopySerializedFields(sourceComponent, component);
			Behaviour behaviour = sourceComponent.TryCast<Behaviour>();
			Behaviour behaviour2 = component.TryCast<Behaviour>();
			if (behaviour != null && behaviour2 != null)
			{
				behaviour2.enabled = behaviour.enabled;
			}
			RetargetCameraFields(component, sourceCamera.transform, targetCamera.transform);
			ResetCachedMaterials(component);
			CopyKnownPostProcessLayerSettings(sourceComponent, component, sourceCamera, targetCamera);
			return true;
		}
		catch (System.Exception)
		{
			return false;
		}
	}

	private Pp2CopySummary CopyFilteredPostProcessVolumes(Camera sourceCamera, Camera targetCamera, VrRuntimeSettings settings, HashSet<string> effectWhitelist)
	{
		Pp2CopySummary result = default(Pp2CopySummary);
		if (sourceCamera == null || targetCamera == null || settings == null || effectWhitelist.Count == 0)
		{
			return result;
		}
		PostProcessLayer component = sourceCamera.GetComponent<PostProcessLayer>();
		if (component == null || component.m_Resources == null)
		{
			return result;
		}
		bool flag = false;
		PostProcessVolume[] array = UnityEngine.Object.FindObjectsOfType<PostProcessVolume>();
		foreach (PostProcessVolume sourceVolume in array)
		{
			if (ShouldCopySourceVolume(component, sourceVolume))
			{
				int copiedEffects;
				PostProcessProfile postProcessProfile = CreateFilteredProfile(sourceVolume, effectWhitelist, out copiedEffects);
				if (!(postProcessProfile == null))
				{
					CreateFilteredVolume(targetCamera, sourceVolume, postProcessProfile, settings.VrPp2VolumeLayer);
					result.Volumes++;
					result.Effects += copiedEffects;
					flag = true;
				}
			}
		}
		if (!flag)
		{
			return result;
		}
		PostProcessLayer postProcessLayer = targetCamera.gameObject.AddComponent<PostProcessLayer>();
		if (postProcessLayer == null)
		{
			return result;
		}
		ownedObjects.Add(postProcessLayer);
		postProcessLayer.volumeTrigger = targetCamera.transform;
		LayerMask volumeLayer = default(LayerMask);
		volumeLayer.value = 1 << settings.VrPp2VolumeLayer;
		postProcessLayer.volumeLayer = volumeLayer;
		postProcessLayer.stopNaNPropagation = component.stopNaNPropagation;
		postProcessLayer.finalBlitToCameraTarget = component.finalBlitToCameraTarget;
		postProcessLayer.antialiasingMode = PostProcessLayer.Antialiasing.None;
		postProcessLayer.fog = component.fog;
		postProcessLayer.dithering = component.dithering;
		postProcessLayer.breakBeforeColorGrading = component.breakBeforeColorGrading;
		postProcessLayer.m_Resources = component.m_Resources;
		postProcessLayer.Init(component.m_Resources);
		postProcessLayer.InitBundles();
		return result;
	}

	private static bool ShouldCopySourceVolume(PostProcessLayer sourceLayer, PostProcessVolume sourceVolume)
	{
		if (sourceLayer == null || sourceVolume == null || !sourceVolume.isActiveAndEnabled || !sourceVolume.isGlobal)
		{
			return false;
		}
		int value = sourceLayer.volumeLayer.value;
		int num = 1 << sourceVolume.gameObject.layer;
		return (value & num) != 0;
	}

	private PostProcessProfile CreateFilteredProfile(PostProcessVolume sourceVolume, HashSet<string> effectWhitelist, out int copiedEffects)
	{
		copiedEffects = 0;
		PostProcessProfile postProcessProfile = sourceVolume.sharedProfile;
		if (postProcessProfile == null)
		{
			postProcessProfile = sourceVolume.profile;
		}
		if (postProcessProfile == null || postProcessProfile.settings == null)
		{
			return null;
		}
		PostProcessProfile postProcessProfile2 = ScriptableObject.CreateInstance<PostProcessProfile>();
		if (postProcessProfile2 == null)
		{
			return null;
		}
		ownedObjects.Add(postProcessProfile2);
		bool flag = false;
		Il2CppSystem.Collections.Generic.List<PostProcessEffectSettings> settings = postProcessProfile.settings;
		for (int i = 0; i < settings.Count; i++)
		{
			PostProcessEffectSettings postProcessEffectSettings = settings[i];
			if (postProcessEffectSettings == null || !IsWhitelisted(GetObjectTypeName(postProcessEffectSettings), effectWhitelist))
			{
				continue;
			}
			try
			{
				PostProcessEffectSettings postProcessEffectSettings2 = postProcessProfile2.AddSettings(postProcessEffectSettings.GetIl2CppType());
				if (!(postProcessEffectSettings2 == null))
				{
					CopySerializedFields(postProcessEffectSettings, postProcessEffectSettings2);
					copiedEffects++;
					flag = true;
				}
			}
			catch (System.Exception)
			{
			}
		}
		if (!flag)
		{
			return null;
		}
		return postProcessProfile2;
	}

	private void CreateFilteredVolume(Camera targetCamera, PostProcessVolume sourceVolume, PostProcessProfile filteredProfile, int volumeLayer)
	{
		GameObject gameObject = new GameObject("SecretFlasherManakaVR_FilteredPPv2Volume");
		ownedObjects.Add(gameObject);
		gameObject.hideFlags = HideFlags.HideAndDontSave;
		gameObject.layer = volumeLayer;
		gameObject.transform.SetParent(targetCamera.transform, worldPositionStays: false);
		PostProcessVolume postProcessVolume = gameObject.AddComponent<PostProcessVolume>();
		postProcessVolume.enabled = false;
		postProcessVolume.sharedProfile = filteredProfile;
		postProcessVolume.isGlobal = true;
		postProcessVolume.blendDistance = sourceVolume.blendDistance;
		postProcessVolume.weight = sourceVolume.weight;
		postProcessVolume.priority = sourceVolume.priority;
		postProcessVolume.enabled = sourceVolume.enabled;
	}

	private static void CopySerializedFields(Component sourceComponent, Component targetComponent)
	{
		try
		{
			string text = JsonUtility.ToJson(sourceComponent, prettyPrint: false);
			if (!string.IsNullOrEmpty(text))
			{
				JsonUtility.FromJsonOverwrite(text, targetComponent);
			}
		}
		catch (System.Exception)
		{
		}
	}

	private static void CopySerializedFields(ScriptableObject sourceObject, ScriptableObject targetObject)
	{
		try
		{
			string text = JsonUtility.ToJson(sourceObject, prettyPrint: false);
			if (!string.IsNullOrEmpty(text))
			{
				JsonUtility.FromJsonOverwrite(text, targetObject);
			}
		}
		catch (System.Exception)
		{
		}
	}

	private static void CopyKnownPostProcessLayerSettings(Component sourceComponent, Component targetComponent, Camera sourceCamera, Camera targetCamera)
	{
		PostProcessLayer postProcessLayer = sourceComponent.TryCast<PostProcessLayer>();
		PostProcessLayer postProcessLayer2 = targetComponent.TryCast<PostProcessLayer>();
		if (!(postProcessLayer == null) && !(postProcessLayer2 == null))
		{
			postProcessLayer2.volumeTrigger = ((postProcessLayer.volumeTrigger == null || postProcessLayer.volumeTrigger == sourceCamera.transform) ? targetCamera.transform : postProcessLayer.volumeTrigger);
			postProcessLayer2.volumeLayer = postProcessLayer.volumeLayer;
			postProcessLayer2.stopNaNPropagation = postProcessLayer.stopNaNPropagation;
			postProcessLayer2.finalBlitToCameraTarget = postProcessLayer.finalBlitToCameraTarget;
			postProcessLayer2.antialiasingMode = ((postProcessLayer.antialiasingMode != PostProcessLayer.Antialiasing.TemporalAntialiasing) ? postProcessLayer.antialiasingMode : PostProcessLayer.Antialiasing.None);
			postProcessLayer2.fog = postProcessLayer.fog;
			postProcessLayer2.dithering = postProcessLayer.dithering;
			postProcessLayer2.breakBeforeColorGrading = postProcessLayer.breakBeforeColorGrading;
			postProcessLayer2.m_Resources = postProcessLayer.m_Resources;
			if (postProcessLayer.m_Resources != null)
			{
				postProcessLayer2.Init(postProcessLayer.m_Resources);
				postProcessLayer2.InitBundles();
			}
		}
	}

	private static void RetargetCameraFields(Component component, Transform sourceTransform, Transform targetTransform)
	{
		TrySetTransformField(component, "CamTransform", sourceTransform, targetTransform);
		TrySetTransformField(component, "CameraTransform", sourceTransform, targetTransform);
		TrySetTransformField(component, "cameraTransform", sourceTransform, targetTransform);
	}

	private static void TrySetTransformField(Component component, string fieldName, Transform sourceTransform, Transform targetTransform)
	{
		if (component == null || targetTransform == null)
		{
			return;
		}
		System.IntPtr intPtr = IL2CPP.il2cpp_class_get_field_from_name(component.ObjectClass, fieldName);
		if (intPtr == System.IntPtr.Zero)
		{
			return;
		}
		System.IntPtr intPtr2 = IL2CPP.il2cpp_field_get_value_object(intPtr, component.Pointer);
		if (intPtr2 != System.IntPtr.Zero)
		{
			Transform transform = new Il2CppSystem.Object(intPtr2).TryCast<Transform>();
			if (transform != null && sourceTransform != null && transform != sourceTransform)
			{
				return;
			}
		}
		IL2CPP.il2cpp_field_set_value_object(component.Pointer, intPtr, targetTransform.Pointer);
	}

	private static void ResetCachedMaterials(Component component)
	{
		TrySetObjectField(component, "_material", System.IntPtr.Zero);
	}

	private static void TrySetObjectField(Component component, string fieldName, System.IntPtr value)
	{
		if (!(component == null))
		{
			System.IntPtr intPtr = IL2CPP.il2cpp_class_get_field_from_name(component.ObjectClass, fieldName);
			if (intPtr != System.IntPtr.Zero)
			{
				IL2CPP.il2cpp_field_set_value_object(component.Pointer, intPtr, value);
			}
		}
	}

	private static bool IsWhitelisted(string typeName, HashSet<string> whitelist)
	{
		if (string.IsNullOrEmpty(typeName))
		{
			return false;
		}
		if (whitelist.Contains(typeName))
		{
			return true;
		}
		int num = typeName.LastIndexOf('.');
		if (num >= 0 && num < typeName.Length - 1)
		{
			return whitelist.Contains(typeName.Substring(num + 1));
		}
		return false;
	}

	private static HashSet<string> BuildWhitelist(string whitelistCsv)
	{
		HashSet<string> hashSet = new HashSet<string>(System.StringComparer.Ordinal);
		if (string.IsNullOrWhiteSpace(whitelistCsv))
		{
			return hashSet;
		}
		string[] array = whitelistCsv.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (!string.IsNullOrEmpty(text))
			{
				hashSet.Add(text);
			}
		}
		return hashSet;
	}

	private static string GetComponentTypeName(Component component)
	{
		return GetObjectTypeName(component);
	}

	private static string GetObjectTypeName(UnityEngine.Object unityObject)
	{
		if (unityObject == null)
		{
			return string.Empty;
		}
		System.IntPtr objectClass = unityObject.ObjectClass;
		string text = IL2CPP.il2cpp_class_get_name_(objectClass) ?? string.Empty;
		string text2 = IL2CPP.il2cpp_class_get_namespace_(objectClass) ?? string.Empty;
		if (!string.IsNullOrEmpty(text2))
		{
			return text2 + "." + text;
		}
		return text;
	}
}
