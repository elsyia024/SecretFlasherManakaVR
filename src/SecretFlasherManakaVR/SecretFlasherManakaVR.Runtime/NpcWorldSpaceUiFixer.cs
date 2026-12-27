using System;
using System.Collections.Generic;
using ExposureUnnoticed2.Object3D.NPC.Script;
using ExposureUnnoticed2.ObjectUI.InGame.NpcDirectIconPanel;
using ExposureUnnoticed2.ObjectUI.NpcUi;
using UnityEngine;
using UnityEngine.UI;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class NpcWorldSpaceUiFixer
{
	private sealed class WorldUiState
	{
		public GameObject CanvasObject;

		public Canvas Canvas;

		public RectTransform CanvasRect;

		public GameObject SourceObject;

		public GameObject CloneObject;

		public NpcUiView CloneView;

		public RectTransform CloneRect;

		public CanvasGroup SourceGroup;

		public bool AddedSourceGroup;

		public float OriginalSourceAlpha;

		public bool OriginalSourceInteractable;

		public bool OriginalSourceBlocksRaycasts;

		public bool OriginalSourceIgnoreParentGroups;

		public Transform OriginalParent;

		public int OriginalSiblingIndex;

		public int LastSeenFrame;
	}

	private const float FallbackHeadOffset = 1.75f;

	private const float SceneObjectScanMinIntervalSeconds = 0.5f;

	private const float SceneObjectScanMaxIntervalSeconds = 1f;

	private const string NpcUiRootPath = "InGameManager/InGameCanvas/BackLayer";

	private const string NpcDirectionArrowRootPath = "InGameManager/InGameCanvas/MiddleLayer/NpcDirectIconPanel";

	private static VrRuntimeSettings currentSettings = null;

	private static Camera currentSourceCamera = null;

	private static Vector3 currentHeadPosition;

	private static Quaternion currentHeadRotation = Quaternion.identity;

	private static bool currentContextValid;

	private static readonly Dictionary<int, WorldUiState> worldUiStates = new Dictionary<int, WorldUiState>();

	private NpcUiView[] cachedViews = Array.Empty<NpcUiView>();

	private NpcDirectionArrowView[] cachedArrows = Array.Empty<NpcDirectionArrowView>();

	private float nextSceneObjectScanTime;

	public NpcWorldSpaceUiFixer(IVrRuntimeLogger logger)
	{
	}

	public void Shutdown()
	{
		try
		{
			ClearWorldUiStates();
		}
		catch (Exception)
		{
		}
		finally
		{
			ClearCachedSceneObjects();
			ResetStaticContext();
		}
	}

	public void Tick(VrRuntimeSettings settings, Camera sourceCamera, Vector3 headPosition, Quaternion headRotation)
	{
		if (settings == null || !settings.FixNpcWorldSpaceUi)
		{
			Shutdown();
			return;
		}
		try
		{
			currentSettings = settings;
			currentSourceCamera = sourceCamera;
			currentHeadPosition = headPosition;
			currentHeadRotation = headRotation;
			currentContextValid = settings.FixNpcWorldSpaceUi;
			RefreshCachedSceneObjectsIfNeeded();
			if (!settings.FixNpcWorldSpaceUi)
			{
				ClearWorldUiStates();
				currentContextValid = false;
				return;
			}
			for (int i = 0; i < cachedArrows.Length; i++)
			{
				TryFixArrow(cachedArrows[i], settings, sourceCamera, headPosition, headRotation);
			}
			for (int j = 0; j < cachedViews.Length; j++)
			{
				TryFixNpcUi(cachedViews[j], settings, sourceCamera, headPosition, headRotation);
			}
			DeactivateUntouchedWorldUiStates(Time.frameCount);
		}
		catch (Exception)
		{
		}
	}

	private void RefreshCachedSceneObjectsIfNeeded()
	{
		if (!(Time.unscaledTime < nextSceneObjectScanTime) || HasInvalidCachedSceneObjects())
		{
			cachedViews = FindComponentsUnderPath<NpcUiView>("InGameManager/InGameCanvas/BackLayer");
			cachedArrows = FindComponentsUnderPath<NpcDirectionArrowView>("InGameManager/InGameCanvas/MiddleLayer/NpcDirectIconPanel");
			nextSceneObjectScanTime = Time.unscaledTime + UnityEngine.Random.Range(0.5f, 1f);
		}
	}

	private static T[] FindComponentsUnderPath<T>(string rootPath) where T : Component
	{
		GameObject gameObject = GameObject.Find(rootPath);
		if (gameObject == null)
		{
			return Array.Empty<T>();
		}
		return gameObject.GetComponentsInChildren<T>();
	}

	private bool HasInvalidCachedSceneObjects()
	{
		for (int i = 0; i < cachedViews.Length; i++)
		{
			if (cachedViews[i] == null)
			{
				return true;
			}
		}
		for (int j = 0; j < cachedArrows.Length; j++)
		{
			if (cachedArrows[j] == null)
			{
				return true;
			}
		}
		return false;
	}

	private void ClearCachedSceneObjects()
	{
		cachedViews = Array.Empty<NpcUiView>();
		cachedArrows = Array.Empty<NpcDirectionArrowView>();
		nextSceneObjectScanTime = 0f;
	}

	public static void ApplyNpcUiPostLateUpdate(NpcUiView view)
	{
		if (!currentContextValid || currentSettings == null)
		{
			return;
		}
		try
		{
			FixWorldSpaceNpcUi(view, currentSettings, currentSourceCamera, currentHeadPosition, currentHeadRotation);
		}
		catch (Exception)
		{
		}
	}

	private void TryFixNpcUi(NpcUiView view, VrRuntimeSettings settings, Camera sourceCamera, Vector3 headPosition, Quaternion headRotation)
	{
		try
		{
			FixWorldSpaceNpcUi(view, settings, sourceCamera, headPosition, headRotation);
		}
		catch (Exception)
		{
		}
	}

	private void TryFixArrow(NpcDirectionArrowView arrow, VrRuntimeSettings settings, Camera sourceCamera, Vector3 headPosition, Quaternion headRotation)
	{
		try
		{
			FixScreenSpaceArrow(arrow, settings, sourceCamera, headPosition, headRotation);
		}
		catch (Exception)
		{
		}
	}

	private static void FixWorldSpaceNpcUi(NpcUiView view, VrRuntimeSettings settings, Camera sourceCamera, Vector3 headPosition, Quaternion headRotation)
	{
		if (view == null || settings == null)
		{
			return;
		}
		RectTransform rectTransform = null;
		try
		{
			rectTransform = view.rect;
		}
		catch (Exception)
		{
			return;
		}
		if (rectTransform == null || rectTransform.gameObject == null || !rectTransform.gameObject.activeInHierarchy)
		{
			return;
		}
		Canvas componentInParent = rectTransform.GetComponentInParent<Canvas>();
		if ((componentInParent != null && componentInParent.renderMode == RenderMode.WorldSpace) || !TryGetAnchorPosition(view, out var position))
		{
			return;
		}
		WorldUiState orCreateWorldUiState = GetOrCreateWorldUiState(view, rectTransform);
		if (orCreateWorldUiState != null && !(orCreateWorldUiState.CanvasObject == null) && !(orCreateWorldUiState.CanvasRect == null) && !(orCreateWorldUiState.CloneRect == null))
		{
			orCreateWorldUiState.LastSeenFrame = Time.frameCount;
			if (sourceCamera != null)
			{
				orCreateWorldUiState.Canvas.worldCamera = sourceCamera;
			}
			HideSourceUi(orCreateWorldUiState);
			SyncCloneFromSource(rectTransform, orCreateWorldUiState.CloneRect);
			ForceCloneGraphicsVisible(orCreateWorldUiState.CloneObject);
			ApplyNpcUiSemanticVisibility(view, orCreateWorldUiState);
			orCreateWorldUiState.CanvasObject.SetActive(value: true);
			orCreateWorldUiState.Canvas.renderMode = RenderMode.WorldSpace;
			orCreateWorldUiState.Canvas.overrideSorting = true;
			orCreateWorldUiState.Canvas.sortingOrder = 500;
			Vector3 vector = position + Vector3.up * settings.NpcWorldSpaceUiVerticalOffset;
			float distance = Vector3.Distance(headPosition, vector);
			int layer = 30;
			orCreateWorldUiState.CanvasRect.sizeDelta = SafeSize(orCreateWorldUiState.CloneRect);
			orCreateWorldUiState.CanvasRect.localScale = Vector3.one * CompensatedWorldScale(settings, distance);
			orCreateWorldUiState.CanvasRect.position = vector;
			orCreateWorldUiState.CanvasRect.rotation = WorldBillboardRotation(vector, headPosition, headRotation);
			orCreateWorldUiState.CanvasRect.gameObject.layer = layer;
			orCreateWorldUiState.CloneRect.anchorMin = new Vector2(0.5f, 0.5f);
			orCreateWorldUiState.CloneRect.anchorMax = new Vector2(0.5f, 0.5f);
			orCreateWorldUiState.CloneRect.pivot = new Vector2(0.5f, 0.5f);
			orCreateWorldUiState.CloneRect.anchoredPosition = Vector2.zero;
			orCreateWorldUiState.CloneRect.localPosition = Vector3.zero;
			orCreateWorldUiState.CloneRect.localRotation = Quaternion.identity;
			orCreateWorldUiState.CloneRect.localScale = Vector3.one;
			SetLayerRecursively(orCreateWorldUiState.CanvasObject, layer);
		}
	}

	private static float CompensatedWorldScale(VrRuntimeSettings settings, float distance)
	{
		float num = Mathf.Max(0.01f, settings.NpcWorldSpaceUiMinScaleDistance);
		float max = Mathf.Max(num, settings.NpcWorldSpaceUiMaxScaleDistance);
		float num2 = Mathf.Clamp(distance, num, max);
		return settings.NpcWorldSpaceUiScale * 1.15f * (num2 / 5f);
	}

	private static WorldUiState GetOrCreateWorldUiState(NpcUiView view, RectTransform rect)
	{
		int instanceID = view.GetInstanceID();
		if (worldUiStates.TryGetValue(instanceID, out WorldUiState value))
		{
			if (value != null && value.CanvasObject != null && value.CanvasRect != null && value.CloneRect != null && value.SourceObject == rect.gameObject)
			{
				return value;
			}
			CleanupWorldUiState(value);
			worldUiStates.Remove(instanceID);
		}
		GameObject gameObject = new GameObject("SecretFlasherManakaVR Npc World UI");
		gameObject.hideFlags = HideFlags.DontSave;
		Canvas canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.WorldSpace;
		canvas.overrideSorting = true;
		canvas.sortingOrder = 500;
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.sizeDelta = SafeSize(rect);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(rect.gameObject);
		gameObject2.name = rect.gameObject.name + " VR World Clone";
		gameObject2.hideFlags = HideFlags.DontSave;
		gameObject2.transform.SetParent(component, worldPositionStays: false);
		NpcUiView component2 = gameObject2.GetComponent<NpcUiView>();
		if (component2 != null)
		{
			component2.enabled = false;
		}
		RectTransform component3 = gameObject2.GetComponent<RectTransform>();
		component3.anchorMin = new Vector2(0.5f, 0.5f);
		component3.anchorMax = new Vector2(0.5f, 0.5f);
		component3.pivot = new Vector2(0.5f, 0.5f);
		component3.anchoredPosition = Vector2.zero;
		component3.localPosition = Vector3.zero;
		component3.localRotation = Quaternion.identity;
		component3.localScale = Vector3.one;
		CanvasGroup canvasGroup = rect.GetComponent<CanvasGroup>();
		bool addedSourceGroup = canvasGroup == null;
		if (canvasGroup == null)
		{
			canvasGroup = rect.gameObject.AddComponent<CanvasGroup>();
		}
		CanvasGroup canvasGroup2 = gameObject2.GetComponent<CanvasGroup>();
		if (canvasGroup2 == null)
		{
			canvasGroup2 = gameObject2.AddComponent<CanvasGroup>();
		}
		canvasGroup2.alpha = 1f;
		canvasGroup2.interactable = false;
		canvasGroup2.blocksRaycasts = false;
		WorldUiState worldUiState = new WorldUiState
		{
			CanvasObject = gameObject,
			Canvas = canvas,
			CanvasRect = component,
			SourceObject = rect.gameObject,
			CloneObject = gameObject2,
			CloneView = component2,
			CloneRect = component3,
			SourceGroup = canvasGroup,
			AddedSourceGroup = addedSourceGroup,
			OriginalSourceAlpha = canvasGroup.alpha,
			OriginalSourceInteractable = canvasGroup.interactable,
			OriginalSourceBlocksRaycasts = canvasGroup.blocksRaycasts,
			OriginalSourceIgnoreParentGroups = canvasGroup.ignoreParentGroups,
			OriginalParent = rect.parent,
			OriginalSiblingIndex = rect.GetSiblingIndex(),
			LastSeenFrame = Time.frameCount
		};
		worldUiStates[instanceID] = worldUiState;
		return worldUiState;
	}

	private static void DeactivateUntouchedWorldUiStates(int frame)
	{
		List<int> list = null;
		foreach (KeyValuePair<int, WorldUiState> worldUiState in worldUiStates)
		{
			WorldUiState value = worldUiState.Value;
			if (value == null || value.CanvasObject == null)
			{
				CleanupWorldUiState(value);
				if (list == null)
				{
					list = new List<int>();
				}
				list.Add(worldUiState.Key);
			}
			else if (value.SourceObject == null)
			{
				CleanupWorldUiState(value);
				if (list == null)
				{
					list = new List<int>();
				}
				list.Add(worldUiState.Key);
			}
			else if (value.LastSeenFrame != frame)
			{
				RestoreSourceUi(value);
				value.CanvasObject.SetActive(value: false);
			}
		}
		if (list != null)
		{
			for (int i = 0; i < list.Count; i++)
			{
				worldUiStates.Remove(list[i]);
			}
		}
	}

	private static void ClearWorldUiStates()
	{
		foreach (KeyValuePair<int, WorldUiState> worldUiState in worldUiStates)
		{
			CleanupWorldUiState(worldUiState.Value);
		}
		worldUiStates.Clear();
	}

	private static void CleanupWorldUiState(WorldUiState? state)
	{
		RestoreSourceUi(state, removeAddedSourceGroup: true);
		DestroyCloneObjects(state);
	}

	private static void DestroyCloneObjects(WorldUiState? state)
	{
		if (state != null)
		{
			if (state.CanvasObject != null)
			{
				UnityEngine.Object.Destroy(state.CanvasObject);
			}
			else if (state.CloneObject != null)
			{
				UnityEngine.Object.Destroy(state.CloneObject);
			}
		}
	}

	private static void ResetStaticContext()
	{
		currentSettings = null;
		currentSourceCamera = null;
		currentHeadPosition = Vector3.zero;
		currentHeadRotation = Quaternion.identity;
		currentContextValid = false;
	}

	private static void HideSourceUi(WorldUiState state)
	{
		if (state != null && !(state.SourceGroup == null))
		{
			state.SourceGroup.alpha = 0f;
			state.SourceGroup.interactable = false;
			state.SourceGroup.blocksRaycasts = false;
		}
	}

	private static void RestoreSourceUi(WorldUiState? state)
	{
		RestoreSourceUi(state, removeAddedSourceGroup: false);
	}

	private static void RestoreSourceUi(WorldUiState? state, bool removeAddedSourceGroup)
	{
		if (state != null && !(state.SourceGroup == null))
		{
			state.SourceGroup.alpha = state.OriginalSourceAlpha;
			state.SourceGroup.interactable = state.OriginalSourceInteractable;
			state.SourceGroup.blocksRaycasts = state.OriginalSourceBlocksRaycasts;
			state.SourceGroup.ignoreParentGroups = state.OriginalSourceIgnoreParentGroups;
			if (removeAddedSourceGroup && state.AddedSourceGroup && state.SourceGroup != null)
			{
				UnityEngine.Object.Destroy(state.SourceGroup);
				state.SourceGroup = null;
			}
		}
	}

	private static void SyncCloneFromSource(RectTransform sourceRoot, RectTransform cloneRoot)
	{
		if (sourceRoot == null || cloneRoot == null)
		{
			return;
		}
		RectTransform[] array = sourceRoot.GetComponentsInChildren<RectTransform>(includeInactive: true);
		RectTransform[] array2 = cloneRoot.GetComponentsInChildren<RectTransform>(includeInactive: true);
		int num = Mathf.Min(array.Length, array2.Length);
		for (int i = 0; i < num; i++)
		{
			RectTransform rectTransform = array[i];
			RectTransform rectTransform2 = array2[i];
			if (!(rectTransform == null) && !(rectTransform2 == null) && !(rectTransform.gameObject == null) && !(rectTransform2.gameObject == null))
			{
				rectTransform2.gameObject.SetActive(value: true);
				rectTransform2.anchorMin = rectTransform.anchorMin;
				rectTransform2.anchorMax = rectTransform.anchorMax;
				rectTransform2.pivot = rectTransform.pivot;
				rectTransform2.sizeDelta = rectTransform.sizeDelta;
				rectTransform2.localRotation = rectTransform.localRotation;
				rectTransform2.localScale = rectTransform.localScale;
				if (i > 0)
				{
					rectTransform2.anchoredPosition = rectTransform.anchoredPosition;
					rectTransform2.localPosition = rectTransform.localPosition;
				}
				SyncCanvasGroup(rectTransform.GetComponent<CanvasGroup>(), rectTransform2.GetComponent<CanvasGroup>(), i == 0);
				SyncImage(rectTransform.GetComponent<Image>(), rectTransform2.GetComponent<Image>());
			}
		}
	}

	private static void SyncCanvasGroup(CanvasGroup source, CanvasGroup clone, bool isRoot)
	{
		if (!(source == null) && !(clone == null))
		{
			clone.alpha = (isRoot ? 1f : source.alpha);
			clone.interactable = false;
			clone.blocksRaycasts = false;
			clone.ignoreParentGroups = source.ignoreParentGroups;
		}
	}

	private static void SyncImage(Image source, Image clone)
	{
		if (!(source == null) && !(clone == null))
		{
			bool flag = source.sprite != null || source.overrideSprite != null;
			bool flag2 = source.color.a > 0.001f;
			bool flag3 = source.type != Image.Type.Filled || source.fillAmount > 0.001f;
			clone.enabled = source.enabled && flag && flag2 && flag3;
			clone.sprite = source.sprite;
			clone.overrideSprite = source.overrideSprite;
			clone.color = source.color;
			clone.type = source.type;
			clone.fillAmount = source.fillAmount;
			clone.fillClockwise = source.fillClockwise;
			clone.fillOrigin = source.fillOrigin;
			clone.fillMethod = source.fillMethod;
			clone.preserveAspect = source.preserveAspect;
			clone.raycastTarget = false;
			clone.material = null;
			clone.canvasRenderer.cull = false;
		}
	}

	private static void ApplyNpcUiSemanticVisibility(NpcUiView sourceView, WorldUiState state)
	{
		if (!(sourceView == null) && state != null && !(state.CloneObject == null))
		{
			Image image = SafeGetCircleGauge(sourceView);
			Image image2 = SafeGetCircleGauge(state.CloneView);
			if (image2 == null)
			{
				image2 = FindImageByName(state.CloneObject.transform, "CircleGauge");
			}
			bool flag = IsGaugeVisible(image);
			SetImageVisible(image2, flag);
			GameObject gameObject = SafeGetQuestionObject(state.CloneView);
			if (gameObject == null)
			{
				Transform transform = FindChildByName(state.CloneObject.transform, "Question");
				gameObject = ((transform == null) ? null : transform.gameObject);
			}
			if (gameObject != null)
			{
				gameObject.SetActive(flag);
			}
			Image image3 = SafeGetSubCircleGauge(sourceView);
			Image image4 = SafeGetSubCircleGauge(state.CloneView);
			if (image4 == null)
			{
				image4 = FindImageByName(state.CloneObject.transform, "DebugSubGauge");
			}
			SetImageVisible(image4, IsGaugeVisible(image3) && IsActiveSelfInRoot((image3 == null) ? null : image3.transform, sourceView.rect));
		}
	}

	private static bool IsGaugeVisible(Image image)
	{
		if (image == null || !image.enabled)
		{
			return false;
		}
		bool num = image.sprite != null || image.overrideSprite != null;
		bool flag = image.color.a > 0.001f;
		if (num && flag)
		{
			return image.fillAmount > 0.001f;
		}
		return false;
	}

	private static void SetImageVisible(Image image, bool visible)
	{
		if (image != null)
		{
			image.enabled = visible;
		}
	}

	private static bool IsActiveSelfInRoot(Transform transform, Transform root)
	{
		if (transform == null || root == null)
		{
			return false;
		}
		Transform transform2 = transform;
		while (transform2 != null)
		{
			if (transform2.gameObject != null && !transform2.gameObject.activeSelf)
			{
				return false;
			}
			if (transform2 == root)
			{
				return true;
			}
			transform2 = transform2.parent;
		}
		return false;
	}

	private static Image SafeGetCircleGauge(NpcUiView view)
	{
		if (view == null)
		{
			return null;
		}
		try
		{
			return view.circleGauge;
		}
		catch
		{
			return null;
		}
	}

	private static Image SafeGetSubCircleGauge(NpcUiView view)
	{
		if (view == null)
		{
			return null;
		}
		try
		{
			return view.subCircleGauge;
		}
		catch
		{
			return null;
		}
	}

	private static GameObject SafeGetQuestionObject(NpcUiView view)
	{
		if (view == null)
		{
			return null;
		}
		try
		{
			return view.questionObject;
		}
		catch
		{
			return null;
		}
	}

	private static Image FindImageByName(Transform root, string name)
	{
		Transform transform = FindChildByName(root, name);
		if (!(transform == null))
		{
			return transform.GetComponent<Image>();
		}
		return null;
	}

	private static Transform FindChildByName(Transform root, string name)
	{
		if (root == null || string.IsNullOrEmpty(name))
		{
			return null;
		}
		if (root.gameObject != null && root.gameObject.name == name)
		{
			return root;
		}
		for (int i = 0; i < root.childCount; i++)
		{
			Transform transform = FindChildByName(root.GetChild(i), name);
			if (transform != null)
			{
				return transform;
			}
		}
		return null;
	}

	private static void ForceCloneGraphicsVisible(GameObject cloneObject)
	{
		if (cloneObject == null)
		{
			return;
		}
		CanvasGroup[] array = cloneObject.GetComponentsInChildren<CanvasGroup>(includeInactive: true);
		foreach (CanvasGroup canvasGroup in array)
		{
			if (!(canvasGroup == null))
			{
				canvasGroup.interactable = false;
				canvasGroup.blocksRaycasts = false;
				if (canvasGroup.gameObject == cloneObject)
				{
					canvasGroup.alpha = 1f;
				}
			}
		}
		Mask[] array2 = cloneObject.GetComponentsInChildren<Mask>(includeInactive: true);
		for (int j = 0; j < array2.Length; j++)
		{
			if (array2[j] != null)
			{
				array2[j].enabled = false;
			}
		}
		RectMask2D[] array3 = cloneObject.GetComponentsInChildren<RectMask2D>(includeInactive: true);
		for (int k = 0; k < array3.Length; k++)
		{
			if (array3[k] != null)
			{
				array3[k].enabled = false;
			}
		}
		Graphic[] array4 = cloneObject.GetComponentsInChildren<Graphic>(includeInactive: true);
		foreach (Graphic graphic in array4)
		{
			if (!(graphic == null))
			{
				ActivatePathToCloneRoot(graphic.transform, cloneObject.transform);
				graphic.raycastTarget = false;
				graphic.material = null;
				graphic.canvasRenderer.cull = false;
			}
		}
	}

	private static void ActivatePathToCloneRoot(Transform transform, Transform cloneRoot)
	{
		Transform transform2 = transform;
		while (transform2 != null)
		{
			if (transform2.gameObject != null)
			{
				transform2.gameObject.SetActive(value: true);
			}
			if (transform2 == cloneRoot)
			{
				break;
			}
			transform2 = transform2.parent;
		}
	}

	private static Vector2 SafeSize(RectTransform rect)
	{
		if (rect == null)
		{
			return new Vector2(128f, 128f);
		}
		Vector2 result = rect.rect.size;
		if (result.x <= 1f || result.y <= 1f)
		{
			result = rect.sizeDelta;
		}
		if (result.x <= 1f || result.y <= 1f)
		{
			result = new Vector2(128f, 128f);
		}
		return result;
	}

	private static Quaternion WorldBillboardRotation(Vector3 worldPosition, Vector3 headPosition, Quaternion fallbackRotation)
	{
		Vector3 vector = worldPosition - headPosition;
		if (vector.sqrMagnitude < 0.0001f)
		{
			return fallbackRotation;
		}
		return Quaternion.LookRotation(vector.normalized, Vector3.up);
	}

	private static void SetLayerRecursively(GameObject gameObject, int layer)
	{
		if (gameObject == null)
		{
			return;
		}
		gameObject.layer = layer;
		Transform transform = gameObject.transform;
		for (int i = 0; i < transform.childCount; i++)
		{
			Transform child = transform.GetChild(i);
			if (child != null)
			{
				SetLayerRecursively(child.gameObject, layer);
			}
		}
	}

	private static void FixScreenSpaceArrow(NpcDirectionArrowView arrow, VrRuntimeSettings settings, Camera sourceCamera, Vector3 headPosition, Quaternion headRotation)
	{
		if (!(arrow == null) && !(arrow.arrowImage == null) && arrow.target != null)
		{
			RectTransform rectTransform = arrow.arrowImage.rectTransform;
			if (!(rectTransform == null) && !(rectTransform.gameObject == null) && rectTransform.gameObject.activeInHierarchy && TryGetAnchorPosition(arrow.target, out var position) && TryProjectToScreen(position + Vector3.up * settings.NpcWorldSpaceUiVerticalOffset, sourceCamera, headPosition, headRotation, clampToScreen: true, out var screenPoint))
			{
				Canvas componentInParent = rectTransform.GetComponentInParent<Canvas>();
				ApplyScreenPoint(rectTransform, componentInParent, sourceCamera, screenPoint);
			}
		}
	}

	private static bool TryProjectToScreen(Vector3 worldPosition, Camera sourceCamera, Vector3 headPosition, Quaternion headRotation, bool clampToScreen, out Vector2 screenPoint)
	{
		screenPoint = Vector2.zero;
		Vector3 vector = Quaternion.Inverse(headRotation) * (worldPosition - headPosition);
		if (vector.z <= 0.05f)
		{
			return false;
		}
		float num = ((sourceCamera == null) ? 60f : sourceCamera.fieldOfView);
		float num2 = ((sourceCamera == null || sourceCamera.aspect <= 0f) ? Mathf.Max(0.1f, (float)Screen.width / (float)Mathf.Max(1, Screen.height)) : sourceCamera.aspect);
		float num3 = Mathf.Tan(num * ((float)Math.PI / 180f) * 0.5f);
		if (num3 <= 0.001f)
		{
			return false;
		}
		float num4 = 0.5f + vector.x / (vector.z * num3 * num2) * 0.5f;
		float num5 = 0.5f + vector.y / (vector.z * num3) * 0.5f;
		if (clampToScreen)
		{
			num4 = Mathf.Clamp(num4, 0.05f, 0.95f);
			num5 = Mathf.Clamp(num5, 0.08f, 0.92f);
		}
		else if (num4 < -0.5f || num4 > 1.5f || num5 < -0.5f || num5 > 1.5f)
		{
			return false;
		}
		screenPoint = new Vector2(num4 * (float)Screen.width, num5 * (float)Screen.height);
		return true;
	}

	private static void ApplyScreenPoint(RectTransform rect, Canvas canvas, Camera sourceCamera, Vector2 screenPoint)
	{
		if (rect == null)
		{
			return;
		}
		if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
		{
			rect.position = new Vector3(screenPoint.x, screenPoint.y, rect.position.z);
			return;
		}
		RectTransform rectTransform = ((canvas.rootCanvas == null) ? null : canvas.rootCanvas.GetComponent<RectTransform>());
		Camera cam = ((canvas.worldCamera != null) ? canvas.worldCamera : sourceCamera);
		if (rectTransform != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(rectTransform, screenPoint, cam, out var worldPoint))
		{
			rect.position = worldPoint;
		}
	}

	private static bool TryGetAnchorPosition(NpcUiView view, out Vector3 position)
	{
		position = Vector3.zero;
		NpcComponentAccessor npcComponentAccessor = null;
		try
		{
			npcComponentAccessor = view.nca;
		}
		catch
		{
			npcComponentAccessor = null;
		}
		Transform transform = null;
		try
		{
			NpcAvatarComponent npcAvatarComponent = npcComponentAccessor?.AvatarComponent;
			transform = ((npcAvatarComponent == null) ? null : npcAvatarComponent.Head);
		}
		catch
		{
			transform = null;
		}
		if (transform != null)
		{
			position = transform.position;
			return true;
		}
		NpcController npcController = null;
		try
		{
			npcController = view.target;
		}
		catch
		{
			npcController = null;
		}
		Transform transform2 = null;
		try
		{
			transform2 = npcController?.EyePosition;
		}
		catch
		{
			transform2 = null;
		}
		if (transform2 != null)
		{
			position = transform2.position;
			return true;
		}
		Transform transform3 = null;
		try
		{
			transform3 = npcController?.Transform;
		}
		catch
		{
			transform3 = null;
		}
		if (transform3 != null)
		{
			position = transform3.position + Vector3.up * 1.75f;
			return true;
		}
		Transform transform4 = null;
		try
		{
			transform4 = npcComponentAccessor?.Transform;
		}
		catch
		{
			transform4 = null;
		}
		if (transform4 != null)
		{
			position = transform4.position + Vector3.up * 1.75f;
			return true;
		}
		return false;
	}

	private static bool TryGetAnchorPosition(NpcController target, out Vector3 position)
	{
		position = Vector3.zero;
		Transform transform = null;
		try
		{
			transform = target?.EyePosition;
		}
		catch
		{
			transform = null;
		}
		if (transform != null)
		{
			position = transform.position;
			return true;
		}
		Transform transform2 = null;
		try
		{
			transform2 = target?.Transform;
		}
		catch
		{
			transform2 = null;
		}
		if (transform2 != null)
		{
			position = transform2.position + Vector3.up * 1.75f;
			return true;
		}
		return false;
	}
}
