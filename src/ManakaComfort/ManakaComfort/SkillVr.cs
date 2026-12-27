using System;
using System.Collections;
using System.Reflection;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ManakaComfort;

internal static class SkillVr
{
	private static readonly Type State = Type.GetType("HandcuffSkillCheck.SkillCheckState, HandcuffSkillCheck");

	private static readonly Type Plugin = Type.GetType("HandcuffSkillCheck.Plugin, HandcuffSkillCheck");

	private static readonly FieldInfo ActiveField = Field("Active");

	private static readonly FieldInfo ModeField = Field("Mode");

	private static readonly FieldInfo NeedleField = Field("NeedleDegrees");

	private static readonly FieldInfo ZoneField = Field("ZoneCenterDegrees");

	private static readonly FieldInfo SequenceField = Field("Sequence");

	private static readonly FieldInfo IndexField = Field("SequenceIndex");

	private static readonly FieldInfo CooldownField = Field("CooldownRemaining");

	private static readonly FieldInfo ResultField = Field("ResultMessage");

	private static readonly FieldInfo ResultUntilField = Field("ResultVisibleUntil");

	private static readonly PropertyInfo ProgressField = ((State == null) ? null : AccessTools.Property(State, "ProgressRatio"));

	private static readonly PropertyInfo WidthField = ((Plugin == null) ? null : AccessTools.Property(Plugin, "RuntimeSuccessZoneDegrees"));

	private static readonly PropertyInfo PerfectField = ((Plugin == null) ? null : AccessTools.Property(Plugin, "RuntimePerfectZoneDegrees"));

	private static readonly MethodInfo Hit = Method("HitDbd");

	private static readonly MethodInfo Step = Method("HitChain");

	private static readonly MethodInfo Cancel = Method("Cancel");

	private static readonly object[][] Directions = MakeDirections();

	private static readonly object[] CancelArgs = new object[3] { true, 0.2f, false };

	private static bool ready;

	private static bool stickReady;

	private static bool unavailable;

	private static int lastButtons;

	private static bool Bound
	{
		get
		{
			if (ActiveField != null && ModeField != null && NeedleField != null && ZoneField != null && CooldownField != null && SequenceField != null && IndexField != null && ResultField != null && ResultUntilField != null && ProgressField != null && WidthField != null && PerfectField != null && Hit != null && Cancel != null)
			{
				return Directions != null;
			}
			return false;
		}
	}

	internal static bool Active
	{
		get
		{
			if (!unavailable && Bound)
			{
				return Value<bool>(ActiveField);
			}
			return false;
		}
	}

	internal static bool Chain => Convert.ToInt32(ModeField.GetValue(null)) == 2;

	internal static float Needle => Value<float>(NeedleField);

	internal static float Zone => Value<float>(ZoneField);

	internal static float Width => (float)WidthField.GetValue(null);

	internal static float Perfect => (float)PerfectField.GetValue(null);

	internal static float Progress => (float)ProgressField.GetValue(null);

	internal static IList Sequence => Value<IList>(SequenceField);

	internal static int Index => Value<int>(IndexField);

	internal static string Result
	{
		get
		{
			if (!(Time.unscaledTime < Value<float>(ResultUntilField)))
			{
				return "";
			}
			return Value<string>(ResultField);
		}
	}

	private static FieldInfo Field(string name)
	{
		return State?.GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
	}

	private static MethodInfo Method(string name)
	{
		if (!(State == null))
		{
			return AccessTools.Method(State, name);
		}
		return null;
	}

	private static T Value<T>(FieldInfo f)
	{
		return (T)f.GetValue(null);
	}

	private static object[][] MakeDirections()
	{
		if (Step == null)
		{
			return null;
		}
		Type type = Step.GetParameters()[0].ParameterType;
		return Array.ConvertAll(new string[4] { "Up", "Right", "Down", "Left" }, (string n) => new object[1] { Enum.Parse(type, n) });
	}

	internal static void Disarm()
	{
		ready = (stickReady = false);
		lastButtons = 0;
	}

	internal static bool Route(bool canAct, int buttons, Vector2 stick)
	{
		if (!Active)
		{
			Disarm();
			return false;
		}
		if (!canAct)
		{
			Disarm();
			return true;
		}
		buttons &= 7;
		if (!ready)
		{
			ready = buttons == 0;
			lastButtons = buttons;
			stickReady = stick.sqrMagnitude < 0.09f;
			return true;
		}
		int num = lastButtons;
		int num2 = buttons & ~num;
		lastButtons = buttons;
		if (stick.sqrMagnitude < 0.09f)
		{
			stickReady = true;
		}
		int num3 = Router.Wheel(stick.x, stick.y);
		bool flag = num3 >= 0 && stickReady;
		if (num3 >= 0)
		{
			stickReady = false;
		}
		try
		{
			if (((uint)num2 & 4u) != 0)
			{
				Cancel.Invoke(null, CancelArgs);
			}
			else if (Value<float>(CooldownField) <= 0f)
			{
				if (Chain)
				{
					if (flag)
					{
						Step.Invoke(null, Directions[num3]);
					}
				}
				else if (((uint)num2 & 3u) != 0 && (num & 3) == 0)
				{
					Hit.Invoke(null, null);
				}
			}
		}
		catch (Exception ex)
		{
			unavailable = true;
			ManualLogSource logger = Comfort.Logger;
			bool isEnabled;
			BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(25, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("VR skill input disabled: ");
				bepInExWarningLogInterpolatedStringHandler.AppendFormatted(ex.GetBaseException().Message);
			}
			logger.LogWarning(bepInExWarningLogInterpolatedStringHandler);
		}
		return true;
	}
}
