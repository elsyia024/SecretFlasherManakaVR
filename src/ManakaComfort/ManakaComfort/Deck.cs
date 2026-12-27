using System;
using System.Collections.Generic;
using ExposureUnnoticed2.Master.Action;
using ExposureUnnoticed2.Master.Item;
using ExposureUnnoticed2.Object3D.DropedCoat;
using ExposureUnnoticed2.Object3D.Player.Scripts;
using ExposureUnnoticed2.ObjectUI.InGame.RingMenu;
using ExposureUnnoticed2.ObjectUI.InGameMenu;
using ExposureUnnoticed2.Scripts.Base;
using ExposureUnnoticed2.Scripts.InGame;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using SecretFlasherManakaVR;
using SecretFlasherManakaVR.InputMapping;
using UnityEngine;

namespace ManakaComfort;

internal static class Deck
{
	private const int Closed = -1;

	private const int Home = 0;

	private const int Clothing = 1;

	private const int Poses = 2;

	private const int Layout = 3;

	private const int PanelLayout = 4;

	private const int MissionLayout = 5;

	private static readonly string[] home = new string[9] { "喝水", "衣物", "姿势", "背包", "快速旅行", "任务", "回正", "切换第一／第三人称", "VR 界面" };

	private static readonly string[] clothes = new string[4] { "脱开 A", "穿回 A", "脱开 B", "衣装面板" };

	private static readonly string[] layouts = new string[2] { "整体界面", "任务提示框" };

	private static readonly string[] tuning = new string[5] { "大小", "左右", "上下", "恢复默认", "保存" };

	private static readonly string[] panelTuning = new string[6] { "大小", "左右", "上下", "远近", "恢复默认", "保存" };

	private static readonly InputManager.InputType[] clothesActions = new InputManager.InputType[4]
	{
		InputManager.InputType.OpenClothesA,
		InputManager.InputType.CloseClothesA,
		InputManager.InputType.OpenClothesB,
		InputManager.InputType.Costume
	};

	private static int page = -1;

	private static int index;

	private static int prior;

	private static bool stickReady = true;

	private static bool travel;

	private static float deadline;

	private static readonly System.Collections.Generic.List<RingMenuItemModel> poses = new System.Collections.Generic.List<RingMenuItemModel>();

	private static readonly System.Collections.Generic.List<string> labels = new System.Collections.Generic.List<string>();

	internal static string Display = "";

	internal static int Suppress;

	internal static string Notice = "";

	internal static float NoticeUntil;

	internal static bool IsOpen => page != -1;

	internal static bool LayoutOpen => page >= 3;

	internal static void Reset()
	{
		Close();
		index = (prior = 0);
		travel = false;
		Notice = "";
		NoticeUntil = 0f;
		stickReady = false;
	}

	internal static void ContextChanged()
	{
		Close();
		prior = 0;
	}

	private static void Close()
	{
		HudTuning.Cancel();
		page = -1;
		Display = "";
		poses.Clear();
		labels.Clear();
	}

	private static void Say(string s)
	{
		Notice = s;
		NoticeUntil = Time.unscaledTime + 2.5f;
	}

	private static void Drink(SecretFlasherManakaVR.InputMapping.Quest3VirtualInputState state)
	{
		Il2CppSystem.Collections.Generic.Dictionary<ItemType, int> dictionary = GameState.GameStateData?.ItemDict;
		if (dictionary != null && (!dictionary.TryGetValue(ItemType.Water, out var value) || value <= 0))
		{
			Say("背包里没有水");
		}
		else
		{
			state.Press(InputManager.InputType.DrinkWater);
		}
	}

	private static bool Available(RingMenuItemModel m)
	{
		if (m != null)
		{
			if (!(m.ReleaseCondition == null))
			{
				return m.ReleaseCondition.Invoke();
			}
			return true;
		}
		return false;
	}

	private static Il2CppReferenceArray<RingMenuItemModel> PoseSource()
	{
		RingMenuParentView instance = RingMenuParentView.Instance;
		Il2CppReferenceArray<RingMenuItemModel> il2CppReferenceArray = instance?.poseRingMenuModel;
		if (il2CppReferenceArray == null || il2CppReferenceArray.Length <= 0)
		{
			return instance?.commonRingMenuModel;
		}
		return il2CppReferenceArray;
	}

	private static void ReadPoses()
	{
		poses.Clear();
		labels.Clear();
		Il2CppReferenceArray<RingMenuItemModel> il2CppReferenceArray = PoseSource();
		if (il2CppReferenceArray == null)
		{
			return;
		}
		foreach (RingMenuItemModel item in il2CppReferenceArray)
		{
			if (item != null && item.RingItemType >= RingMenuParentView.RingItemType.FirstPoseSkill && Available(item))
			{
				poses.Add(item);
				labels.Add(string.IsNullOrWhiteSpace(item.NameKey) ? ("姿势 " + poses.Count) : item.NameKey);
			}
		}
	}

	private static System.Collections.Generic.IReadOnlyList<string> Names()
	{
		return page switch
		{
			0 => home, 
			1 => clothes, 
			2 => labels, 
			3 => layouts, 
			4 => panelTuning, 
			_ => tuning, 
		};
	}

	private static void Paint()
	{
		System.Collections.Generic.IReadOnlyList<string> readOnlyList = Names();
		int num = index / 6 * 6;
		string text = page switch
		{
			0 => "快捷动作", 
			1 => "衣物", 
			2 => "姿势", 
			3 => "VR 界面", 
			4 => layouts[0], 
			_ => layouts[1], 
		};
		string text2 = text + "    " + (index + 1) + " / " + readOnlyList.Count;
		for (int i = num; i < Math.Min(num + 6, readOnlyList.Count); i++)
		{
			text2 = text2 + "\n" + ((i == index) ? "▶  " : "     ") + readOnlyList[i];
			if (page >= 4 && i < 3)
			{
				text2 = text2 + "    < " + HudTuning.Read(i + ((page == 5) ? 3 : 0)) + "% >";
			}
			if (page == 4 && i == 3)
			{
				text2 = text2 + "    < " + HudTuning.Read(6).ToString("+0;-0;0") + " cm >";
			}
		}
		Display = text2;
	}

	private static void Open(int p, int at = 0)
	{
		page = p;
		index = at;
		stickReady = false;
		Paint();
	}

	internal static bool Tick(SecretFlasherManakaVR.InputMapping.Quest3VirtualInputState s, SecretFlasherManakaVR.InputMapping.Quest3UiContext ui, Vector2 stick, int down, bool menu, bool ring)
	{
		int num = down & ~prior;
		prior = down;
		Suppress = 0;
		if (travel)
		{
			if (Time.unscaledTime > deadline || ((uint)num & 4u) != 0)
			{
				travel = false;
			}
			else if (menu)
			{
				InGameMenuView instance = InGameMenuView.Instance;
				if (instance != null && ui.MenuPanelObject == instance.gameObject && instance.currentState == InGameMenuView.State.Show && !instance.isOpenChild)
				{
					travel = false;
					if (instance.isBlockFastTravelByPortalDist)
					{
						Say("当前位置不能快速旅行");
					}
					else
					{
						instance.OnClickFastTravel();
					}
					return true;
				}
				if (ui.MenuPanelObject != null && (instance == null || ui.MenuPanelObject != instance.gameObject))
				{
					travel = false;
				}
			}
		}
		if (menu && TravelList.Tick(ui, stick.y, num))
		{
			return true;
		}
		if (menu || ring)
		{
			return false;
		}
		if (page == -1)
		{
			if ((num & 0x20) == 0)
			{
				return false;
			}
			Open(0);
			return true;
		}
		if (((uint)num & 4u) != 0 || ((uint)num & 0x20u) != 0)
		{
			if (((uint)num & 0x20u) != 0 || page == 0)
			{
				Close();
			}
			else if (page >= 4)
			{
				HudTuning.Cancel();
				Open(3, (page == 5) ? 1 : 0);
			}
			else
			{
				Open(0, (page == 3) ? 8 : ((page != 2) ? 1 : 2));
			}
			Suppress = down;
			return true;
		}
		bool flag = page >= 4;
		int num2 = ((page == 4) ? 4 : 3);
		float num3 = Math.Abs(stick.x);
		float num4 = Math.Abs(stick.y);
		if (num4 < 0.32f && (!flag || num3 < 0.32f))
		{
			stickReady = true;
		}
		if (flag && stickReady && num3 > 0.48f && num3 > num4)
		{
			stickReady = false;
			if (index < num2)
			{
				HudTuning.Change(index, (stick.x > 0f) ? 1 : (-1));
				Paint();
			}
			return true;
		}
		bool flag2 = stickReady && num4 > 0.48f;
		if (flag2 || ((uint)num & 0x18u) != 0)
		{
			int count = Names().Count;
			bool flag3 = (flag2 ? (stick.y < 0f) : ((num & 8) != 0));
			index = (index + (flag3 ? 1 : (count - 1))) % count;
			stickReady = false;
			Paint();
		}
		if ((num & 3) == 0)
		{
			return true;
		}
		if (flag)
		{
			if (index == num2)
			{
				HudTuning.DefaultsForPage();
				Paint();
			}
			if (index == num2 + 1)
			{
				int at = ((page == 5) ? 1 : 0);
				if (HudTuning.Save())
				{
					Open(3, at);
					Say("已保存");
				}
				else
				{
					Say("保存失败");
				}
			}
			return true;
		}
		if (page == 3)
		{
			HudTuning.Begin(index == 1);
			Open((index == 1) ? 5 : 4);
			return true;
		}
		if (page == 0)
		{
			switch (index)
			{
			case 0:
				Drink(s);
				break;
			case 1:
				Open(1);
				return true;
			case 2:
				ReadPoses();
				if (poses.Count == 0)
				{
					Say("没有可用姿势");
					return true;
				}
				Open(2);
				return true;
			case 3:
				s.Press(InputManager.InputType.Inventory);
				break;
			case 4:
				s.Press(InputManager.InputType.GameMenu);
				travel = true;
				deadline = Time.unscaledTime + 2f;
				break;
			case 5:
				s.Press(InputManager.InputType.Mission);
				break;
			case 6:
				SecretFlasherManakaVR.VrRuntimeState.RequestRecenter();
				PlayView.Center();
				break;
			case 7:
				s.Press(InputManager.InputType.ViewChange);
				break;
			case 8:
				Open(3);
				return true;
			}
		}
		else if (page == 1)
		{
			if (index == 1)
			{
				GameStateData gameStateData = GameState.GameStateData;
				if (gameStateData != null && gameStateData.PlayerCurrentClothesAState == PlayerStateModel.ClothesState.DropClothes)
				{
					bool flag4 = false;
					DroppedItemManager instance2 = DroppedItemManager.Instance;
					if (instance2 != null)
					{
						foreach (DroppedItemController item in UnityEngine.Object.FindObjectsOfType<DroppedItemController>())
						{
							if (instance2.IsClothes(item.type) && !(item.Interact == null) && item.Interact.isInArea)
							{
								flag4 = true;
								s.Press(InputManager.InputType.Interact);
								break;
							}
						}
					}
					if (!flag4)
					{
						Say("走近掉落的衣物再穿回");
					}
					goto IL_05be;
				}
			}
			s.Press(clothesActions[index]);
		}
		else
		{
			RingMenuItemModel ringMenuItemModel = poses[index];
			Il2CppReferenceArray<RingMenuItemModel> il2CppReferenceArray = PoseSource();
			bool flag5 = false;
			if (il2CppReferenceArray != null)
			{
				foreach (RingMenuItemModel item2 in il2CppReferenceArray)
				{
					if (item2 != null && item2.Pointer == ringMenuItemModel.Pointer)
					{
						flag5 = true;
						break;
					}
				}
			}
			PlayerController instance3 = PlayerController.Instance;
			if (!flag5 || !Available(ringMenuItemModel) || instance3?.PlayerState == null || instance3.PlayerState.CurrentState != 0 || instance3.PlayerState.PoseActionCoolTime > 0f)
			{
				Say("此姿势当前不可用");
			}
			else
			{
				ActionType actionType = MAction.TransActionType(ringMenuItemModel.RingItemType);
				ActionType actionType2 = instance3.PlayerState.CurrentAction?.Type ?? ActionType.None;
				if (MAction.IsPoseSkill(actionType) && (actionType2 == ActionType.None || MAction.IsPoseSkill(actionType2)))
				{
					instance3.Pca.PlayerAction.ChangeAction((actionType2 == actionType) ? ActionType.None : actionType);
				}
				else
				{
					Say("此姿势当前不可用");
				}
			}
		}
		goto IL_05be;
		IL_05be:
		Close();
		Suppress = down;
		return true;
	}
}
