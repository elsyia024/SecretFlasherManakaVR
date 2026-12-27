using System;
using BepInEx.Configuration;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;

namespace ManakaComfort;

internal static class HudTuning
{
	internal const int Distance = 6;

	internal const int NearLimitCm = -30;

	private static readonly int[] Defaults = new int[7] { 100, 0, 12, 115, 90, 90, 0 };

	private static readonly int[] Min = new int[7] { 60, -25, -30, 55, 0, 0, -30 };

	private static readonly int[] Max = new int[7] { 135, 25, 30, 165, 100, 100, 80 };

	private static readonly ConfigEntry<int>[] Saved = new ConfigEntry<int>[Defaults.Length];

	private static readonly int[] Draft = new int[4];

	private static int edit = -1;

	private static ConfigFile config;

	internal static bool Editing => edit >= 0;

	private static int FieldCount
	{
		get
		{
			if (edit != 0)
			{
				return 3;
			}
			return 4;
		}
	}

	internal static void Bind(ConfigFile file)
	{
		config = file;
		string[] array = new string[7] { "PanelScalePercent", "PanelXPercent", "PanelYPercent", "MissionScalePercent", "MissionXPercent", "MissionYPercent", "PanelDepthOffsetCm" };
		for (int i = 0; i < array.Length; i++)
		{
			Saved[i] = file.Bind("VR Layout", array[i], Defaults[i], new ConfigDescription((i == 6) ? "Distance from original VR panel depth, in cm. Positive moves it farther away." : ((i < 3) ? "Scale and offsets relative to the original VR panel. Positive offsets move right or up." : "Mission scale relative to desktop; position is percent of available travel from left or bottom."), new AcceptableValueRange<int>(Min[i], Max[i])));
		}
	}

	private static int Slot(int row)
	{
		if (row != 3)
		{
			return edit + row;
		}
		return 6;
	}

	internal static void Begin(bool mission)
	{
		edit = (mission ? 3 : 0);
		for (int i = 0; i < FieldCount; i++)
		{
			Draft[i] = Saved[Slot(i)].Value;
		}
	}

	internal static int Read(int i)
	{
		if (Editing)
		{
			if (i >= edit && i < edit + 3)
			{
				return Draft[i - edit];
			}
			if (edit == 0 && i == 6)
			{
				return Draft[3];
			}
		}
		return Saved[i].Value;
	}

	internal static void Change(int row, int direction)
	{
		int num = Slot(row);
		Draft[row] = Mathf.Clamp(Draft[row] + direction * 5, Min[num], Max[num]);
	}

	internal static void DefaultsForPage()
	{
		for (int i = 0; i < FieldCount; i++)
		{
			Draft[i] = Defaults[Slot(i)];
		}
	}

	internal static void Cancel()
	{
		edit = -1;
	}

	internal static bool Save()
	{
		int[] array = new int[FieldCount];
		for (int i = 0; i < FieldCount; i++)
		{
			array[i] = Saved[Slot(i)].Value;
		}
		bool saveOnConfigSet = config.SaveOnConfigSet;
		try
		{
			config.SaveOnConfigSet = false;
			for (int j = 0; j < FieldCount; j++)
			{
				Saved[Slot(j)].Value = Draft[j];
			}
			config.Save();
			Cancel();
			return true;
		}
		catch (Exception ex)
		{
			for (int k = 0; k < FieldCount; k++)
			{
				Saved[Slot(k)].Value = array[k];
			}
			ManualLogSource logger = Comfort.Logger;
			bool isEnabled;
			BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(26, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("Unable to save VR layout: ");
				bepInExWarningLogInterpolatedStringHandler.AppendFormatted(ex.GetBaseException().Message);
			}
			logger.LogWarning(bepInExWarningLogInterpolatedStringHandler);
			return false;
		}
		finally
		{
			config.SaveOnConfigSet = saveOnConfigSet;
		}
	}
}
