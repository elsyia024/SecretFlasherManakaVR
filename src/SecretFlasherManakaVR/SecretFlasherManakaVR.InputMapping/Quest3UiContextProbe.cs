using System;
using System.Collections.Generic;
using Common.Scripts.UI;
using ExposureUnnoticed2.Object3D.IngameManager;
using ExposureUnnoticed2.ObjectUI.InGame.RingMenu;
using ExposureUnnoticed2.ObjectUI.InteractMenuPanel;
using ExposureUnnoticed2.Scripts.UI;
using Il2CppInterop.Runtime;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3UiContextProbe
{
	private const float ScanIntervalSeconds = 0.12f;

	private static readonly HashSet<string> MenuPanelTypeNames = new HashSet<string>(StringComparer.Ordinal)
	{
		"AchievementPanelView", "ApplyGraphicsCountDownPopupView", "BarberMenuView", "BuffPanelView", "BuyPanelView", "ChooseDildoPanelView", "ChooseHandcuffsPanelView", "ChooseHandcuffsTimerPanelView", "ChooseLanguageView", "ClosetMenuView",
		"ColorSettingPanelView", "CommonPopupView", "DroneMissionPanelView", "DroneReinforcePanelView", "FastTravelPanelView", "GraphicsOptionPanelView", "InGameMenuView", "InteractMenuPanelView", "InventoryPanelView", "KillTimeWaitPanelView",
		"ManualSavePanelView", "MissionMenuPanelView", "NameEditPanelView", "OnlineShopPanelView", "OptionMenuView", "PcMenuPanelView", "RankConfirmPanelView", "ReinforcePanelView", "ResultPanelView", "SaveDataSelectPanelView",
		"SelectDifficultyPanelView", "SelectSexOptionPanelView", "SelectSexualityTypePanelView", "SexMenuPanelView", "SkillPanelView", "SkillSwitchPanelView", "SleepSelectPanelView", "SystemMenuView", "TryClothesPanelView", "TutorialPanelView",
		"VibeRemoconReinforcePanelView", "WaitPanelView"
	};

	private static readonly HashSet<string> ChildScrollRectPanelTypeNames = new HashSet<string>(StringComparer.Ordinal) { "ClosetMenuView", "MissionMenuPanelView" };

	private static readonly HashSet<string> ChildSliderPanelTypeNames = new HashSet<string>(StringComparer.Ordinal) { "ClosetMenuView" };

	private Quest3UiContext cachedContext = Quest3UiContext.None;

	private float nextScanTime;

	public Quest3UiContext Detect(Quest3InputSnapshot snapshot)
	{
		if (!snapshot.IsAnyControllerConnected)
		{
			cachedContext = Quest3UiContext.None;
			nextScanTime = 0f;
			return cachedContext;
		}
		if (Time.unscaledTime < nextScanTime)
		{
			return cachedContext;
		}
		nextScanTime = Time.unscaledTime + 0.12f;
		try
		{
			cachedContext = (TryDetectMenu(out Quest3UiContext context) ? context : (TryDetectCircle() ? Quest3UiContext.Circle : Quest3UiContext.None));
		}
		catch (Exception)
		{
			cachedContext = Quest3UiContext.None;
		}
		return cachedContext;
	}

	private static bool TryDetectMenu(out Quest3UiContext context)
	{
		context = Quest3UiContext.None;
		InGameUiManager instance = InGameUiManager.Instance;
		if (instance != null)
		{
			if (TryGetMenuPanelContext(instance.GetCurrentBasePanelView(), out context))
			{
				return true;
			}
			Il2CppSystem.Collections.Generic.List<BasePanelView> basePanelStack = instance.basePanelStack;
			if (basePanelStack != null)
			{
				for (int num = basePanelStack.Count - 1; num >= 0; num--)
				{
					if (TryGetMenuPanelContext(basePanelStack[num], out context))
					{
						return true;
					}
				}
			}
		}
		if (TryDetectInteractMenuPanel(out context))
		{
			return true;
		}
		if (TryDetectTitleSceneMenu())
		{
			context = Quest3UiContext.Menu;
			return true;
		}
		return false;
	}

	private static bool TryDetectCircle()
	{
		if (IsOpenRing(RingMenuParentView.Instance))
		{
			return true;
		}
		InGameUiManager instance = InGameUiManager.Instance;
		if (instance != null)
		{
			return IsOpenRing(instance.RingMenuParentView);
		}
		return false;
	}

	private static bool TryDetectInteractMenuPanel(out Quest3UiContext context)
	{
		context = Quest3UiContext.None;
		InteractMenuPanelView instance = InteractMenuPanelView.Instance;
		if (instance == null || !IsPanelActive(instance))
		{
			return false;
		}
		try
		{
			if (instance.isClosed)
			{
				return false;
			}
		}
		catch
		{
		}
		context = Quest3UiContext.ForMenu("InteractMenuPanelView", instance.gameObject, shouldScrollChildScrollRect: false, shouldDriveChildSlider: false);
		return true;
	}

	private static bool TryDetectTitleSceneMenu()
	{
		TitleSceneView instance = TitleSceneView.Instance;
		if (instance == null || instance.gameObject == null || !instance.gameObject.activeInHierarchy || !instance.enabled)
		{
			return false;
		}
		try
		{
			return instance.currentPhase == TitleSceneView.Phase.Title;
		}
		catch
		{
			return true;
		}
	}

	private static bool TryGetMenuPanelContext(BasePanelView panel, out Quest3UiContext context)
	{
		context = Quest3UiContext.None;
		if (!IsPanelActive(panel))
		{
			return false;
		}
		string panelTypeName = GetPanelTypeName(panel);
		if (!IsMenuPanelTypeName(panelTypeName))
		{
			return false;
		}
		string simpleTypeName = GetSimpleTypeName(panelTypeName);
		context = Quest3UiContext.ForMenu(panelTypeName, panel.gameObject, ChildScrollRectPanelTypeNames.Contains(simpleTypeName), ChildSliderPanelTypeNames.Contains(simpleTypeName));
		return true;
	}

	private static bool IsMenuPanelTypeName(string typeName)
	{
		if (string.IsNullOrEmpty(typeName))
		{
			return false;
		}
		if (MenuPanelTypeNames.Contains(typeName))
		{
			return true;
		}
		int num = typeName.LastIndexOf('.');
		if (num >= 0 && num < typeName.Length - 1)
		{
			return MenuPanelTypeNames.Contains(typeName.Substring(num + 1));
		}
		return false;
	}

	private static string GetSimpleTypeName(string typeName)
	{
		if (string.IsNullOrEmpty(typeName))
		{
			return string.Empty;
		}
		int num = typeName.LastIndexOf('.');
		if (num < 0 || num >= typeName.Length - 1)
		{
			return typeName;
		}
		return typeName.Substring(num + 1);
	}

	private static string GetPanelTypeName(BasePanelView panel)
	{
		try
		{
			IntPtr objectClass = panel.ObjectClass;
			string text = IL2CPP.il2cpp_class_get_name_(objectClass) ?? string.Empty;
			string text2 = IL2CPP.il2cpp_class_get_namespace_(objectClass) ?? string.Empty;
			return string.IsNullOrEmpty(text2) ? text : (text2 + "." + text);
		}
		catch
		{
			return string.Empty;
		}
	}

	private static bool IsPanelActive(BasePanelView panel)
	{
		if (panel == null || panel.gameObject == null || !panel.gameObject.activeInHierarchy)
		{
			return false;
		}
		try
		{
			return panel.IsActivePanel();
		}
		catch
		{
			return panel.enabled;
		}
	}

	private static bool IsOpenRing(RingMenuParentView view)
	{
		if (view != null && view.gameObject != null && view.gameObject.activeInHierarchy)
		{
			return view.IsOpenRing;
		}
		return false;
	}
}
