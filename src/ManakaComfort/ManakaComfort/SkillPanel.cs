using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ManakaComfort;

internal static class SkillPanel
{
	private const int TickCount = 60;

	private static readonly Color Idle = new Color(0.42f, 0.46f, 0.48f, 1f);

	private static readonly Color Good = new Color(0.19f, 0.86f, 0.7f, 1f);

	private static readonly Color Perfect = new Color(1f, 0.72f, 0.23f, 1f);

	private static RectTransform panel;

	private static RectTransform dial;

	private static RectTransform needle;

	private static CanvasGroup visibility;

	private static Image[] ticks;

	private static TextMeshProUGUI title;

	private static TextMeshProUGUI detail;

	private static TextMeshProUGUI sequence;

	private static readonly string[] Arrows = new string[4] { "^", "v", ">", "<" };

	private static float lastZone;

	private static float lastWidth;

	private static float lastPerfect;

	private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
	{
		RectTransform rectTransform = new GameObject(name)
		{
			layer = 5
		}.AddComponent<RectTransform>();
		rectTransform.SetParent(parent, worldPositionStays: false);
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.anchoredPosition = new Vector2(x, y);
		rectTransform.sizeDelta = new Vector2(width, height);
		return rectTransform;
	}

	private static Image Fill(RectTransform rect, Color color)
	{
		Image image = rect.gameObject.AddComponent<Image>();
		image.color = color;
		image.raycastTarget = false;
		return image;
	}

	private static TextMeshProUGUI Text(RectTransform rect, float size)
	{
		TextMeshProUGUI textMeshProUGUI = rect.gameObject.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.alignment = TextAlignmentOptions.Center;
		textMeshProUGUI.color = Color.white;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.richText = false;
		return textMeshProUGUI;
	}

	private static void Build(Canvas root)
	{
		panel = Rect("PICO Skill Check", root.transform, 0f, 55f, 470f, 326f);
		Fill(panel, new Color(0.035f, 0.045f, 0.05f, 0.92f));
		visibility = panel.gameObject.AddComponent<CanvasGroup>();
		visibility.blocksRaycasts = false;
		visibility.interactable = false;
		title = Text(Rect("Progress", panel, 0f, 127f, 426f, 42f), 30f);
		detail = Text(Rect("Result", panel, 0f, -127f, 438f, 44f), 24f);
		sequence = Text(Rect("Directions", panel, 0f, 3f, 438f, 65f), 36f);
		dial = Rect("Timing", panel, 0f, 3f, 204f, 204f);
		ticks = new Image[60];
		for (int i = 0; i < 60; i++)
		{
			float num = 360f * (float)i / 60f;
			float f = num * ((float)Math.PI / 180f);
			RectTransform rectTransform = Rect("Tick", dial, 94f * Mathf.Sin(f), 94f * Mathf.Cos(f), 4f, 12f);
			rectTransform.localRotation = Quaternion.Euler(0f, 0f, 0f - num);
			ticks[i] = Fill(rectTransform, Idle);
		}
		RectTransform parent = (needle = Rect("Needle", dial, 0f, 0f, 0f, 0f));
		Fill(Rect("Hand", parent, 0f, 52f, 5f, 84f), Color.white);
		Fill(Rect("Pivot", parent, 0f, 0f, 10f, 10f), Color.white);
		lastZone = float.NaN;
	}

	internal static void Show(Canvas root)
	{
		if (!SkillVr.Active)
		{
			return;
		}
		if (panel == null)
		{
			Build(root);
		}
		else if (panel.parent != root.transform)
		{
			panel.SetParent(root.transform, worldPositionStays: false);
		}
		visibility.alpha = 1f;
		bool chain = SkillVr.Chain;
		dial.gameObject.SetActive(!chain);
		sequence.gameObject.SetActive(chain);
		title.text = (chain ? "Sequence" : "Skill check") + "  " + Mathf.RoundToInt(SkillVr.Progress * 100f) + "%";
		detail.text = SkillVr.Result;
		if (chain)
		{
			IList list = SkillVr.Sequence;
			int index = SkillVr.Index;
			string text = "";
			for (int i = index; i < list.Count && i < index + 8; i++)
			{
				text = text + ((i == index) ? "" : "   ") + Arrows[Convert.ToInt32(list[i])];
			}
			sequence.text = text;
			return;
		}
		float zone = SkillVr.Zone;
		float width = SkillVr.Width;
		float perfect = SkillVr.Perfect;
		if (zone != lastZone || width != lastWidth || perfect != lastPerfect)
		{
			for (int j = 0; j < 60; j++)
			{
				float num = Mathf.Abs(Mathf.DeltaAngle(360f * (float)j / 60f, zone));
				ticks[j].color = ((num <= perfect * 0.5f) ? Perfect : ((num <= width * 0.5f) ? Good : Idle));
			}
			lastZone = zone;
			lastWidth = width;
			lastPerfect = perfect;
		}
		needle.localRotation = Quaternion.Euler(0f, 0f, 0f - SkillVr.Needle);
	}

	internal static void Hide()
	{
		if (visibility != null)
		{
			visibility.alpha = 0f;
		}
	}
}
