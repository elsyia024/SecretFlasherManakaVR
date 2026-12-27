using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using ExposureUnnoticed2.Object3D.Player.Scripts;
using ExposureUnnoticed2.ObjectUI.InGame.RingMenu;
using ExposureUnnoticed2.Scripts.Base;
using HarmonyLib;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;
using SecretFlasherManakaVR;
using SecretFlasherManakaVR.InputMapping;
using UnityEngine;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.InputMapping.Quest3InputMapper), "Map")]
internal static class Router
{
	internal static bool PointerHeld;

	internal static bool Fresh;

	internal static bool Quick;

	internal static string Hint = "";

	private static int previous = int.MinValue;

	private static int blocked;

	private static float nextScroll;

	private static bool armed = true;

	private static bool commonRing;

	private static bool mainGripWasDown;

	private static float ringOpeningUntil;

	internal static bool RingNavigation { get; private set; }

	private static void DropRing()
	{
		if (commonRing)
		{
			RingMenuParentView instance = RingMenuParentView.Instance;
			if ((object)instance != null && instance.IsOpenRing)
			{
				List<RingMenuView> openRingList = instance.openRingList;
				if (openRingList != null)
				{
					for (int i = 0; i < openRingList.Count; i++)
					{
						RingMenuView ringMenuView = openRingList[i];
						if (!(ringMenuView == null))
						{
							ringMenuView.currentSelectView = null;
							ringMenuView.SetShow(isShow: false);
						}
					}
				}
			}
		}
		commonRing = false;
		ringOpeningUntil = 0f;
	}

	private static bool ConfirmRing(string button)
	{
		RingMenuParentView instance = RingMenuParentView.Instance;
		if (instance == null || !instance.IsOpenRing)
		{
			return false;
		}
		List<RingMenuView> openRingList = instance.openRingList;
		int currentRingIndexCommon = instance.CurrentRingIndexCommon;
		bool isEnabled;
		BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler;
		if (openRingList != null)
		{
			for (int i = 0; i < openRingList.Count; i++)
			{
				RingMenuView ringMenuView = openRingList[i];
				if (!(ringMenuView == null) && ringMenuView.IsOpen && ringMenuView.ringIndex == currentRingIndexCommon)
				{
					RingItemView currentSelectView = ringMenuView.currentSelectView;
					RingMenuItemModel ringMenuItemModel = currentSelectView?.Model;
					Il2CppSystem.Action<RingMenuItemModel> onInvokeCommand = ringMenuView.onInvokeCommand;
					if (currentSelectView == null || !currentSelectView.IsRelease || ringMenuItemModel == null || onInvokeCommand == null)
					{
						break;
					}
					Il2CppSystem.Func<bool> releaseCondition = ringMenuItemModel.ReleaseCondition;
					if ((object)releaseCondition != null && !releaseCondition.Invoke())
					{
						break;
					}
					DropRing();
					onInvokeCommand.Invoke(ringMenuItemModel);
					InputResolver.RingShortcutInput = ringMenuItemModel.RingItemType;
					ManualLogSource logger = Comfort.Logger;
					bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(26, 3, out isEnabled);
					if (isEnabled)
					{
						bepInExInfoLogInterpolatedStringHandler.AppendLiteral("Ring confirm ");
						bepInExInfoLogInterpolatedStringHandler.AppendFormatted(button);
						bepInExInfoLogInterpolatedStringHandler.AppendLiteral(": page=");
						bepInExInfoLogInterpolatedStringHandler.AppendFormatted(currentRingIndexCommon + 1);
						bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" item=");
						bepInExInfoLogInterpolatedStringHandler.AppendFormatted(ringMenuItemModel.NameKey);
					}
					logger.LogInfo(bepInExInfoLogInterpolatedStringHandler);
					return true;
				}
			}
		}
		ManualLogSource logger2 = Comfort.Logger;
		bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(46, 2, out isEnabled);
		if (isEnabled)
		{
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral("Ring confirm ");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(button);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(": no available selection on page ");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(currentRingIndexCommon + 1);
		}
		logger2.LogInfo(bepInExInfoLogInterpolatedStringHandler);
		return false;
	}

	internal static void Reset()
	{
		previous = int.MinValue;
		blocked = 0;
		bool num = (RingNavigation = false);
		Fresh = num;
		Quick = num;
		PointerHeld = num;
		mainGripWasDown = false;
		DropRing();
		armed = true;
		PlayView.Disarm();
		Deck.Reset();
	}

	internal static bool Prefix(SecretFlasherManakaVR.InputMapping.Quest3InputSnapshot snapshot, SecretFlasherManakaVR.InputMapping.Quest3UiContext uiContext, SecretFlasherManakaVR.InputMapping.Quest3VirtualInputState state, ref SecretFlasherManakaVR.InputMapping.Quest3VirtualInputState __result)
	{
		__result = state;
		state.BeginFrame();
		state.Snapshot = snapshot;
		state.UiContext = uiContext;
		state.ControllerMode = SecretFlasherManakaVR.InputMapping.Quest3ControllerMode.Mode0;
		state.IsCursorMode = false;
		Fresh = snapshot.IsFresh && snapshot.IsAnyControllerConnected;
		PointerHeld = (RingNavigation = false);
		if (!Fresh)
		{
			SkillVr.Disarm();
			Reset();
			return false;
		}
		bool value = Comfort.LeftHand.Value;
		SecretFlasherManakaVR.InputMapping.Quest3ControllerState quest3ControllerState = (value ? snapshot.Left : snapshot.Right);
		SecretFlasherManakaVR.InputMapping.Quest3ControllerState quest3ControllerState2 = (value ? snapshot.Right : snapshot.Left);
		bool flag2 = uiContext.Kind == SecretFlasherManakaVR.InputMapping.Quest3UiContextKind.Menu;
		if (flag2)
		{
			DropRing();
		}
		if (ringOpeningUntil > 0f && Time.unscaledTime >= ringOpeningUntil)
		{
			ringOpeningUntil = 0f;
		}
		if (ringOpeningUntil > 0f)
		{
			RingMenuParentView instance = RingMenuParentView.Instance;
			if ((object)instance != null && instance.IsOpenRing)
			{
				commonRing = true;
				ringOpeningUntil = 0f;
			}
		}
		if (commonRing)
		{
			RingMenuParentView instance2 = RingMenuParentView.Instance;
			if ((object)instance2 == null || !instance2.IsOpenRing)
			{
				commonRing = false;
			}
		}
		bool flag3 = !flag2 && (commonRing || uiContext.Kind == SecretFlasherManakaVR.InputMapping.Quest3UiContextKind.Circle);
		bool flag4 = quest3ControllerState.Grip && !mainGripWasDown;
		mainGripWasDown = quest3ControllerState.Grip;
		int num = ((!flag2) ? (flag3 ? (-3) : (-1)) : ((uiContext.MenuPanelObject != null) ? uiContext.MenuPanelObject.GetInstanceID() : (-2)));
		int num2 = (quest3ControllerState.Trigger ? 1 : 0) | (quest3ControllerState.PrimaryButton ? 2 : 0) | (quest3ControllerState.SecondaryButton ? 4 : 0) | (quest3ControllerState2.PrimaryButton ? 8 : 0) | (quest3ControllerState2.SecondaryButton ? 16 : 0) | (quest3ControllerState2.Grip ? 32 : 0) | (quest3ControllerState.Grip ? 64 : 0) | ((quest3ControllerState2.MenuButton || quest3ControllerState.MenuButton) ? 128 : 0) | (quest3ControllerState.StickClick ? 256 : 0);
		if (num != previous)
		{
			blocked = num2;
			previous = num;
			Pointer.Cancel();
			Deck.ContextChanged();
			armed = false;
		}
		blocked &= num2;
		int num3 = num2 & ~blocked;
		if (SkillVr.Route(quest3ControllerState.IsConnected && !flag2, num2, quest3ControllerState.Stick) && !flag2)
		{
			DropRing();
			Deck.ContextChanged();
			PlayView.Disarm();
			Pointer.Cancel();
			blocked |= num2;
			state.LeftStick = PlayView.Move(snapshot.Left.Stick);
			return false;
		}
		bool flag5 = (num3 & 1) != 0;
		if (Deck.Tick(state, uiContext, quest3ControllerState.Stick, num3, flag2, flag3))
		{
			blocked |= Deck.Suppress;
			PlayView.Disarm();
			return false;
		}
		if (flag2 || flag3)
		{
			PlayView.Disarm();
		}
		if (flag2)
		{
			state.IsCursorMode = true;
			PointerHeld = flag5 && quest3ControllerState.HasPose;
			if (((uint)num3 & 2u) != 0)
			{
				state.Press(InputManager.InputType.Accept);
			}
			if (((uint)num3 & 4u) != 0)
			{
				state.Press(InputManager.InputType.Cancel);
			}
			Vector2 stick = snapshot.Left.Stick;
			if (System.Math.Abs(stick.y) > 0.45f && Time.unscaledTime >= nextScroll)
			{
				state.AddMouseScroll((float)System.Math.Sign(stick.y) * 5f);
				nextScroll = Time.unscaledTime + 0.09f;
			}
			if (System.Math.Abs(stick.y) < 0.25f)
			{
				nextScroll = 0f;
			}
			Hint = "";
			return false;
		}
		if (flag3)
		{
			bool num4 = ((uint)num3 & 4u) != 0 || (commonRing && flag4);
			bool flag6 = (num3 & 2) != 0 || flag5;
			if (num4)
			{
				DropRing();
				blocked |= num3 & 7;
				state.Press(InputManager.InputType.Cancel);
			}
			else
			{
				if (commonRing && flag6)
				{
					blocked |= num3 & 3;
					if (ConfirmRing(flag5 ? "trigger" : "A"))
					{
						return false;
					}
					flag6 = false;
				}
				RingNavigation = true;
				if (commonRing)
				{
					state.Press(InputManager.InputType.CommonRingMenu);
				}
				state.RightStick = quest3ControllerState.Stick;
				if (flag6)
				{
					state.Press(InputManager.InputType.Accept);
				}
				if (((uint)num3 & 8u) != 0)
				{
					state.Press(InputManager.InputType.UiRingRight);
				}
				if (((uint)num3 & 0x10u) != 0)
				{
					state.Press(InputManager.InputType.UiRingLeft);
				}
			}
			return false;
		}
		PlayView.Turn(snapshot.Right.Stick.x);
		state.LeftStick = PlayView.Move(snapshot.Left.Stick);
		state.RightStick = Vector2.zero;
		if (state.LeftStick.sqrMagnitude > 0.04f && SprintInput.Held)
		{
			state.Press(InputManager.InputType.Dash);
		}
		if (flag5 || ((uint)num3 & 2u) != 0)
		{
			state.Press(InputManager.InputType.Interact);
		}
		if (((uint)num3 & 4u) != 0)
		{
			state.Press(InputManager.InputType.Cancel);
		}
		if (((uint)num3 & 8u) != 0)
		{
			state.Press(InputManager.InputType.Costume);
		}
		if (((uint)num3 & 0x10u) != 0)
		{
			state.Press(InputManager.InputType.GameMenu);
		}
		if (((uint)num3 & 0x80u) != 0)
		{
			state.Press(InputManager.InputType.SystemMenu);
		}
		if (flag4 && ((uint)num3 & 0x40u) != 0)
		{
			ringOpeningUntil = Time.unscaledTime + 0.4f;
		}
		if (Time.unscaledTime < ringOpeningUntil)
		{
			state.Press(InputManager.InputType.CommonRingMenu);
		}
		if (((uint)num3 & 0x100u) != 0 && armed)
		{
			SecretFlasherManakaVR.VrRuntimeState.RequestRecenter();
			PlayView.Center();
			armed = false;
		}
		if ((num2 & 0x100) == 0)
		{
			armed = true;
		}
		Hint = "";
		return false;
	}

	internal static int Wheel(float x, float y)
	{
		if (x * x + y * y < 0.25f)
		{
			return -1;
		}
		if (!(System.Math.Abs(x) > System.Math.Abs(y)))
		{
			if (!(y > 0f))
			{
				return 2;
			}
			return 0;
		}
		if (!(x > 0f))
		{
			return 3;
		}
		return 1;
	}
}
