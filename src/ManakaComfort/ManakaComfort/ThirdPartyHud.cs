using System;
using System.Collections.Generic;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using SecretFlasherManakaVR.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.Runtime.VrUiBridge), "RenderMainHudPass")]
internal static class ThirdPartyHud
{
	internal sealed class CaptureState
	{
		internal List<(GameObject, int)> Layers;

		internal readonly List<(RectTransform Root, Transform Parent, int Index, Vector3 Position, Quaternion Rotation, Vector3 Scale, Vector2 Size)> Layout = new List<(RectTransform, Transform, int, Vector3, Quaternion, Vector3, Vector2)>(2);
	}

	private static readonly string[] MissionNames = new string[2] { "CustomMissionGUI", "MissionManagerGUI" };

	private static readonly GameObject[] MissionRoots = new GameObject[2];

	private static Canvas lastCanvas;

	private static float nextScan;

	private static bool warned;

	internal static void Prefix(List<Canvas> ___activeCanvases, out CaptureState __state)
	{
		__state = null;
		try
		{
			Canvas canvas = null;
			foreach (Canvas ___activeCanvase in ___activeCanvases)
			{
				if (___activeCanvase != null && ___activeCanvase.name == "InGameCanvas")
				{
					canvas = ___activeCanvase;
					break;
				}
			}
			if (canvas == null)
			{
				return;
			}
			if (canvas != lastCanvas)
			{
				lastCanvas = canvas;
				nextScan = 0f;
				Array.Clear(MissionRoots, 0, MissionRoots.Length);
			}
			if (Time.unscaledTime >= nextScan)
			{
				nextScan = Time.unscaledTime + 0.25f;
				for (int i = 0; i < MissionRoots.Length; i++)
				{
					if (MissionRoots[i] == null || !MissionRoots[i].transform.IsChildOf(canvas.transform))
					{
						MissionRoots[i] = GameObject.Find(MissionNames[i]);
					}
				}
			}
			GameObject[] missionRoots = MissionRoots;
			foreach (GameObject gameObject in missionRoots)
			{
				if (gameObject != null && gameObject.activeInHierarchy && gameObject.transform.IsChildOf(canvas.transform))
				{
					if (__state == null)
					{
						__state = new CaptureState();
					}
					Promote(gameObject.transform, ref __state.Layers);
				}
			}
			if (__state != null)
			{
				EnlargeMissions(canvas.GetComponent<RectTransform>(), __state);
			}
			SkillPanel.Show(canvas);
		}
		catch (Exception ex)
		{
			if (!warned)
			{
				warned = true;
				ManualLogSource logger = Comfort.Logger;
				bool isEnabled;
				BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(17, 1, out isEnabled);
				if (isEnabled)
				{
					bepInExWarningLogInterpolatedStringHandler.AppendLiteral("Third-party HUD: ");
					bepInExWarningLogInterpolatedStringHandler.AppendFormatted(ex.GetBaseException().Message);
				}
				logger.LogWarning(bepInExWarningLogInterpolatedStringHandler);
			}
		}
	}

	private static bool IsInHud(GameObject root, RectTransform hud)
	{
		if (root != null && root.activeInHierarchy)
		{
			return root.transform.IsChildOf(hud);
		}
		return false;
	}

	private static Rect Measure(Transform root, RectTransform hud)
	{
		Vector2 lhs = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
		Vector2 lhs2 = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
		for (int i = 0; i < root.childCount; i++)
		{
			Transform child = root.GetChild(i);
			RectTransform component = (child.Find("Background") ?? child).GetComponent<RectTransform>();
			if (component == null || !component.gameObject.activeInHierarchy)
			{
				continue;
			}
			Rect rect = component.rect;
			if (!(rect.width <= 0f) && !(rect.height <= 0f))
			{
				for (int j = 0; j < 4; j++)
				{
					Vector3 vector = hud.InverseTransformPoint(component.TransformPoint(new Vector3(((j & 1) == 0) ? rect.xMin : rect.xMax, ((j & 2) == 0) ? rect.yMin : rect.yMax, 0f)));
					lhs = Vector2.Min(lhs, new Vector2(vector.x, vector.y));
					lhs2 = Vector2.Max(lhs2, new Vector2(vector.x, vector.y));
				}
			}
		}
		if (!(lhs2.x > lhs.x) || !(lhs2.y > lhs.y))
		{
			return default(Rect);
		}
		return Rect.MinMaxRect(lhs.x, lhs.y, lhs2.x, lhs2.y);
	}

	private static void EnlargeMissions(RectTransform hud, CaptureState state)
	{
		if (hud == null)
		{
			return;
		}
		Rect rect = hud.rect;
		float gap;
		float factor;
		float right;
		float top;
		if (!(rect.width <= 0f) && !(rect.height <= 0f))
		{
			Rect bounds2 = (IsInHud(MissionRoots[0], hud) ? Measure(MissionRoots[0].transform, hud) : default(Rect));
			Rect bounds3 = (IsInHud(MissionRoots[1], hud) ? Measure(MissionRoots[1].transform, hud) : default(Rect));
			float num = Mathf.Max(bounds2.width, bounds3.width);
			float num2 = bounds2.height + bounds3.height;
			if (!(num <= 0.01f) && !(num2 <= 0.01f))
			{
				gap = ((bounds2.width > 0f && bounds3.width > 0f) ? (rect.height * 0.012f) : 0f);
				factor = Mathf.Min((float)HudTuning.Read(3) * 0.01f, Mathf.Min(rect.width * 0.45f / num, (rect.height * 0.54f - gap) / num2));
				right = Mathf.Lerp(rect.xMin + rect.width * 0.03f + num * factor, rect.xMax - rect.width * 0.03f, (float)HudTuning.Read(4) * 0.01f);
				top = Mathf.Lerp(rect.yMin + rect.height * 0.03f + num2 * factor + gap, rect.yMax - rect.height * 0.03f, (float)HudTuning.Read(5) * 0.01f);
				Place(MissionRoots[0], bounds2);
				Place(MissionRoots[1], bounds3);
			}
		}
		void Place(GameObject go, Rect bounds)
		{
			if (!(bounds.width <= 0f))
			{
				RectTransform component = go.GetComponent<RectTransform>();
				if (!(component == null))
				{
					state.Layout.Add((component, component.parent, component.GetSiblingIndex(), component.localPosition, component.localRotation, component.localScale, component.sizeDelta));
					if (HasMaskAncestor(component.parent, hud))
					{
						Vector2 size = component.rect.size;
						component.SetParent(hud, worldPositionStays: true);
						component.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
						component.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
						bounds = Measure(component, hud);
						if (bounds.width <= 0f)
						{
							return;
						}
					}
					Vector3 vector = hud.InverseTransformPoint(component.position);
					float x = right - (bounds.xMax - vector.x) * factor;
					float y = top - (bounds.yMax - vector.y) * factor;
					Vector3 localScale = component.localScale;
					component.localScale = new Vector3(localScale.x * factor, localScale.y * factor, localScale.z);
					component.position = hud.TransformPoint(new Vector3(x, y, vector.z));
					top -= bounds.height * factor + gap;
				}
			}
		}
	}

	private static bool HasMaskAncestor(Transform parent, Transform hud)
	{
		Transform transform = parent;
		while (transform != null && transform != hud)
		{
			Mask component = transform.GetComponent<Mask>();
			RectMask2D component2 = transform.GetComponent<RectMask2D>();
			if ((component != null && component.isActiveAndEnabled) || (component2 != null && component2.isActiveAndEnabled))
			{
				return true;
			}
			transform = transform.parent;
		}
		return false;
	}

	private static void Promote(Transform node, ref List<(GameObject, int)> changed)
	{
		GameObject gameObject = node.gameObject;
		if (gameObject.layer != 5)
		{
			(changed ?? (changed = new List<(GameObject, int)>())).Add((gameObject, gameObject.layer));
			gameObject.layer = 5;
		}
		for (int i = 0; i < node.childCount; i++)
		{
			Transform child = node.GetChild(i);
			if (child.gameObject.activeSelf)
			{
				Promote(child, ref changed);
			}
		}
	}

	internal static Exception Finalizer(Exception __exception, CaptureState __state)
	{
		if (__state != null)
		{
			for (int num = __state.Layout.Count - 1; num >= 0; num--)
			{
				var (rectTransform, transform, siblingIndex, localPosition, localRotation, localScale, sizeDelta) = __state.Layout[num];
				if (!(rectTransform == null))
				{
					if (rectTransform.parent != transform)
					{
						rectTransform.SetParent(transform, worldPositionStays: false);
						rectTransform.SetSiblingIndex(siblingIndex);
					}
					rectTransform.sizeDelta = sizeDelta;
					rectTransform.localPosition = localPosition;
					rectTransform.localRotation = localRotation;
					rectTransform.localScale = localScale;
				}
			}
			if (__state.Layers != null)
			{
				foreach (var (gameObject, layer) in __state.Layers)
				{
					if (gameObject != null)
					{
						gameObject.layer = layer;
					}
				}
			}
		}
		SkillPanel.Hide();
		return __exception;
	}
}
