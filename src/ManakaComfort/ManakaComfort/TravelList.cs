using Common.CommonUI.CommonButton;
using ExposureUnnoticed2.ObjectUI.FastTravelPanel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SecretFlasherManakaVR.InputMapping;
using UnityEngine;

namespace ManakaComfort;

internal static class TravelList
{
	private static int panel;

	private static bool neutral;

	internal static bool Tick(SecretFlasherManakaVR.InputMapping.Quest3UiContext ui, float axis, int edge)
	{
		FastTravelPanelView fastTravelPanelView = ((ui.MenuPanelObject == null) ? null : ui.MenuPanelObject.GetComponent<FastTravelPanelView>());
		if (fastTravelPanelView == null)
		{
			panel = 0;
			return false;
		}
		if (panel != fastTravelPanelView.GetInstanceID())
		{
			panel = fastTravelPanelView.GetInstanceID();
			neutral = false;
		}
		if (Mathf.Abs(axis) < 0.32f)
		{
			neutral = true;
		}
		bool flag = neutral && Mathf.Abs(axis) > 0.62f;
		bool flag2 = (edge & 2) != 0;
		if (!flag && !flag2)
		{
			return false;
		}
		Il2CppArrayBase<FastTravelPanelItemView> componentsInChildren = fastTravelPanelView.itemParent.GetComponentsInChildren<FastTravelPanelItemView>(includeInactive: false);
		int num = -1;
		for (int j = 0; j < componentsInChildren.Length; j++)
		{
			if (fastTravelPanelView.currentSelect != null && componentsInChildren[j].record?.Id == fastTravelPanelView.currentSelect.Id)
			{
				num = j;
			}
		}
		if (flag)
		{
			neutral = false;
			int num2 = ((axis < 0f) ? 1 : (-1));
			for (int k = 0; k < componentsInChildren.Length; k++)
			{
				num = (num + num2 + componentsInChildren.Length) % componentsInChildren.Length;
				if (Allowed(componentsInChildren[num]))
				{
					componentsInChildren[num].OnClick();
					break;
				}
			}
			return true;
		}
		if (num >= 0 && Allowed(componentsInChildren[num]))
		{
			fastTravelPanelView.OnClickFastTravel();
		}
		return true;
		static bool Allowed(FastTravelPanelItemView i)
		{
			if (i != null && i.record != null && i.buttonView != null && !i.buttonView.IsMask() && i.buttonView.button != null)
			{
				return i.buttonView.button.IsInteractable();
			}
			return false;
		}
	}
}
