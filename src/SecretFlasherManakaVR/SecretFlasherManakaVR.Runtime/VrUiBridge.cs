using System;
using System.Collections.Generic;
using ExposureUnnoticed2.Object3D.IngameManager;
using ExposureUnnoticed2.Scripts.InGame;
using UnityEngine;
using UnityEngine.UI;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class VrUiBridge
{
	private enum HudRtKind
	{
		Face,
		Body
	}

	private sealed class FullscreenEffectCaptureSet
	{
		private sealed class TransformScaleState
		{
			private readonly Transform transform;

			private readonly Vector3 localScale;

			public TransformScaleState(Transform transform)
			{
				this.transform = transform;
				localScale = transform.localScale;
			}

			public void Restore()
			{
				if (transform != null)
				{
					transform.localScale = localScale;
				}
			}
		}

		private const float HeartBeatPanelScaleX = 0.7f;

		private const float HeartBeatPanelScaleY = 0.9f;

		private readonly List<GameObject> effectObjects = new List<GameObject>();

		private readonly List<GameObject> eyeMaskObjects = new List<GameObject>();

		private readonly List<GameObject> mainHudHiddenObjects = new List<GameObject>();

		private readonly List<GameObject> hiddenBranches = new List<GameObject>();

		private readonly List<GameObject> eyeMaskHiddenBranches = new List<GameObject>();

		private readonly HashSet<int> effectObjectIds = new HashSet<int>();

		private readonly HashSet<int> eyeMaskObjectIds = new HashSet<int>();

		private readonly HashSet<int> mainHudHiddenObjectIds = new HashSet<int>();

		private readonly HashSet<int> hiddenBranchIds = new HashSet<int>();

		private readonly HashSet<int> eyeMaskHiddenBranchIds = new HashSet<int>();

		private readonly HashSet<int> keptTransformIds = new HashSet<int>();

		private TransformScaleState heartBeatPanelScaleState;

		public RectTransform Root { get; }

		public List<GameObject> MainHudHiddenObjects => mainHudHiddenObjects;

		public List<GameObject> HiddenBranches => hiddenBranches;

		public List<GameObject> EyeMaskHiddenBranches => eyeMaskHiddenBranches;

		public bool IsValid
		{
			get
			{
				if (Root == null || Root.gameObject == null)
				{
					return false;
				}
				for (int num = effectObjects.Count - 1; num >= 0; num--)
				{
					GameObject gameObject = effectObjects[num];
					if (gameObject == null || gameObject.transform == null || !gameObject.transform.IsChildOf(Root.transform))
					{
						return false;
					}
				}
				for (int num2 = eyeMaskObjects.Count - 1; num2 >= 0; num2--)
				{
					GameObject gameObject2 = eyeMaskObjects[num2];
					if (gameObject2 == null || gameObject2.transform == null || !gameObject2.transform.IsChildOf(Root.transform))
					{
						return false;
					}
				}
				for (int num3 = mainHudHiddenObjects.Count - 1; num3 >= 0; num3--)
				{
					GameObject gameObject3 = mainHudHiddenObjects[num3];
					if (gameObject3 == null || gameObject3.transform == null || !gameObject3.transform.IsChildOf(Root.transform))
					{
						return false;
					}
				}
				for (int num4 = hiddenBranches.Count - 1; num4 >= 0; num4--)
				{
					GameObject gameObject4 = hiddenBranches[num4];
					if (gameObject4 == null || gameObject4.transform == null || !gameObject4.transform.IsChildOf(Root.transform))
					{
						return false;
					}
				}
				for (int num5 = eyeMaskHiddenBranches.Count - 1; num5 >= 0; num5--)
				{
					GameObject gameObject5 = eyeMaskHiddenBranches[num5];
					if (gameObject5 == null || gameObject5.transform == null || !gameObject5.transform.IsChildOf(Root.transform))
					{
						return false;
					}
				}
				return true;
			}
		}

		public bool HasRenderableEffect
		{
			get
			{
				for (int i = 0; i < effectObjects.Count; i++)
				{
					GameObject gameObject = effectObjects[i];
					if (gameObject != null && gameObject.activeInHierarchy && !IsCanvasGroupChainFullyTransparent(gameObject.transform))
					{
						return true;
					}
				}
				return false;
			}
		}

		public bool HasRenderableEyeMask
		{
			get
			{
				for (int i = 0; i < eyeMaskObjects.Count; i++)
				{
					GameObject gameObject = eyeMaskObjects[i];
					if (gameObject != null && gameObject.activeInHierarchy && !IsCanvasGroupChainFullyTransparent(gameObject.transform))
					{
						return true;
					}
				}
				return false;
			}
		}

		private FullscreenEffectCaptureSet(RectTransform root)
		{
			Root = root;
		}

		public static FullscreenEffectCaptureSet FromCanvas(Canvas canvas, RectTransform root)
		{
			if (canvas == null || canvas.name != "InGameCanvas")
			{
				return null;
			}
			if (root == null)
			{
				return null;
			}
			FullscreenEffectCaptureSet fullscreenEffectCaptureSet = new FullscreenEffectCaptureSet(root);
			InGameUiManager componentInParent = canvas.GetComponentInParent<InGameUiManager>();
			if (componentInParent != null)
			{
				fullscreenEffectCaptureSet.AddEyeMaskComponent(componentInParent.BlindVignette);
				fullscreenEffectCaptureSet.AddComponent(componentInParent.invisibleVignette);
				if (componentInParent.heartRatePanelView != null && componentInParent.heartRatePanelView.vignetteCanvas != null)
				{
					fullscreenEffectCaptureSet.Add(componentInParent.heartRatePanelView.vignetteCanvas.gameObject);
				}
			}
			fullscreenEffectCaptureSet.AddEyeMaskPath("BackLayer/BlindVignette");
			fullscreenEffectCaptureSet.AddPath("MiddleLayer/InvisibleVignette");
			fullscreenEffectCaptureSet.AddPath("MiddleLayer/InvisibleVignette/InvisibleVignette");
			fullscreenEffectCaptureSet.AddPath("MiddleLayer/HeartBeatPanel/Vignette");
			fullscreenEffectCaptureSet.AddPath("MiddleLayer/SlowAssistPanel/MainContents/Vignette");
			if (fullscreenEffectCaptureSet.effectObjects.Count == 0 && fullscreenEffectCaptureSet.eyeMaskObjects.Count == 0 && fullscreenEffectCaptureSet.mainHudHiddenObjects.Count == 0)
			{
				return null;
			}
			fullscreenEffectCaptureSet.ApplyHeartBeatPanelScale();
			fullscreenEffectCaptureSet.CacheHiddenBranches();
			fullscreenEffectCaptureSet.CacheEyeMaskHiddenBranches();
			return fullscreenEffectCaptureSet;
		}

		public void RestorePersistentChanges()
		{
			if (heartBeatPanelScaleState != null)
			{
				heartBeatPanelScaleState.Restore();
				heartBeatPanelScaleState = null;
			}
		}

		private void AddPath(string path)
		{
			if (!(Root == null))
			{
				Transform transform = Root.Find(path);
				if (transform != null)
				{
					Add(transform.gameObject);
				}
			}
		}

		private void Add(GameObject gameObject)
		{
			if (!(gameObject == null) && !(Root == null) && gameObject.transform.IsChildOf(Root.transform))
			{
				int instanceID = gameObject.GetInstanceID();
				if (!effectObjectIds.Contains(instanceID))
				{
					effectObjectIds.Add(instanceID);
					effectObjects.Add(gameObject);
					AddMainHudHidden(gameObject);
				}
			}
		}

		private void AddEyeMaskPath(string path)
		{
			if (!(Root == null))
			{
				Transform transform = Root.Find(path);
				if (transform != null)
				{
					AddEyeMask(transform.gameObject);
				}
			}
		}

		private void AddEyeMask(GameObject gameObject)
		{
			if (!(gameObject == null) && !(Root == null) && gameObject.transform.IsChildOf(Root.transform))
			{
				int instanceID = gameObject.GetInstanceID();
				if (!eyeMaskObjectIds.Contains(instanceID))
				{
					eyeMaskObjectIds.Add(instanceID);
					eyeMaskObjects.Add(gameObject);
					AddMainHudHidden(gameObject);
				}
			}
		}

		private void AddEyeMaskComponent(Component component)
		{
			if (component != null)
			{
				AddEyeMask(component.gameObject);
			}
		}

		private void AddComponent(Component component)
		{
			if (component != null)
			{
				Add(component.gameObject);
			}
		}

		private void AddMainHudHidden(GameObject gameObject)
		{
			if (!(gameObject == null) && !(Root == null) && gameObject.transform.IsChildOf(Root.transform))
			{
				int instanceID = gameObject.GetInstanceID();
				if (!mainHudHiddenObjectIds.Contains(instanceID))
				{
					mainHudHiddenObjectIds.Add(instanceID);
					mainHudHiddenObjects.Add(gameObject);
				}
			}
		}

		private void ApplyHeartBeatPanelScale()
		{
			if (!(Root == null) && heartBeatPanelScaleState == null)
			{
				Transform transform = Root.Find("MiddleLayer/HeartBeatPanel");
				if (!(transform == null))
				{
					heartBeatPanelScaleState = new TransformScaleState(transform);
					transform.localScale = new Vector3(0.7f, 0.9f, transform.localScale.z);
				}
			}
		}

		private void CacheHiddenBranches()
		{
			CacheHiddenBranchesFor(effectObjects, hiddenBranches, hiddenBranchIds);
		}

		private void CacheEyeMaskHiddenBranches()
		{
			CacheHiddenBranchesFor(eyeMaskObjects, eyeMaskHiddenBranches, eyeMaskHiddenBranchIds);
		}

		private void CacheHiddenBranchesFor(List<GameObject> keptObjects, List<GameObject> targetBranches, HashSet<int> targetBranchIds)
		{
			keptTransformIds.Clear();
			targetBranches.Clear();
			targetBranchIds.Clear();
			if (Root == null || keptObjects == null)
			{
				return;
			}
			for (int i = 0; i < keptObjects.Count; i++)
			{
				GameObject gameObject = keptObjects[i];
				if (!(gameObject == null))
				{
					Transform transform = gameObject.transform;
					while (transform != null && transform != Root.transform)
					{
						keptTransformIds.Add(transform.GetInstanceID());
						transform = transform.parent;
					}
				}
			}
			List<Transform> list = new List<Transform>();
			for (int j = 0; j < keptObjects.Count; j++)
			{
				AddKeptAncestors(keptObjects[j], list);
			}
			for (int k = 0; k < list.Count; k++)
			{
				AddHiddenSiblings(list[k], targetBranches, targetBranchIds);
			}
		}

		private void AddKeptAncestors(GameObject effect, List<Transform> keptAncestors)
		{
			if (!(effect == null) && !(Root == null))
			{
				Transform parent = effect.transform.parent;
				while (parent != null && parent != Root.transform)
				{
					AddUniqueTransform(keptAncestors, parent);
					parent = parent.parent;
				}
				AddUniqueTransform(keptAncestors, Root.transform);
			}
		}

		private static void AddUniqueTransform(List<Transform> transforms, Transform transform)
		{
			if (transform == null)
			{
				return;
			}
			for (int i = 0; i < transforms.Count; i++)
			{
				if (transforms[i] == transform)
				{
					return;
				}
			}
			transforms.Add(transform);
		}

		private void AddHiddenSiblings(Transform parent, List<GameObject> targetBranches, HashSet<int> targetBranchIds)
		{
			if (parent == null)
			{
				return;
			}
			for (int i = 0; i < parent.childCount; i++)
			{
				Transform child = parent.GetChild(i);
				if (!(child == null) && !keptTransformIds.Contains(child.GetInstanceID()))
				{
					AddHiddenBranch(child.gameObject, targetBranches, targetBranchIds);
				}
			}
		}

		private static void AddHiddenBranch(GameObject gameObject, List<GameObject> targetBranches, HashSet<int> targetBranchIds)
		{
			if (!(gameObject == null))
			{
				int instanceID = gameObject.GetInstanceID();
				if (!targetBranchIds.Contains(instanceID))
				{
					targetBranchIds.Add(instanceID);
					targetBranches.Add(gameObject);
				}
			}
		}

		public GraphicColorScope BoostHeartBeatVignetteAlpha(float boost)
		{
			if (boost <= 1.001f || Root == null)
			{
				return null;
			}
			Transform transform = Root.Find("MiddleLayer/HeartBeatPanel/Vignette");
			if (transform == null || !transform.gameObject.activeInHierarchy)
			{
				return null;
			}
			Graphic component = transform.GetComponent<Graphic>();
			if (component == null || !component.enabled)
			{
				return null;
			}
			GraphicColorScope graphicColorScope = new GraphicColorScope();
			graphicColorScope.BoostAlpha(component, boost);
			return graphicColorScope;
		}

		private static bool IsCanvasGroupChainFullyTransparent(Transform transform)
		{
			Transform transform2 = transform;
			while (transform2 != null)
			{
				CanvasGroup component = transform2.GetComponent<CanvasGroup>();
				if (component != null && component.alpha <= 0.001f)
				{
					return true;
				}
				transform2 = transform2.parent;
			}
			return false;
		}
	}

	private sealed class CanvasGroupAlphaScope
	{
		private readonly struct CanvasGroupState
		{
			private readonly CanvasGroup group;

			private readonly float alpha;

			public CanvasGroupState(CanvasGroup group)
			{
				this.group = group;
				alpha = group.alpha;
			}

			public void Restore()
			{
				if (group != null)
				{
					group.alpha = alpha;
				}
			}
		}

		private readonly List<CanvasGroupState> states = new List<CanvasGroupState>();

		private readonly HashSet<int> savedGroups = new HashSet<int>();

		public static CanvasGroupAlphaScope Hide(List<GameObject> objects)
		{
			CanvasGroupAlphaScope canvasGroupAlphaScope = new CanvasGroupAlphaScope();
			if (objects == null)
			{
				return canvasGroupAlphaScope;
			}
			for (int i = 0; i < objects.Count; i++)
			{
				canvasGroupAlphaScope.SetAlpha(objects[i], 0f);
			}
			return canvasGroupAlphaScope;
		}

		public void Restore()
		{
			for (int num = states.Count - 1; num >= 0; num--)
			{
				states[num].Restore();
			}
			states.Clear();
			savedGroups.Clear();
		}

		public void SetAlpha(GameObject gameObject, float alpha)
		{
			if (gameObject == null)
			{
				return;
			}
			CanvasGroup orAddCanvasGroup = GetOrAddCanvasGroup(gameObject);
			if (!(orAddCanvasGroup == null))
			{
				int instanceID = orAddCanvasGroup.GetInstanceID();
				if (!savedGroups.Contains(instanceID))
				{
					savedGroups.Add(instanceID);
					states.Add(new CanvasGroupState(orAddCanvasGroup));
				}
				orAddCanvasGroup.alpha = alpha;
			}
		}

		internal static CanvasGroup GetOrAddCanvasGroup(GameObject gameObject)
		{
			if (gameObject == null)
			{
				return null;
			}
			CanvasGroup component = gameObject.GetComponent<CanvasGroup>();
			if (!(component != null))
			{
				return gameObject.AddComponent<CanvasGroup>();
			}
			return component;
		}
	}

	private sealed class GraphicColorScope
	{
		private readonly struct GraphicColorState
		{
			private readonly Graphic graphic;

			private readonly Color color;

			public GraphicColorState(Graphic graphic)
			{
				this.graphic = graphic;
				color = graphic.color;
			}

			public void Restore()
			{
				if (graphic != null)
				{
					graphic.color = color;
				}
			}
		}

		private readonly List<GraphicColorState> states = new List<GraphicColorState>();

		private readonly HashSet<int> savedGraphics = new HashSet<int>();

		public void BoostAlpha(Graphic graphic, float boost)
		{
			if (!(graphic == null) && !(boost <= 1.001f))
			{
				int instanceID = graphic.GetInstanceID();
				if (!savedGraphics.Contains(instanceID))
				{
					savedGraphics.Add(instanceID);
					states.Add(new GraphicColorState(graphic));
				}
				Color color = graphic.color;
				color.a = Mathf.Clamp01(color.a * boost);
				graphic.color = color;
			}
		}

		public void Restore()
		{
			for (int num = states.Count - 1; num >= 0; num--)
			{
				states[num].Restore();
			}
			states.Clear();
			savedGraphics.Clear();
		}
	}

	private sealed class HudLayoutScope
	{
		private readonly struct RectState
		{
			private readonly RectTransform rect;

			private readonly Vector2 anchorMin;

			private readonly Vector2 anchorMax;

			private readonly Vector2 pivot;

			private readonly Vector2 anchoredPosition;

			private readonly Vector2 sizeDelta;

			private readonly Vector3 localScale;

			private readonly Quaternion localRotation;

			public RectState(RectTransform rect)
			{
				this.rect = rect;
				anchorMin = rect.anchorMin;
				anchorMax = rect.anchorMax;
				pivot = rect.pivot;
				anchoredPosition = rect.anchoredPosition;
				sizeDelta = rect.sizeDelta;
				localScale = rect.localScale;
				localRotation = rect.localRotation;
			}

			public void Restore()
			{
				if (!(rect == null))
				{
					rect.anchorMin = anchorMin;
					rect.anchorMax = anchorMax;
					rect.pivot = pivot;
					rect.anchoredPosition = anchoredPosition;
					rect.sizeDelta = sizeDelta;
					rect.localScale = localScale;
					rect.localRotation = localRotation;
				}
			}
		}

		private readonly struct ParentState
		{
			private readonly RectTransform rect;

			private readonly Transform parent;

			private readonly int siblingIndex;

			public ParentState(RectTransform rect)
			{
				this.rect = rect;
				parent = rect.parent;
				siblingIndex = rect.GetSiblingIndex();
			}

			public void Restore()
			{
				if (!(rect == null) && !(parent == null))
				{
					rect.SetParent(parent, worldPositionStays: false);
					rect.SetSiblingIndex(siblingIndex);
				}
			}
		}

		private readonly struct ActiveState
		{
			private readonly GameObject gameObject;

			private readonly bool activeSelf;

			public ActiveState(GameObject gameObject)
			{
				this.gameObject = gameObject;
				activeSelf = gameObject.activeSelf;
			}

			public void Restore()
			{
				if (gameObject != null)
				{
					gameObject.SetActive(activeSelf);
				}
			}
		}

		private readonly struct CanvasGroupState
		{
			private readonly CanvasGroup group;

			private readonly float alpha;

			public CanvasGroupState(CanvasGroup group)
			{
				this.group = group;
				alpha = group.alpha;
			}

			public void Restore()
			{
				if (group != null)
				{
					group.alpha = alpha;
				}
			}
		}

		private readonly struct GraphicEnabledState
		{
			private readonly Graphic graphic;

			private readonly bool enabled;

			public GraphicEnabledState(Graphic graphic)
			{
				this.graphic = graphic;
				enabled = graphic.enabled;
			}

			public void Restore()
			{
				if (graphic != null)
				{
					graphic.enabled = enabled;
				}
			}
		}

		private const float HudReferenceWidth = 2560f;

		private const float HudReferenceHeight = 1440f;

		private readonly VrRuntimeSettings settings;

		private readonly List<RectState> rectStates = new List<RectState>();

		private readonly List<ActiveState> activeStates = new List<ActiveState>();

		private readonly List<ParentState> parentStates = new List<ParentState>();

		private readonly List<CanvasGroupState> canvasGroupStates = new List<CanvasGroupState>();

		private readonly List<GraphicEnabledState> graphicEnabledStates = new List<GraphicEnabledState>();

		private readonly HashSet<int> savedRects = new HashSet<int>();

		private readonly HashSet<int> savedObjects = new HashSet<int>();

		private readonly HashSet<int> savedParents = new HashSet<int>();

		private readonly HashSet<int> savedCanvasGroups = new HashSet<int>();

		private readonly HashSet<int> savedGraphics = new HashSet<int>();

		public HudLayoutScope(VrRuntimeSettings settings)
		{
			this.settings = settings;
		}

		public void Apply(Canvas canvas)
		{
			if (canvas == null || canvas.name != "InGameCanvas")
			{
				return;
			}
			RectTransform component = canvas.GetComponent<RectTransform>();
			if (!(component == null))
			{
				InGameUiManager componentInParent = canvas.GetComponentInParent<InGameUiManager>();
				if (componentInParent != null)
				{
					UiOptionApplyer componentInParent2 = canvas.GetComponentInParent<UiOptionApplyer>();
					bool? activeInHierarchy = GetActiveInHierarchy((componentInParent2 == null) ? null : componentInParent2.playerInfoPanel);
					bool? visible = GetRenderableInHierarchy(component, "MiddleLayer/HeartBeatPanel/HeartRateInfoPanel") ?? GetActiveInHierarchy((componentInParent2 == null) ? null : componentInParent2.heartRatePanel) ?? activeInHierarchy;
					bool? activeInHierarchy2 = GetActiveInHierarchy((componentInParent2 == null) ? null : componentInParent2.ecstasyGauge);
					HideObject(componentInParent.shortcutSlotParent);
					HideObject(componentInParent.shortcutSlotParent2);
					HideObject(componentInParent.sexManualParent);
					HideObject(componentInParent.nomalManualParent);
					HideComponent(componentInParent.ingameUiManualView);
					HideComponent(componentInParent.ecstasyHeartIcon);
					RectTransform component2 = MovePathToRoot(component, "MiddleLayer/PlayerInfo/StaminaGauge", ReferencePointToRoot(component, 1135f, 1385f), null, 1f, 0f, preservePivot: true);
					RectTransform component3 = MovePathToRoot(component, "MiddleLayer/PlayerInfo/MoistureIcon", ReferencePointToRoot(component, 980f, 1412f), null, 0.56f, 0f, preservePivot: true);
					RectTransform component4 = MoveComponentToRoot(component, componentInParent.ecstasyGauge, ReferencePointToRoot(component, 700f, 1240f), null, 1.65f, 0f);
					RectTransform component5 = MovePathToRoot(component, "MiddleLayer/HeartBeatPanel/HeartRateInfoPanel", ReferencePointToRoot(component, 1595f, 1416f), null, 0.46f, 0f, preservePivot: true);
					SetTemporaryRenderable(component2, visible);
					SetTemporaryRenderable(component3, visible);
					SetTemporaryRenderable(component5, visible);
					SetTemporaryRenderable(component4, activeInHierarchy2);
					ApplySelfCameraRt(componentInParent.faceCameraImage, HudRtKind.Face);
					ApplySelfCameraRt(componentInParent.bodyCameraImage, HudRtKind.Body);
					ShiftPath(component, "MiddleLayer/Right/StatusInfo", GetStatusInfoOffset());
				}
				else
				{
					HideIfNameContains(component, "Shortcut");
					HideIfNameContains(component, "Manual");
					HideIfNameContains(component, "EcstasyHeart");
				}
			}
		}

		private static Vector2 ReferencePointToRoot(RectTransform root, float referenceX, float referenceY)
		{
			Rect rect = root.rect;
			float num = ((rect.width > 0f) ? rect.width : 1920f);
			float num2 = ((rect.height > 0f) ? rect.height : 1080f);
			return new Vector2(referenceX * num / 2560f, (0f - referenceY) * num2 / 1440f);
		}

		private void ApplySelfCameraRt(RawImage image, HudRtKind kind)
		{
			if (!(image == null) && !(image.gameObject == null) && image.gameObject.activeInHierarchy && image.enabled)
			{
				RectTransform rectTransform = image.rectTransform;
				if (!(rectTransform == null))
				{
					SaveRect(rectTransform);
					Vector2 configuredOffset = GetConfiguredOffset(kind);
					float configuredScale = GetConfiguredScale(kind);
					rectTransform.anchoredPosition += configuredOffset;
					rectTransform.localScale = ScaleVector(rectTransform.localScale, Mathf.Max(0.1f, configuredScale));
				}
			}
		}

		private void ShiftPath(RectTransform root, string path, Vector2 offset)
		{
			if (!(root == null))
			{
				Transform transform = root.Find(path);
				RectTransform rectTransform = ((transform == null) ? null : transform.GetComponent<RectTransform>());
				if (!(rectTransform == null))
				{
					SaveRect(rectTransform);
					rectTransform.anchoredPosition += offset;
				}
			}
		}

		private Vector2 GetStatusInfoOffset()
		{
			if (settings == null)
			{
				return new Vector2(-150f, 0f);
			}
			return new Vector2(settings.VrUiStatusInfoOffsetX, settings.VrUiStatusInfoOffsetY);
		}

		private Vector2 GetConfiguredOffset(HudRtKind kind)
		{
			if (settings == null)
			{
				return Vector2.zero;
			}
			if (kind != 0)
			{
				return new Vector2(settings.VrUiBodyRtOffsetX, settings.VrUiBodyRtOffsetY);
			}
			return new Vector2(settings.VrUiFaceRtOffsetX, settings.VrUiFaceRtOffsetY);
		}

		private float GetConfiguredScale(HudRtKind kind)
		{
			if (settings == null)
			{
				return 1f;
			}
			if (kind != 0)
			{
				return settings.VrUiBodyRtScale;
			}
			return settings.VrUiFaceRtScale;
		}

		private static Vector3 ScaleVector(Vector3 value, float scale)
		{
			return new Vector3(value.x * scale, value.y * scale, value.z);
		}

		public void Restore()
		{
			for (int num = graphicEnabledStates.Count - 1; num >= 0; num--)
			{
				graphicEnabledStates[num].Restore();
			}
			for (int num2 = canvasGroupStates.Count - 1; num2 >= 0; num2--)
			{
				canvasGroupStates[num2].Restore();
			}
			for (int num3 = parentStates.Count - 1; num3 >= 0; num3--)
			{
				parentStates[num3].Restore();
			}
			for (int num4 = rectStates.Count - 1; num4 >= 0; num4--)
			{
				rectStates[num4].Restore();
			}
			for (int num5 = activeStates.Count - 1; num5 >= 0; num5--)
			{
				activeStates[num5].Restore();
			}
			rectStates.Clear();
			activeStates.Clear();
			parentStates.Clear();
			canvasGroupStates.Clear();
			graphicEnabledStates.Clear();
			savedRects.Clear();
			savedObjects.Clear();
			savedParents.Clear();
			savedCanvasGroups.Clear();
			savedGraphics.Clear();
		}

		private void HidePath(RectTransform root, string path)
		{
			Transform transform = root.Find(path);
			if (transform != null)
			{
				HideObject(transform.gameObject);
			}
		}

		private void HideComponent(Component component)
		{
			if (component != null)
			{
				HideObject(component.gameObject);
			}
		}

		private void HideObject(GameObject gameObject)
		{
			if (!(gameObject == null))
			{
				SaveActive(gameObject);
				gameObject.SetActive(value: false);
			}
		}

		private static bool? GetActiveInHierarchy(GameObject? gameObject)
		{
			if (!(gameObject == null))
			{
				return gameObject.activeInHierarchy;
			}
			return null;
		}

		private static bool? GetRenderableInHierarchy(RectTransform root, string path)
		{
			if (root == null)
			{
				return null;
			}
			Transform transform = root.Find(path);
			if (transform == null || transform.gameObject == null)
			{
				return null;
			}
			return transform.gameObject.activeInHierarchy && !IsCanvasGroupChainTransparent(transform);
		}

		private static bool IsCanvasGroupChainTransparent(Transform transform)
		{
			Transform transform2 = transform;
			while (transform2 != null)
			{
				CanvasGroup component = transform2.GetComponent<CanvasGroup>();
				if (component != null && component.alpha <= 0.001f)
				{
					return true;
				}
				transform2 = transform2.parent;
			}
			return false;
		}

		private void SetTemporaryRenderable(Component? component, bool? visible)
		{
			if (!(component == null) && visible.HasValue)
			{
				SetTemporaryActive(component.gameObject, visible.Value);
				if (!visible.Value)
				{
					SetTemporaryAlpha(component.gameObject, 0f);
					SetTemporaryGraphicsEnabled(component.gameObject, enabled: false);
				}
			}
		}

		private void SetTemporaryActive(Component? component, bool? active)
		{
			if (!(component == null) && active.HasValue)
			{
				SetTemporaryActive(component.gameObject, active.Value);
			}
		}

		private void SetTemporaryActive(GameObject? gameObject, bool active)
		{
			if (!(gameObject == null) && gameObject.activeSelf != active)
			{
				SaveActive(gameObject);
				gameObject.SetActive(active);
			}
		}

		private void SetTemporaryAlpha(GameObject? gameObject, float alpha)
		{
			if (gameObject == null)
			{
				return;
			}
			CanvasGroup orAddCanvasGroup = CanvasGroupAlphaScope.GetOrAddCanvasGroup(gameObject);
			if (!(orAddCanvasGroup == null))
			{
				int instanceID = orAddCanvasGroup.GetInstanceID();
				if (!savedCanvasGroups.Contains(instanceID))
				{
					savedCanvasGroups.Add(instanceID);
					canvasGroupStates.Add(new CanvasGroupState(orAddCanvasGroup));
				}
				orAddCanvasGroup.alpha = alpha;
			}
		}

		private void SetTemporaryGraphicsEnabled(GameObject? gameObject, bool enabled)
		{
			if (gameObject == null)
			{
				return;
			}
			Graphic[] array = gameObject.GetComponentsInChildren<Graphic>(includeInactive: true);
			foreach (Graphic graphic in array)
			{
				if (!(graphic == null))
				{
					int instanceID = graphic.GetInstanceID();
					if (!savedGraphics.Contains(instanceID))
					{
						savedGraphics.Add(instanceID);
						graphicEnabledStates.Add(new GraphicEnabledState(graphic));
					}
					graphic.enabled = enabled;
				}
			}
		}

		private RectTransform? MoveComponentToRoot(RectTransform root, Component component, Vector2 anchoredPosition, Vector2? sizeDelta, float scale, float zRotation)
		{
			if (root == null || component == null)
			{
				return null;
			}
			RectTransform rectTransform = component.GetComponent<RectTransform>();
			if (rectTransform == null)
			{
				rectTransform = component.transform as RectTransform;
			}
			if (rectTransform == null)
			{
				return null;
			}
			SaveRect(rectTransform);
			SaveParent(rectTransform);
			rectTransform.SetParent(root, worldPositionStays: false);
			MoveRect(rectTransform, anchoredPosition, sizeDelta, scale, zRotation);
			return rectTransform;
		}

		private RectTransform? MovePathToRoot(RectTransform root, string path, Vector2 anchoredPosition, Vector2? sizeDelta, float scale, float zRotation)
		{
			return MovePathToRoot(root, path, anchoredPosition, sizeDelta, scale, zRotation, preservePivot: false);
		}

		private RectTransform? MovePathToRoot(RectTransform root, string path, Vector2 anchoredPosition, Vector2? sizeDelta, float scale, float zRotation, bool preservePivot)
		{
			if (root == null)
			{
				return null;
			}
			Transform transform = root.Find(path);
			RectTransform rectTransform = ((transform == null) ? null : transform.GetComponent<RectTransform>());
			if (rectTransform == null)
			{
				return null;
			}
			SaveRect(rectTransform);
			SaveParent(rectTransform);
			rectTransform.SetParent(root, worldPositionStays: false);
			MoveRect(rectTransform, anchoredPosition, sizeDelta, scale, zRotation, preservePivot);
			return rectTransform;
		}

		private void HideIfNameContains(RectTransform root, string keyword)
		{
			RectTransform[] array = root.GetComponentsInChildren<RectTransform>(includeInactive: true);
			foreach (RectTransform rectTransform in array)
			{
				if (!(rectTransform == null) && !(rectTransform == root) && !(rectTransform.gameObject == null) && (rectTransform.gameObject.name ?? string.Empty).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					HideObject(rectTransform.gameObject);
				}
			}
		}

		private void MovePath(RectTransform root, string path, Vector2 anchoredPosition, Vector2? sizeDelta, float scale)
		{
			Transform transform = root.Find(path);
			RectTransform rectTransform = ((transform == null) ? null : transform.GetComponent<RectTransform>());
			if (!(rectTransform == null))
			{
				MoveRect(rectTransform, anchoredPosition, sizeDelta, scale, 0f, preservePivot: false);
			}
		}

		private void MoveRect(RectTransform rect, Vector2 anchoredPosition, Vector2? sizeDelta, float scale, float zRotation)
		{
			MoveRect(rect, anchoredPosition, sizeDelta, scale, zRotation, preservePivot: false);
		}

		private void MoveRect(RectTransform rect, Vector2 anchoredPosition, Vector2? sizeDelta, float scale, float zRotation, bool preservePivot)
		{
			if (!(rect == null))
			{
				SaveRect(rect);
				rect.anchorMin = new Vector2(0f, 1f);
				rect.anchorMax = new Vector2(0f, 1f);
				if (!preservePivot)
				{
					rect.pivot = new Vector2(0f, 1f);
				}
				rect.anchoredPosition = anchoredPosition;
				rect.localRotation = Quaternion.Euler(0f, 0f, zRotation);
				if (scale > 0f)
				{
					rect.localScale = Vector3.one * scale;
				}
				if (sizeDelta.HasValue)
				{
					rect.sizeDelta = sizeDelta.Value;
				}
			}
		}

		private void SaveRect(RectTransform rect)
		{
			int instanceID = rect.GetInstanceID();
			if (!savedRects.Contains(instanceID))
			{
				savedRects.Add(instanceID);
				rectStates.Add(new RectState(rect));
			}
		}

		private void SaveParent(RectTransform rect)
		{
			int instanceID = rect.GetInstanceID();
			if (!savedParents.Contains(instanceID))
			{
				savedParents.Add(instanceID);
				parentStates.Add(new ParentState(rect));
			}
		}

		private void SaveActive(GameObject gameObject)
		{
			if (!(gameObject == null))
			{
				int instanceID = gameObject.GetInstanceID();
				if (!savedObjects.Contains(instanceID))
				{
					savedObjects.Add(instanceID);
					activeStates.Add(new ActiveState(gameObject));
				}
			}
		}
	}

	private sealed class CanvasCaptureState
	{
		private sealed class CustomMissionLayerTargetCache
		{
			public string Name { get; }

			public Transform? Target { get; set; }

			public bool NeedsLayerApply { get; set; }

			public CustomMissionLayerTargetCache(string name)
			{
				Name = name;
			}
		}

		private readonly Canvas canvas;

		private readonly RenderMode renderMode;

		private readonly Camera worldCamera;

		private readonly float planeDistance;

		private readonly CustomMissionLayerTargetCache[] customMissionLayerTargets;

		private Material? customMissionCameraPreviewMaterial;

		private float nextCustomMissionLayerTargetScanTime;

		private bool applied;

		public Canvas Canvas => canvas;

		public CanvasCaptureState(Canvas canvas)
		{
			this.canvas = canvas;
			renderMode = canvas.renderMode;
			worldCamera = canvas.worldCamera;
			planeDistance = canvas.planeDistance;
			customMissionLayerTargets = CreateCustomMissionLayerTargetCaches();
		}

		public void Apply(Camera captureCamera, bool enableCustomMissionCameraPreviewFix)
		{
			if (!(canvas == null) && !(captureCamera == null))
			{
				if (canvas.renderMode != RenderMode.ScreenSpaceCamera)
				{
					canvas.renderMode = RenderMode.ScreenSpaceCamera;
				}
				if (canvas.worldCamera != captureCamera)
				{
					canvas.worldCamera = captureCamera;
				}
				if (!Mathf.Approximately(canvas.planeDistance, 10f))
				{
					canvas.planeDistance = 10f;
				}
				if (string.Equals(canvas.name ?? string.Empty, "InGameCanvas", StringComparison.Ordinal))
				{
					ApplyCustomMissionUiCompatibility(enableCustomMissionCameraPreviewFix);
				}
				applied = true;
			}
		}

		private void ApplyCustomMissionUiCompatibility(bool enableCustomMissionCameraPreviewFix)
		{
			bool num = RefreshCustomMissionLayerTargets();
			NormalizeCachedCustomMissionPhoneSubtree(enableCustomMissionCameraPreviewFix);
			if (enableCustomMissionCameraPreviewFix)
			{
				ApplyCustomMissionCameraPreviewCompatibility();
			}
			if (!num)
			{
				return;
			}
			for (int i = 0; i < customMissionLayerTargets.Length; i++)
			{
				CustomMissionLayerTargetCache customMissionLayerTargetCache = customMissionLayerTargets[i];
				if (customMissionLayerTargetCache.NeedsLayerApply)
				{
					customMissionLayerTargetCache.NeedsLayerApply = false;
					Transform target = customMissionLayerTargetCache.Target;
					if (target == null || canvas == null || canvas.transform == null || !target.IsChildOf(canvas.transform))
					{
						customMissionLayerTargetCache.Target = null;
						nextCustomMissionLayerTargetScanTime = 0f;
					}
					else
					{
						ApplyCustomMissionLayoutCompatibility(customMissionLayerTargetCache.Name, target);
						ForceUiLayer(target, out var _);
					}
				}
			}
		}

		private bool RefreshCustomMissionLayerTargets()
		{
			if (canvas == null || canvas.transform == null)
			{
				ClearCustomMissionLayerTargets();
				return false;
			}
			bool flag = false;
			for (int i = 0; i < customMissionLayerTargets.Length; i++)
			{
				CustomMissionLayerTargetCache customMissionLayerTargetCache = customMissionLayerTargets[i];
				Transform target = customMissionLayerTargetCache.Target;
				if (target == null)
				{
					flag = true;
				}
				else if (!target.IsChildOf(canvas.transform))
				{
					customMissionLayerTargetCache.Target = null;
					customMissionLayerTargetCache.NeedsLayerApply = false;
					flag = true;
				}
			}
			if (!flag)
			{
				return false;
			}
			if (Time.unscaledTime < nextCustomMissionLayerTargetScanTime)
			{
				return false;
			}
			nextCustomMissionLayerTargetScanTime = Time.unscaledTime + 0.25f;
			CollectCustomMissionLayerTargets(canvas.transform);
			return HasCustomMissionLayerTargetPendingApply();
		}

		private void ClearCustomMissionLayerTargets()
		{
			for (int i = 0; i < customMissionLayerTargets.Length; i++)
			{
				customMissionLayerTargets[i].Target = null;
				customMissionLayerTargets[i].NeedsLayerApply = false;
			}
		}

		private bool HasCustomMissionLayerTargetPendingApply()
		{
			for (int i = 0; i < customMissionLayerTargets.Length; i++)
			{
				if (customMissionLayerTargets[i].NeedsLayerApply)
				{
					return true;
				}
			}
			return false;
		}

		private void NormalizeCachedCustomMissionPhoneSubtree(bool forceDynamicUiLayer)
		{
			Transform cachedCustomMissionLayerTarget = GetCachedCustomMissionLayerTarget("MyPhoneGUI");
			if (!(cachedCustomMissionLayerTarget == null))
			{
				NormalizeCustomMissionPhoneSubtree(cachedCustomMissionLayerTarget);
				if (forceDynamicUiLayer)
				{
					ForceUiLayer(cachedCustomMissionLayerTarget, out var _);
				}
			}
		}

		private void ApplyCustomMissionCameraPreviewCompatibility()
		{
			Transform cachedCustomMissionLayerTarget = GetCachedCustomMissionLayerTarget("MyPhoneGUI");
			if (cachedCustomMissionLayerTarget == null)
			{
				return;
			}
			RawImage[] array = cachedCustomMissionLayerTarget.GetComponentsInChildren<RawImage>(includeInactive: true);
			foreach (RawImage rawImage in array)
			{
				if (rawImage == null)
				{
					continue;
				}
				GameObject gameObject = rawImage.gameObject;
				if (gameObject == null || !string.Equals(gameObject.name ?? string.Empty, "Display", StringComparison.Ordinal))
				{
					continue;
				}
				Transform transform = FindAncestor(rawImage.transform, "CameraApp");
				if (!(transform == null) && !(transform.gameObject == null) && transform.gameObject.activeInHierarchy && rawImage.texture is RenderTexture renderTexture)
				{
					Material orCreateCustomMissionCameraPreviewMaterial = GetOrCreateCustomMissionCameraPreviewMaterial();
					if (orCreateCustomMissionCameraPreviewMaterial == null)
					{
						break;
					}
					RenderCustomMissionCameraPreview(renderTexture);
					orCreateCustomMissionCameraPreviewMaterial.mainTexture = renderTexture;
					if (rawImage.material != orCreateCustomMissionCameraPreviewMaterial)
					{
						rawImage.material = orCreateCustomMissionCameraPreviewMaterial;
					}
				}
			}
		}

		private void RenderCustomMissionCameraPreview(RenderTexture renderTexture)
		{
			if (renderTexture == null)
			{
				return;
			}
			Camera camera = FindCustomMissionCameraRenderingTo(renderTexture);
			if (!(camera == null))
			{
				if (!renderTexture.IsCreated())
				{
					renderTexture.Create();
				}
				if (camera.stereoTargetEye != 0)
				{
					camera.stereoTargetEye = StereoTargetEyeMask.None;
				}
				camera.Render();
			}
		}

		private static Transform? FindAncestor(Transform transform, string name)
		{
			Transform transform2 = transform;
			while (transform2 != null)
			{
				GameObject gameObject = transform2.gameObject;
				if (gameObject != null && string.Equals(gameObject.name ?? string.Empty, name, StringComparison.Ordinal))
				{
					return transform2;
				}
				transform2 = transform2.parent;
			}
			return null;
		}

		private static Camera? FindCustomMissionCameraRenderingTo(RenderTexture renderTexture)
		{
			if (renderTexture == null)
			{
				return null;
			}
			Camera[] array = UnityEngine.Object.FindObjectsOfType<Camera>();
			foreach (Camera camera in array)
			{
				if (camera != null && camera.targetTexture == renderTexture && ReflectionBlocker.IsCustomMissionSnapshotCamera(camera))
				{
					return camera;
				}
			}
			return null;
		}

		private Material? GetOrCreateCustomMissionCameraPreviewMaterial()
		{
			if (customMissionCameraPreviewMaterial != null)
			{
				return customMissionCameraPreviewMaterial;
			}
			Shader shader = Shader.Find("UI/Default");
			if (shader == null)
			{
				Plugin.Logger.LogWarning("UI/Default shader was not found; Custom Missions camera preview compatibility was not applied.");
				return null;
			}
			customMissionCameraPreviewMaterial = new Material(shader);
			customMissionCameraPreviewMaterial.name = "SecretFlasherManakaVR Custom Missions Camera Preview Material";
			return customMissionCameraPreviewMaterial;
		}

		private void CollectCustomMissionLayerTargets(Transform transform)
		{
			if (transform == null)
			{
				return;
			}
			GameObject gameObject = transform.gameObject;
			if (!(gameObject != null) || !TryCacheCustomMissionLayerTarget(gameObject.name, transform))
			{
				for (int i = 0; i < transform.childCount; i++)
				{
					CollectCustomMissionLayerTargets(transform.GetChild(i));
				}
			}
		}

		private bool TryCacheCustomMissionLayerTarget(string name, Transform transform)
		{
			for (int i = 0; i < customMissionLayerTargets.Length; i++)
			{
				CustomMissionLayerTargetCache customMissionLayerTargetCache = customMissionLayerTargets[i];
				if (string.Equals(name, customMissionLayerTargetCache.Name, StringComparison.Ordinal))
				{
					if (customMissionLayerTargetCache.Target == null)
					{
						customMissionLayerTargetCache.Target = transform;
						customMissionLayerTargetCache.NeedsLayerApply = true;
					}
					return true;
				}
			}
			return false;
		}

		private static void ApplyCustomMissionLayoutCompatibility(string name, Transform target)
		{
			if (!(target == null))
			{
				if (string.Equals(name, "MyPhoneGUI", StringComparison.Ordinal) || string.Equals(name, "BlackscreenRoot", StringComparison.Ordinal))
				{
					StretchRectTransformToParent(target);
				}
				else if (string.Equals(name, "MissionManagerGUI", StringComparison.Ordinal) || string.Equals(name, "MessengerNotify", StringComparison.Ordinal))
				{
					ResetUiTransformScaleAndRotation(target);
				}
			}
		}

		private static void StretchRectTransformToParent(Transform target)
		{
			RectTransform component = target.GetComponent<RectTransform>();
			if (!(component == null))
			{
				component.anchorMin = Vector2.zero;
				component.anchorMax = Vector2.one;
				component.offsetMin = Vector2.zero;
				component.offsetMax = Vector2.zero;
				component.pivot = new Vector2(0.5f, 0.5f);
				component.anchoredPosition = Vector2.zero;
				component.localRotation = Quaternion.identity;
				component.localScale = Vector3.one;
			}
		}

		private static void ResetUiTransformScaleAndRotation(Transform target)
		{
			target.localRotation = Quaternion.identity;
			target.localScale = Vector3.one;
		}

		private Transform? GetCachedCustomMissionLayerTarget(string name)
		{
			for (int i = 0; i < customMissionLayerTargets.Length; i++)
			{
				CustomMissionLayerTargetCache customMissionLayerTargetCache = customMissionLayerTargets[i];
				if (string.Equals(customMissionLayerTargetCache.Name, name, StringComparison.Ordinal))
				{
					return customMissionLayerTargetCache.Target;
				}
			}
			return null;
		}

		private static void NormalizeCustomMissionPhoneSubtree(Transform transform)
		{
			if (!(transform == null))
			{
				NormalizeCustomMissionPhoneTransform(transform);
				for (int i = 0; i < transform.childCount; i++)
				{
					NormalizeCustomMissionPhoneSubtree(transform.GetChild(i));
				}
			}
		}

		private static void NormalizeCustomMissionPhoneTransform(Transform transform)
		{
			if (!(transform == null) && !(transform.GetComponent<RectTransform>() == null))
			{
				transform.localRotation = Quaternion.identity;
				transform.localScale = Vector3.one;
			}
		}

		private static CustomMissionLayerTargetCache[] CreateCustomMissionLayerTargetCaches()
		{
			CustomMissionLayerTargetCache[] array = new CustomMissionLayerTargetCache[CustomMissionNestedUiObjectNames.Length];
			for (int i = 0; i < CustomMissionNestedUiObjectNames.Length; i++)
			{
				array[i] = new CustomMissionLayerTargetCache(CustomMissionNestedUiObjectNames[i]);
			}
			return array;
		}

		private static int ForceUiLayer(Transform transform, out int total)
		{
			total = 0;
			return ForceUiLayerRecursive(transform, ref total);
		}

		private static int ForceUiLayerRecursive(Transform transform, ref int total)
		{
			if (transform == null)
			{
				return 0;
			}
			int num = 0;
			GameObject gameObject = transform.gameObject;
			if (gameObject != null)
			{
				total++;
				if (gameObject.layer != 5)
				{
					gameObject.layer = 5;
					num++;
				}
			}
			for (int i = 0; i < transform.childCount; i++)
			{
				num += ForceUiLayerRecursive(transform.GetChild(i), ref total);
			}
			return num;
		}

		public void Restore()
		{
			if (!(canvas == null) && applied)
			{
				canvas.renderMode = renderMode;
				canvas.worldCamera = worldCamera;
				canvas.planeDistance = planeDistance;
				if (customMissionCameraPreviewMaterial != null)
				{
					UnityEngine.Object.Destroy(customMissionCameraPreviewMaterial);
					customMissionCameraPreviewMaterial = null;
				}
				applied = false;
			}
		}
	}

	internal const int VrUiOverlayLayer = 30;

	private const int UnityUiLayer = 5;

	private const int FallbackTextureWidth = 1920;

	private const int FallbackTextureHeight = 1080;

	private const string DefaultCapturedCanvasName = "InGameCanvas";

	private const float CustomMissionLayerTargetScanInterval = 0.25f;

	private static readonly string[] CustomMissionNestedUiObjectNames = new string[4] { "MyPhoneGUI", "MessengerNotify", "MissionManagerGUI", "BlackscreenRoot" };

	private readonly List<Canvas> activeCanvases = new List<Canvas>();

	private readonly List<CanvasCaptureState> capturedCanvasStates = new List<CanvasCaptureState>();

	private float nextScanTime;

	private int convertedLayerMask;

	private bool worldFixedPoseSet;

	private Vector3 worldFixedPosition;

	private Quaternion worldFixedRotation = Quaternion.identity;

	private Quaternion worldFixedFullscreenEffectRotation = Quaternion.identity;

	private Vector3 uiPosition;

	private Quaternion uiRotation = Quaternion.identity;

	private Vector3 fullscreenEffectPosition;

	private Quaternion fullscreenEffectRotation = Quaternion.identity;

	private GameObject root;

	private Camera captureCamera;

	private RenderTexture uiTexture;

	private RenderTexture fullscreenEffectTexture;

	private RenderTexture eyeMaskTexture;

	private GameObject panelObject;

	private GameObject fullscreenEffectPanelObject;

	private Material panelMaterial;

	private Material fullscreenEffectPanelMaterial;

	private Mesh fullscreenEffectMesh;

	private int textureWidth;

	private int textureHeight;

	private int fullscreenEffectMeshSignature;

	private Canvas fullscreenEffectCanvas;

	private RectTransform fullscreenEffectRoot;

	private FullscreenEffectCaptureSet fullscreenEffectCache;

	private bool fullscreenEffectCacheScanned;

	private bool eyeMaskOverlayVisible;

	private static bool currentPanelVisible;

	private static Vector3 currentPanelPosition;

	private static Quaternion currentPanelRotation = Quaternion.identity;

	private static Vector3 currentPanelScale = Vector3.one;

	private static int currentTextureWidth;

	private static int currentTextureHeight;

	public int ConvertedLayerMask => convertedLayerMask;

	public int ConvertedCanvasCount => activeCanvases.Count;

	public Texture EyeMaskOverlayTexture
	{
		get
		{
			if (!eyeMaskOverlayVisible)
			{
				return null;
			}
			return eyeMaskTexture;
		}
	}

	public VrUiBridge(IVrRuntimeLogger logger)
	{
	}

	public static bool TryRaycastCapturedScreen(Vector3 origin, Vector3 direction, out Vector2 screenPoint)
	{
		Vector3 hitPoint;
		return TryRaycastCapturedScreen(origin, direction, out screenPoint, out hitPoint);
	}

	public static bool TryRaycastCapturedScreen(Vector3 origin, Vector3 direction, out Vector2 screenPoint, out Vector3 hitPoint)
	{
		screenPoint = Vector2.zero;
		hitPoint = Vector3.zero;
		if (!currentPanelVisible || currentTextureWidth <= 0 || currentTextureHeight <= 0 || direction.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		Vector3 rhs = currentPanelRotation * Vector3.forward;
		float num = Vector3.Dot(direction.normalized, rhs);
		if (Mathf.Abs(num) <= 0.0001f)
		{
			return false;
		}
		float num2 = Vector3.Dot(currentPanelPosition - origin, rhs) / num;
		if (num2 < 0f)
		{
			return false;
		}
		Vector3 vector = origin + direction.normalized * num2;
		Vector3 vector2 = Matrix4x4.TRS(currentPanelPosition, currentPanelRotation, currentPanelScale).inverse.MultiplyPoint3x4(vector);
		if (vector2.x < -0.5f || vector2.x > 0.5f || vector2.y < -0.5f || vector2.y > 0.5f)
		{
			return false;
		}
		screenPoint = new Vector2((vector2.x + 0.5f) * (float)currentTextureWidth, (vector2.y + 0.5f) * (float)currentTextureHeight);
		hitPoint = vector;
		return true;
	}

	public static bool TryGetCapturedPanelPose(out Vector3 position, out Quaternion rotation, out Vector3 scale)
	{
		position = currentPanelPosition;
		rotation = currentPanelRotation;
		scale = currentPanelScale;
		if (currentPanelVisible && currentTextureWidth > 0)
		{
			return currentTextureHeight > 0;
		}
		return false;
	}

	public void Tick(VrRuntimeSettings settings, Camera sourceCamera, Vector3 headPosition, Quaternion headRotation)
	{
		if (settings == null || !settings.EnableVrUiBridge || !settings.ConvertOverlayCanvasToWorldSpace)
		{
			RestoreCapturedCanvases();
			activeCanvases.Clear();
			SetPanelVisible(visible: false);
			SetFullscreenEffectPanelVisible(visible: false);
			eyeMaskOverlayVisible = false;
			convertedLayerMask = 0;
		}
		else
		{
			EnsureCreated();
			UpdateAnchor(settings, sourceCamera, headPosition, headRotation);
			ScanCanvasesIfNeeded(settings);
			RenderUiToTexture(settings);
			ApplyPanelTransform(settings);
			convertedLayerMask = ((activeCanvases.Count != 0) ? 1073741824 : 0);
		}
	}

	public void OnSceneChanged(VrRuntimeSettings settings)
	{
		RestoreCapturedCanvases();
		activeCanvases.Clear();
		ClearFullscreenEffectCache();
		nextScanTime = 0f;
		worldFixedPoseSet = false;
		SetPanelVisible(visible: false);
		SetFullscreenEffectPanelVisible(visible: false);
		eyeMaskOverlayVisible = false;
		convertedLayerMask = 0;
	}

	public void Shutdown()
	{
		RestoreCapturedCanvases();
		activeCanvases.Clear();
		ClearFullscreenEffectCache();
		convertedLayerMask = 0;
		ReleaseTexture();
		ReleaseFullscreenEffectTexture();
		ReleaseEyeMaskTexture();
		if (panelMaterial != null)
		{
			UnityEngine.Object.Destroy(panelMaterial);
			panelMaterial = null;
		}
		if (fullscreenEffectPanelMaterial != null)
		{
			UnityEngine.Object.Destroy(fullscreenEffectPanelMaterial);
			fullscreenEffectPanelMaterial = null;
		}
		if (fullscreenEffectMesh != null)
		{
			UnityEngine.Object.Destroy(fullscreenEffectMesh);
			fullscreenEffectMesh = null;
		}
		if (root != null)
		{
			UnityEngine.Object.Destroy(root);
			root = null;
		}
		captureCamera = null;
		panelObject = null;
		fullscreenEffectPanelObject = null;
		worldFixedPoseSet = false;
	}

	private void EnsureCreated()
	{
		if (!(root != null))
		{
			root = new GameObject("SecretFlasherManakaVR UI Bridge");
			UnityEngine.Object.DontDestroyOnLoad(root);
			root.hideFlags = HideFlags.HideAndDontSave;
			GameObject gameObject = new GameObject("SecretFlasherManakaVR UI Capture Camera");
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(root.transform, worldPositionStays: false);
			captureCamera = gameObject.AddComponent<Camera>();
			captureCamera.enabled = false;
			captureCamera.clearFlags = CameraClearFlags.Color;
			captureCamera.backgroundColor = Color.clear;
			captureCamera.cullingMask = 32;
			captureCamera.orthographic = true;
			captureCamera.nearClipPlane = 0.01f;
			captureCamera.farClipPlane = 100f;
			captureCamera.stereoTargetEye = StereoTargetEyeMask.None;
			captureCamera.transform.position = new Vector3(0f, 0f, -10f);
			captureCamera.transform.rotation = Quaternion.identity;
			panelObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
			panelObject.name = "SecretFlasherManakaVR UI Texture Panel";
			panelObject.hideFlags = HideFlags.HideAndDontSave;
			panelObject.transform.SetParent(root.transform, worldPositionStays: false);
			panelObject.layer = 30;
			Collider component = panelObject.GetComponent<Collider>();
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			Renderer component2 = panelObject.GetComponent<Renderer>();
			panelMaterial = CreatePanelMaterial();
			component2.sharedMaterial = panelMaterial;
			fullscreenEffectPanelObject = new GameObject("SecretFlasherManakaVR Fullscreen Effect Curved Panel");
			fullscreenEffectPanelObject.hideFlags = HideFlags.HideAndDontSave;
			fullscreenEffectPanelObject.transform.SetParent(root.transform, worldPositionStays: false);
			fullscreenEffectPanelObject.layer = 30;
			MeshFilter meshFilter = fullscreenEffectPanelObject.AddComponent<MeshFilter>();
			MeshRenderer meshRenderer = fullscreenEffectPanelObject.AddComponent<MeshRenderer>();
			fullscreenEffectPanelMaterial = CreatePanelMaterial();
			fullscreenEffectPanelMaterial.name = "SecretFlasherManakaVR Fullscreen Effect Panel Material";
			fullscreenEffectPanelMaterial.renderQueue = 4001;
			meshRenderer.sharedMaterial = fullscreenEffectPanelMaterial;
			fullscreenEffectMesh = new Mesh();
			fullscreenEffectMesh.name = "SecretFlasherManakaVR Fullscreen Effect Curved Mesh";
			meshFilter.sharedMesh = fullscreenEffectMesh;
			SetPanelVisible(visible: false);
			SetFullscreenEffectPanelVisible(visible: false);
		}
	}

	private Material CreatePanelMaterial()
	{
		Shader shader = Shader.Find("Unlit/Transparent");
		if (shader == null)
		{
			shader = Shader.Find("Sprites/Default");
		}
		if (shader == null)
		{
			shader = Shader.Find("Unlit/Texture");
		}
		if (shader == null)
		{
			shader = Shader.Find("Diffuse");
		}
		if (shader == null)
		{
			throw new InvalidOperationException("No compatible shader found for VR UI panel material.");
		}
		Material material = new Material(shader);
		material.name = "SecretFlasherManakaVR UI Panel Material";
		material.renderQueue = 4000;
		material.SetInt("_Cull", 0);
		return material;
	}

	private void UpdateAnchor(VrRuntimeSettings settings, Camera sourceCamera, Vector3 headPosition, Quaternion headRotation)
	{
		Vector3 vector = headPosition;
		Quaternion quaternion = (settings.IgnoreHeadRollForVrUi ? RemoveRoll(headRotation) : headRotation);
		Quaternion quaternion2 = headRotation;
		if (settings.VrUiFollowMode == VrUiFollowMode.SourceCameraLocked && sourceCamera != null)
		{
			vector = sourceCamera.transform.position;
			quaternion = sourceCamera.transform.rotation;
			quaternion2 = sourceCamera.transform.rotation;
		}
		else if (settings.VrUiFollowMode == VrUiFollowMode.WorldFixed)
		{
			if (!worldFixedPoseSet)
			{
				worldFixedPosition = vector;
				worldFixedRotation = quaternion;
				worldFixedFullscreenEffectRotation = quaternion2;
				worldFixedPoseSet = true;
			}
			vector = worldFixedPosition;
			quaternion = worldFixedRotation;
			quaternion2 = worldFixedFullscreenEffectRotation;
		}
		Vector3 vector2 = Vector3.forward * settings.VrUiDistance + Vector3.up * settings.VrUiVerticalOffset;
		uiPosition = vector + quaternion * vector2;
		uiRotation = quaternion;
		fullscreenEffectPosition = vector + quaternion2 * vector2;
		fullscreenEffectRotation = quaternion2;
	}

	private static Quaternion RemoveRoll(Quaternion rotation)
	{
		Vector3 vector = rotation * Vector3.forward;
		if (vector.sqrMagnitude <= 1E-06f)
		{
			return Quaternion.identity;
		}
		vector.Normalize();
		Vector3 vector2 = Vector3.ProjectOnPlane(Vector3.up, vector);
		if (vector2.sqrMagnitude <= 1E-06f)
		{
			vector2 = Vector3.ProjectOnPlane(Vector3.forward, vector);
		}
		if (!(vector2.sqrMagnitude <= 1E-06f))
		{
			return Quaternion.LookRotation(vector, vector2.normalized);
		}
		return Quaternion.LookRotation(vector);
	}

	private void ScanCanvasesIfNeeded(VrRuntimeSettings settings)
	{
		if (Time.unscaledTime < nextScanTime)
		{
			RemoveInactiveCanvases();
			return;
		}
		nextScanTime = Time.unscaledTime + settings.VrUiMaxScanInterval;
		activeCanvases.Clear();
		string[] array = SplitKeywords(settings.VrUiCanvasNameWhitelist);
		string[] blacklist = SplitKeywords(settings.VrUiCanvasNameBlacklist);
		Canvas[] array2 = UnityEngine.Object.FindObjectsOfType<Canvas>();
		bool hasDefaultCanvas = array.Length == 0 && HasDefaultCapturedCanvas(array2, blacklist);
		if (array.Length == 0 && TryAddDefaultCapturedCanvas(blacklist))
		{
			SyncCapturedCanvasStates(settings.EnableCustomMissionCameraPreviewFix);
			ClearFullscreenEffectCacheIfInactive();
			return;
		}
		foreach (Canvas canvas in array2)
		{
			if (ShouldCapture(canvas, array, blacklist, hasDefaultCanvas))
			{
				activeCanvases.Add(canvas);
			}
		}
		SyncCapturedCanvasStates(settings.EnableCustomMissionCameraPreviewFix);
		ClearFullscreenEffectCacheIfInactive();
	}

	private bool TryAddDefaultCapturedCanvas(string[] blacklist)
	{
		Canvas canvas = FindDefaultCapturedCanvasFromInGameManager(blacklist);
		if (canvas == null)
		{
			return false;
		}
		activeCanvases.Add(canvas);
		return true;
	}

	private Canvas FindDefaultCapturedCanvasFromInGameManager(string[] blacklist)
	{
		InGameUiManager instance = InGameUiManager.Instance;
		if (instance == null)
		{
			return null;
		}
		Canvas defaultCapturedCanvas = GetDefaultCapturedCanvas(instance, blacklist);
		if (defaultCapturedCanvas != null)
		{
			return defaultCapturedCanvas;
		}
		defaultCapturedCanvas = GetDefaultCapturedCanvas(instance.middleCloneLayer, blacklist);
		if (defaultCapturedCanvas != null)
		{
			return defaultCapturedCanvas;
		}
		defaultCapturedCanvas = GetDefaultCapturedCanvas(instance.frontLayer, blacklist);
		if (defaultCapturedCanvas != null)
		{
			return defaultCapturedCanvas;
		}
		defaultCapturedCanvas = GetDefaultCapturedCanvas(instance.BackLayer, blacklist);
		if (defaultCapturedCanvas != null)
		{
			return defaultCapturedCanvas;
		}
		return GetDefaultCapturedCanvas(instance.BlindVignette, blacklist);
	}

	private Canvas GetDefaultCapturedCanvas(Component component, string[] blacklist)
	{
		if (component == null)
		{
			return null;
		}
		Canvas component2 = component.GetComponent<Canvas>();
		if (IsDefaultCapturedCanvas(component2, blacklist))
		{
			return component2;
		}
		component2 = component.GetComponentInParent<Canvas>();
		if (!IsDefaultCapturedCanvas(component2, blacklist))
		{
			return null;
		}
		return component2;
	}

	private bool IsDefaultCapturedCanvas(Canvas canvas, string[] blacklist)
	{
		if (IsCaptureCandidate(canvas, blacklist))
		{
			return string.Equals(canvas.name ?? string.Empty, "InGameCanvas", StringComparison.Ordinal);
		}
		return false;
	}

	private bool HasDefaultCapturedCanvas(Canvas[] canvases, string[] blacklist)
	{
		if (canvases == null)
		{
			return false;
		}
		foreach (Canvas canvas in canvases)
		{
			if (IsCaptureCandidate(canvas, blacklist) && string.Equals(canvas.name ?? string.Empty, "InGameCanvas", StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private void RemoveInactiveCanvases()
	{
		for (int num = activeCanvases.Count - 1; num >= 0; num--)
		{
			Canvas canvas = activeCanvases[num];
			if (canvas == null || canvas.gameObject == null || !canvas.gameObject.activeInHierarchy || !canvas.enabled)
			{
				RemoveCapturedCanvasState(canvas);
				if (canvas == fullscreenEffectCanvas)
				{
					ClearFullscreenEffectCache();
				}
				activeCanvases.RemoveAt(num);
			}
		}
	}

	private void SyncCapturedCanvasStates(bool enableCustomMissionCameraPreviewFix)
	{
		for (int num = capturedCanvasStates.Count - 1; num >= 0; num--)
		{
			Canvas canvas = capturedCanvasStates[num].Canvas;
			if (canvas == null || !activeCanvases.Contains(canvas))
			{
				capturedCanvasStates[num].Restore();
				capturedCanvasStates.RemoveAt(num);
			}
		}
		for (int i = 0; i < activeCanvases.Count; i++)
		{
			EnsureCanvasCaptured(activeCanvases[i], enableCustomMissionCameraPreviewFix);
		}
	}

	private void EnsureCanvasCaptured(Canvas canvas, bool enableCustomMissionCameraPreviewFix)
	{
		if (!(canvas == null) && !(captureCamera == null))
		{
			CanvasCaptureState canvasCaptureState = GetCapturedCanvasState(canvas);
			if (canvasCaptureState == null)
			{
				canvasCaptureState = new CanvasCaptureState(canvas);
				capturedCanvasStates.Add(canvasCaptureState);
			}
			canvasCaptureState.Apply(captureCamera, enableCustomMissionCameraPreviewFix);
		}
	}

	private CanvasCaptureState GetCapturedCanvasState(Canvas canvas)
	{
		for (int i = 0; i < capturedCanvasStates.Count; i++)
		{
			if (capturedCanvasStates[i].Canvas == canvas)
			{
				return capturedCanvasStates[i];
			}
		}
		return null;
	}

	private void RemoveCapturedCanvasState(Canvas canvas)
	{
		for (int num = capturedCanvasStates.Count - 1; num >= 0; num--)
		{
			if (capturedCanvasStates[num].Canvas == canvas)
			{
				capturedCanvasStates[num].Restore();
				capturedCanvasStates.RemoveAt(num);
			}
		}
	}

	private void RestoreCapturedCanvases()
	{
		for (int num = capturedCanvasStates.Count - 1; num >= 0; num--)
		{
			capturedCanvasStates[num].Restore();
		}
		capturedCanvasStates.Clear();
	}

	private bool ShouldCapture(Canvas canvas, string[] whitelist, string[] blacklist, bool hasDefaultCanvas)
	{
		if (!IsCaptureCandidate(canvas, blacklist))
		{
			return false;
		}
		string text = canvas.name ?? string.Empty;
		if (whitelist.Length != 0)
		{
			return MatchesAny(text, whitelist);
		}
		if (hasDefaultCanvas)
		{
			return string.Equals(text, "InGameCanvas", StringComparison.Ordinal);
		}
		return !IsUnityDebugCanvas(text);
	}

	private bool IsCaptureCandidate(Canvas canvas, string[] blacklist)
	{
		if (canvas == null || canvas.gameObject == null || !canvas.gameObject.activeInHierarchy || !canvas.enabled)
		{
			return false;
		}
		if (canvas.renderMode != 0 && canvas.renderMode != RenderMode.ScreenSpaceCamera)
		{
			return false;
		}
		if (canvas.rootCanvas != canvas)
		{
			return false;
		}
		if (root != null && canvas.transform.IsChildOf(root.transform))
		{
			return false;
		}
		return !MatchesAny(canvas.name ?? string.Empty, blacklist);
	}

	private static bool IsUnityDebugCanvas(string name)
	{
		if (!string.Equals(name, "DebugUICanvas", StringComparison.Ordinal))
		{
			return string.Equals(name, "DebugUIPersistentCanvas", StringComparison.Ordinal);
		}
		return true;
	}

	private void RenderUiToTexture(VrRuntimeSettings settings)
	{
		if (activeCanvases.Count == 0 || captureCamera == null)
		{
			SetPanelVisible(visible: false);
			SetFullscreenEffectPanelVisible(visible: false);
			eyeMaskOverlayVisible = false;
			return;
		}
		EnsureTexture();
		if (uiTexture == null)
		{
			SetPanelVisible(visible: false);
			SetFullscreenEffectPanelVisible(visible: false);
			eyeMaskOverlayVisible = false;
			return;
		}
		HudLayoutScope hudLayoutScope = new HudLayoutScope(settings);
		FullscreenEffectCaptureSet fullscreenEffectCaptureSet = null;
		try
		{
			captureCamera.targetTexture = uiTexture;
			captureCamera.aspect = (float)textureWidth / (float)textureHeight;
			captureCamera.orthographicSize = (float)textureHeight * 0.5f;
			captureCamera.clearFlags = CameraClearFlags.Color;
			captureCamera.backgroundColor = Color.clear;
			captureCamera.cullingMask = 32;
			for (int i = 0; i < activeCanvases.Count; i++)
			{
				Canvas canvas = activeCanvases[i];
				if (!(canvas == null))
				{
					EnsureCanvasCaptured(canvas, settings.EnableCustomMissionCameraPreviewFix);
					hudLayoutScope.Apply(canvas);
					if (fullscreenEffectCaptureSet == null && canvas.name == "InGameCanvas")
					{
						fullscreenEffectCaptureSet = GetFullscreenEffectCaptureSet(canvas);
					}
				}
			}
			RenderMainHudPass(fullscreenEffectCaptureSet);
			RenderFullscreenEffectPass(settings, fullscreenEffectCaptureSet);
			RenderEyeMaskOverlayPass(settings, fullscreenEffectCaptureSet);
			SetPanelVisible(visible: true);
		}
		catch (Exception)
		{
			SetPanelVisible(visible: false);
			SetFullscreenEffectPanelVisible(visible: false);
			eyeMaskOverlayVisible = false;
		}
		finally
		{
			hudLayoutScope.Restore();
		}
	}

	private void RenderMainHudPass(FullscreenEffectCaptureSet fullscreenEffects)
	{
		CanvasGroupAlphaScope canvasGroupAlphaScope = null;
		try
		{
			if (fullscreenEffects != null)
			{
				canvasGroupAlphaScope = CanvasGroupAlphaScope.Hide(fullscreenEffects.MainHudHiddenObjects);
			}
			captureCamera.targetTexture = uiTexture;
			captureCamera.Render();
		}
		finally
		{
			canvasGroupAlphaScope?.Restore();
		}
	}

	private void RenderFullscreenEffectPass(VrRuntimeSettings settings, FullscreenEffectCaptureSet fullscreenEffects)
	{
		if (settings == null || !settings.EnableVrFullscreenEffectLayer || fullscreenEffects == null || !fullscreenEffects.HasRenderableEffect)
		{
			SetFullscreenEffectPanelVisible(visible: false);
			return;
		}
		EnsureFullscreenEffectTexture();
		if (fullscreenEffectTexture == null)
		{
			SetFullscreenEffectPanelVisible(visible: false);
			return;
		}
		CanvasGroupAlphaScope canvasGroupAlphaScope = null;
		GraphicColorScope graphicColorScope = null;
		try
		{
			canvasGroupAlphaScope = CanvasGroupAlphaScope.Hide(fullscreenEffects.HiddenBranches);
			graphicColorScope = fullscreenEffects.BoostHeartBeatVignetteAlpha(settings.VrFullscreenEffectHeartBeatAlphaBoost);
			captureCamera.targetTexture = fullscreenEffectTexture;
			captureCamera.Render();
			if (fullscreenEffectPanelMaterial != null)
			{
				fullscreenEffectPanelMaterial.mainTexture = fullscreenEffectTexture;
			}
			SetFullscreenEffectPanelVisible(visible: true);
		}
		finally
		{
			graphicColorScope?.Restore();
			canvasGroupAlphaScope?.Restore();
			captureCamera.targetTexture = uiTexture;
		}
	}

	private void RenderEyeMaskOverlayPass(VrRuntimeSettings settings, FullscreenEffectCaptureSet fullscreenEffects)
	{
		if (settings == null || !settings.EnableVrFullscreenEffectLayer || fullscreenEffects == null || !fullscreenEffects.HasRenderableEyeMask)
		{
			eyeMaskOverlayVisible = false;
			return;
		}
		EnsureEyeMaskTexture();
		if (eyeMaskTexture == null)
		{
			eyeMaskOverlayVisible = false;
			return;
		}
		CanvasGroupAlphaScope canvasGroupAlphaScope = null;
		try
		{
			canvasGroupAlphaScope = CanvasGroupAlphaScope.Hide(fullscreenEffects.EyeMaskHiddenBranches);
			captureCamera.targetTexture = eyeMaskTexture;
			captureCamera.Render();
			eyeMaskOverlayVisible = true;
		}
		finally
		{
			canvasGroupAlphaScope?.Restore();
			captureCamera.targetTexture = uiTexture;
		}
	}

	private FullscreenEffectCaptureSet GetFullscreenEffectCaptureSet(Canvas canvas)
	{
		if (canvas == null || canvas.name != "InGameCanvas")
		{
			return null;
		}
		RectTransform component = canvas.GetComponent<RectTransform>();
		bool flag = fullscreenEffectCache != null && !fullscreenEffectCache.IsValid;
		if (!fullscreenEffectCacheScanned || fullscreenEffectCanvas != canvas || fullscreenEffectRoot != component || flag)
		{
			if (fullscreenEffectCache != null)
			{
				fullscreenEffectCache.RestorePersistentChanges();
			}
			fullscreenEffectCanvas = canvas;
			fullscreenEffectRoot = component;
			fullscreenEffectCache = FullscreenEffectCaptureSet.FromCanvas(canvas, component);
			fullscreenEffectCacheScanned = true;
		}
		return fullscreenEffectCache;
	}

	private void ClearFullscreenEffectCache()
	{
		if (fullscreenEffectCache != null)
		{
			fullscreenEffectCache.RestorePersistentChanges();
		}
		fullscreenEffectCanvas = null;
		fullscreenEffectRoot = null;
		fullscreenEffectCache = null;
		fullscreenEffectCacheScanned = false;
	}

	private void ClearFullscreenEffectCacheIfInactive()
	{
		if (fullscreenEffectCanvas == null)
		{
			ClearFullscreenEffectCache();
			return;
		}
		for (int i = 0; i < activeCanvases.Count; i++)
		{
			if (activeCanvases[i] == fullscreenEffectCanvas)
			{
				return;
			}
		}
		ClearFullscreenEffectCache();
	}

	private void EnsureTexture()
	{
		int num = Mathf.Clamp((Screen.width > 0) ? Screen.width : 1920, 640, 4096);
		int num2 = Mathf.Clamp((Screen.height > 0) ? Screen.height : 1080, 360, 4096);
		if (!(uiTexture != null) || textureWidth != num || textureHeight != num2)
		{
			ReleaseTexture();
			textureWidth = num;
			textureHeight = num2;
			uiTexture = new RenderTexture(num, num2, 24, RenderTextureFormat.ARGB32);
			uiTexture.name = "SecretFlasherManakaVR UI Capture Texture";
			uiTexture.useMipMap = false;
			uiTexture.autoGenerateMips = false;
			uiTexture.Create();
			if (panelMaterial != null)
			{
				panelMaterial.mainTexture = uiTexture;
			}
		}
	}

	private void EnsureFullscreenEffectTexture()
	{
		if (!(uiTexture == null) && (!(fullscreenEffectTexture != null) || fullscreenEffectTexture.width != textureWidth || fullscreenEffectTexture.height != textureHeight))
		{
			ReleaseFullscreenEffectTexture();
			fullscreenEffectTexture = new RenderTexture(textureWidth, textureHeight, 24, RenderTextureFormat.ARGB32);
			fullscreenEffectTexture.name = "SecretFlasherManakaVR Fullscreen Effect Capture Texture";
			fullscreenEffectTexture.useMipMap = false;
			fullscreenEffectTexture.autoGenerateMips = false;
			fullscreenEffectTexture.Create();
			if (fullscreenEffectPanelMaterial != null)
			{
				fullscreenEffectPanelMaterial.mainTexture = fullscreenEffectTexture;
			}
		}
	}

	private void EnsureEyeMaskTexture()
	{
		if (!(uiTexture == null) && (!(eyeMaskTexture != null) || eyeMaskTexture.width != textureWidth || eyeMaskTexture.height != textureHeight))
		{
			ReleaseEyeMaskTexture();
			eyeMaskTexture = new RenderTexture(textureWidth, textureHeight, 24, RenderTextureFormat.ARGB32);
			eyeMaskTexture.name = "SecretFlasherManakaVR Eye Mask Capture Texture";
			eyeMaskTexture.useMipMap = false;
			eyeMaskTexture.autoGenerateMips = false;
			eyeMaskTexture.Create();
		}
	}

	private void ReleaseTexture()
	{
		if (captureCamera != null)
		{
			captureCamera.targetTexture = null;
		}
		if (uiTexture != null)
		{
			uiTexture.Release();
			UnityEngine.Object.Destroy(uiTexture);
			uiTexture = null;
		}
		textureWidth = 0;
		textureHeight = 0;
	}

	private void ReleaseFullscreenEffectTexture()
	{
		if (captureCamera != null && captureCamera.targetTexture == fullscreenEffectTexture)
		{
			captureCamera.targetTexture = null;
		}
		if (fullscreenEffectTexture != null)
		{
			fullscreenEffectTexture.Release();
			UnityEngine.Object.Destroy(fullscreenEffectTexture);
			fullscreenEffectTexture = null;
		}
	}

	private void ReleaseEyeMaskTexture()
	{
		if (captureCamera != null && captureCamera.targetTexture == eyeMaskTexture)
		{
			captureCamera.targetTexture = null;
		}
		if (eyeMaskTexture != null)
		{
			eyeMaskTexture.Release();
			UnityEngine.Object.Destroy(eyeMaskTexture);
			eyeMaskTexture = null;
		}
		eyeMaskOverlayVisible = false;
	}

	private void ApplyPanelTransform(VrRuntimeSettings settings)
	{
		if (panelObject == null || uiTexture == null)
		{
			currentPanelVisible = false;
			return;
		}
		float num = ((textureHeight <= 0) ? 1.7777778f : ((float)textureWidth / (float)textureHeight));
		float num2 = Mathf.Max(0.01f, settings.VrUiPanelScale);
		float num3 = Mathf.Max(0.25f, settings.VrUiDistance * 1.35f) * num2;
		float num4 = num3 / num;
		float num5 = ((textureHeight <= 0) ? 0f : (settings.VrUiPanelPixelOffsetY / (float)textureHeight * num4));
		Vector3 position = uiPosition + uiRotation * (Vector3.up * num5);
		panelObject.transform.SetPositionAndRotation(position, uiRotation);
		panelObject.transform.localScale = new Vector3(num3, num4, 1f);
		panelObject.layer = 30;
		currentPanelPosition = position;
		currentPanelRotation = uiRotation;
		currentPanelScale = panelObject.transform.localScale;
		currentTextureWidth = textureWidth;
		currentTextureHeight = textureHeight;
		ApplyFullscreenEffectPanelTransform(settings, num3, num4, num5);
	}

	private void ApplyFullscreenEffectPanelTransform(VrRuntimeSettings settings, float baseWidth, float baseHeight, float pixelOffsetY)
	{
		if (!(fullscreenEffectPanelObject == null) && !(fullscreenEffectTexture == null) && settings != null)
		{
			float num = Mathf.Max(0.01f, settings.VrFullscreenEffectPanelScale);
			float x = baseWidth * num;
			float y = baseHeight * num;
			float vrFullscreenEffectDepthOffset = settings.VrFullscreenEffectDepthOffset;
			Vector3 position = fullscreenEffectPosition + fullscreenEffectRotation * (Vector3.up * pixelOffsetY) + fullscreenEffectRotation * (Vector3.back * vrFullscreenEffectDepthOffset);
			fullscreenEffectPanelObject.transform.SetPositionAndRotation(position, fullscreenEffectRotation);
			fullscreenEffectPanelObject.transform.localScale = new Vector3(x, y, 1f);
			fullscreenEffectPanelObject.layer = 30;
			UpdateFullscreenEffectMesh(settings.VrFullscreenEffectCurveDegrees);
		}
	}

	private void UpdateFullscreenEffectMesh(float curveDegrees)
	{
		if (fullscreenEffectMesh == null)
		{
			return;
		}
		int num = Mathf.RoundToInt(curveDegrees * 100f);
		if (fullscreenEffectMeshSignature == num && fullscreenEffectMesh.vertexCount > 0)
		{
			return;
		}
		fullscreenEffectMeshSignature = num;
		Vector3[] array = new Vector3[66];
		Vector2[] array2 = new Vector2[array.Length];
		int[] array3 = new int[192];
		float num2 = (float)Math.PI / 180f * Mathf.Max(0f, curveDegrees) * 0.5f;
		float num3 = Mathf.Sin(Mathf.Max(0.0001f, num2));
		for (int i = 0; i <= 1; i++)
		{
			float num4 = (float)i / 1f;
			float y = num4 - 0.5f;
			for (int j = 0; j <= 32; j++)
			{
				float num5 = (float)j / 32f;
				float num6 = num5 * 2f - 1f;
				float x;
				float z;
				if (num2 <= 0.0001f)
				{
					x = num6 * 0.5f;
					z = 0f;
				}
				else
				{
					float f = num6 * num2;
					x = Mathf.Sin(f) / num3 * 0.5f;
					z = (0f - (1f - Mathf.Cos(f))) / Mathf.Max(0.0001f, 1f - Mathf.Cos(num2)) * 0.12f;
				}
				int num7 = i * 33 + j;
				array[num7] = new Vector3(x, y, z);
				array2[num7] = new Vector2(num5, num4);
			}
		}
		int num8 = 0;
		for (int k = 0; k < 1; k++)
		{
			for (int l = 0; l < 32; l++)
			{
				int num9 = k * 33 + l;
				int num10 = num9 + 1;
				int num11 = num9 + 32 + 1;
				int num12 = num11 + 1;
				array3[num8++] = num9;
				array3[num8++] = num11;
				array3[num8++] = num10;
				array3[num8++] = num10;
				array3[num8++] = num11;
				array3[num8++] = num12;
			}
		}
		fullscreenEffectMesh.Clear();
		fullscreenEffectMesh.vertices = array;
		fullscreenEffectMesh.uv = array2;
		fullscreenEffectMesh.triangles = array3;
		fullscreenEffectMesh.RecalculateBounds();
		fullscreenEffectMesh.RecalculateNormals();
	}

	private void SetPanelVisible(bool visible)
	{
		if (panelObject != null && panelObject.activeSelf != visible)
		{
			panelObject.SetActive(visible);
		}
		currentPanelVisible = visible && panelObject != null && textureWidth > 0 && textureHeight > 0;
	}

	private void SetFullscreenEffectPanelVisible(bool visible)
	{
		if (fullscreenEffectPanelObject != null && fullscreenEffectPanelObject.activeSelf != visible)
		{
			fullscreenEffectPanelObject.SetActive(visible);
		}
	}

	private static string[] SplitKeywords(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return Array.Empty<string>();
		}
		string[] array = value.Split(',');
		List<string> list = new List<string>();
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0)
			{
				list.Add(text);
			}
		}
		return list.ToArray();
	}

	private static bool MatchesAny(string name, string[] keywords)
	{
		for (int i = 0; i < keywords.Length; i++)
		{
			if (name.IndexOf(keywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}
}
