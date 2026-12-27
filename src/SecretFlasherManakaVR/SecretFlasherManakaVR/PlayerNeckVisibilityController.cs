using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using ExposureUnnoticed2.Object3D.Player.Scripts;
using UnityEngine;

namespace SecretFlasherManakaVR;

internal static class PlayerNeckVisibilityController
{
	private const float NeckHiddenScale = 0.02f;

	private static Transform? neck;

	private static bool desiredHidden;

	private static int desiredFrame = -1;

	private static bool scaleActive;

	private static bool scaleModeLogged;

	private static Vector3 originalNeckScale;

	public static void CapturePlayer(PlayerAvatarObjectReferencer referencer)
	{
		Restore();
		desiredHidden = false;
		desiredFrame = -1;
		neck = ((referencer == null) ? null : referencer.Neck);
	}

	public static void SetDesired(bool shouldHide)
	{
		desiredHidden = shouldHide && neck != null && Plugin.Settings != null && Plugin.Settings.HidePlayerNeckInVrFirstPerson.Value;
		desiredFrame = Time.frameCount;
		if (!desiredHidden)
		{
			Restore();
		}
	}

	public static void BeginVrEyeRender()
	{
		try
		{
			if (!ShouldHideForCurrentRender())
			{
				Restore();
			}
			else
			{
				ApplyScale();
			}
		}
		catch (Exception t)
		{
			Restore();
			ManualLogSource logger = Plugin.Logger;
			bool isEnabled;
			BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(38, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("Player neck render-scope hide failed. ");
				bepInExWarningLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger.LogWarning(bepInExWarningLogInterpolatedStringHandler);
		}
	}

	public static void EndVrEyeRender()
	{
		Restore();
	}

	private static bool ShouldHideForCurrentRender()
	{
		if (desiredHidden && desiredFrame == Time.frameCount && neck != null && Plugin.Settings != null)
		{
			return Plugin.Settings.HidePlayerNeckInVrFirstPerson.Value;
		}
		return false;
	}

	private static void ApplyScale()
	{
		if (neck == null)
		{
			return;
		}
		if (!scaleActive)
		{
			originalNeckScale = neck.localScale;
			scaleActive = true;
			if (!scaleModeLogged)
			{
				Plugin.Logger.LogInfo("Player neck hide uses render-scoped neck bone scaling.");
				scaleModeLogged = true;
			}
		}
		neck.localScale = originalNeckScale * 0.02f;
	}

	private static void Restore()
	{
		if (scaleActive)
		{
			if (neck != null)
			{
				neck.localScale = originalNeckScale;
			}
			scaleActive = false;
		}
	}
}
