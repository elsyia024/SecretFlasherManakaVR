using System;
using SecretFlasherManakaVR.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3ModeStatusOverlay
{
	private GameObject? canvasObject;

	private RectTransform? canvasRect;

	private Text? label;

	private bool creationFailed;

	private Quest3ControllerMode displayedMode;

	private bool hasDisplayedMode;

	public void Tick(Quest3VirtualInputState state)
	{
		if (state.IsCursorMode || !VrUiBridge.TryGetCapturedPanelPose(out var position, out var rotation, out var scale))
		{
			SetVisible(visible: false);
			return;
		}
		EnsureCreated();
		if (!(canvasObject == null) && !(canvasRect == null) && !(label == null))
		{
			if (!hasDisplayedMode || displayedMode != state.ControllerMode)
			{
				displayedMode = state.ControllerMode;
				hasDisplayedMode = true;
				label.text = ModeLabel(state.ControllerMode);
			}
			float num = Mathf.Max(0.01f, scale.x);
			float num2 = Mathf.Max(0.01f, scale.y);
			Vector3 vector = rotation * Vector3.forward;
			canvasObject.transform.SetPositionAndRotation(position - vector * 0.025f, rotation);
			float num3 = num / 1000f;
			float num4 = num2 / Mathf.Max(0.0001f, num3);
			canvasObject.transform.localScale = Vector3.one * num3;
			canvasRect.sizeDelta = new Vector2(1000f, num4);
			float num5 = 35f;
			RectTransform rectTransform = label.rectTransform;
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.zero;
			rectTransform.pivot = Vector2.zero;
			rectTransform.anchoredPosition = new Vector2(num5, num5);
			rectTransform.sizeDelta = new Vector2(450f, num4 * 0.08f);
			label.fontSize = Mathf.Clamp(Mathf.RoundToInt(num4 * 0.035f), 18, 64);
			SetVisible(visible: true);
		}
	}

	public void Shutdown()
	{
		if (!(canvasObject == null))
		{
			UnityEngine.Object.Destroy(canvasObject);
			canvasObject = null;
			canvasRect = null;
			label = null;
			hasDisplayedMode = false;
		}
	}

	private void EnsureCreated()
	{
		if (label != null || creationFailed)
		{
			return;
		}
		try
		{
			canvasObject = new GameObject("SecretFlasherManakaVR.Quest3ModeStatusCanvas");
			UnityEngine.Object.DontDestroyOnLoad(canvasObject);
			canvasObject.hideFlags = HideFlags.DontSave;
			canvasObject.layer = 30;
			canvasRect = canvasObject.AddComponent<RectTransform>();
			Canvas canvas = canvasObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.WorldSpace;
			canvas.overrideSorting = true;
			canvas.sortingOrder = 1100;
			GameObject gameObject = new GameObject("Mode Label");
			gameObject.hideFlags = HideFlags.DontSave;
			gameObject.layer = 30;
			gameObject.transform.SetParent(canvasObject.transform, worldPositionStays: false);
			label = gameObject.AddComponent<Text>();
			label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
			label.alignment = TextAnchor.LowerLeft;
			label.color = Color.black;
			label.horizontalOverflow = HorizontalWrapMode.Overflow;
			label.verticalOverflow = VerticalWrapMode.Overflow;
			label.raycastTarget = false;
			label.text = string.Empty;
			CanvasRenderer component = gameObject.GetComponent<CanvasRenderer>();
			if (component != null)
			{
				component.cullTransparentMesh = false;
			}
			SetVisible(visible: false);
		}
		catch (Exception)
		{
			creationFailed = true;
		}
	}

	private void SetVisible(bool visible)
	{
		if (canvasObject != null && canvasObject.activeSelf != visible)
		{
			canvasObject.SetActive(visible);
		}
	}

	private static string ModeLabel(Quest3ControllerMode mode)
	{
		return mode switch
		{
			Quest3ControllerMode.Mode1 => "action14 mode", 
			Quest3ControllerMode.Mode2 => "action58 mode", 
			_ => "normal mode", 
		};
	}
}
