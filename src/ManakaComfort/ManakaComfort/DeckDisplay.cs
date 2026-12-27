using SecretFlasherManakaVR.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ManakaComfort;

internal static class DeckDisplay
{
	private static GameObject root;

	private static TextMeshProUGUI text;

	private static string last;

	private static void Build()
	{
		root = new GameObject("Manaka PICO actions");
		Object.DontDestroyOnLoad(root);
		root.layer = 30;
		RectTransform rectTransform = root.AddComponent<RectTransform>();
		rectTransform.sizeDelta = new Vector2(580f, 410f);
		Canvas canvas = root.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.WorldSpace;
		canvas.overrideSorting = true;
		canvas.sortingOrder = 1200;
		Image image = root.AddComponent<Image>();
		image.color = new Color(0.04f, 0.06f, 0.07f, 0.94f);
		image.raycastTarget = false;
		GameObject obj = new GameObject("Actions")
		{
			layer = 30
		};
		RectTransform rectTransform2 = obj.AddComponent<RectTransform>();
		rectTransform2.SetParent(rectTransform, worldPositionStays: false);
		rectTransform2.anchorMin = Vector2.zero;
		rectTransform2.anchorMax = Vector2.one;
		rectTransform2.offsetMin = new Vector2(24f, 12f);
		rectTransform2.offsetMax = new Vector2(-22f, -12f);
		text = obj.AddComponent<TextMeshProUGUI>();
		foreach (TMP_FontAsset item in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
		{
			if (item != null && item.name.Contains("SC"))
			{
				text.font = item;
				break;
			}
		}
		text.fontSize = 32f;
		text.color = Color.white;
		text.alignment = TextAlignmentOptions.MidlineLeft;
		text.raycastTarget = false;
		last = null;
	}

	internal static void Draw()
	{
		string text = Deck.Display;
		if (Time.unscaledTime < Deck.NoticeUntil)
		{
			text = (string.IsNullOrEmpty(text) ? Deck.Notice : (text + "\n" + Deck.Notice));
		}
		if (string.IsNullOrEmpty(text))
		{
			if (root != null && root.activeSelf)
			{
				root.SetActive(value: false);
			}
			return;
		}
		if (!SecretFlasherManakaVR.Runtime.VrUiBridge.TryGetCapturedPanelPose(out var position, out var rotation, out var scale))
		{
			Camera main = Camera.main;
			if (main == null)
			{
				if (root != null)
				{
					root.SetActive(value: false);
				}
				return;
			}
			rotation = main.transform.rotation;
			position = main.transform.position + rotation * Vector3.forward * 1.15f;
			scale = Vector3.one;
		}
		else if (Deck.LayoutOpen)
		{
			scale = HudPanelPlacement.OriginalScale * HudPanelPlacement.EditorRatio;
			position = HudPanelPlacement.OriginalPosition + rotation * new Vector3(-0.25f * scale.x, 0.12f * scale.y, HudPanelPlacement.EditorDepth);
		}
		if (root == null)
		{
			Build();
		}
		if (!root.activeSelf)
		{
			root.SetActive(value: true);
		}
		root.transform.SetPositionAndRotation(position - rotation * Vector3.forward * 0.055f, rotation);
		root.transform.localScale = Vector3.one * Mathf.Clamp(scale.x / 1050f, 0.0007f, 0.002f);
		if (text != last)
		{
			DeckDisplay.text.text = text;
			last = text;
		}
	}
}
