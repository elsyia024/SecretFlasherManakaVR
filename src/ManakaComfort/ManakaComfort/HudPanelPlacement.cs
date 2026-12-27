using HarmonyLib;
using SecretFlasherManakaVR.Runtime;
using UnityEngine;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.Runtime.VrUiBridge), "ApplyPanelTransform")]
internal static class HudPanelPlacement
{
	internal static Vector3 OriginalPosition;

	internal static Vector3 OriginalScale;

	internal static float EditorDepth;

	internal static float EditorRatio = 1f;

	private static void Postfix(VrRuntimeSettings settings, GameObject ___panelObject, ref Vector3 ___currentPanelPosition, ref Vector3 ___currentPanelScale, Quaternion ___currentPanelRotation, int ___currentTextureWidth, int ___currentTextureHeight)
	{
		if (!(___panelObject == null) && ___currentTextureWidth > 0 && ___currentTextureHeight > 0)
		{
			OriginalPosition = ___currentPanelPosition;
			OriginalScale = ___currentPanelScale;
			float num = Mathf.Max(0.25f, settings.VrUiDistance);
			EditorDepth = Mathf.Max(-0.29999998f, Mathf.Min(0f, 0.45f - num));
			EditorRatio = (num + EditorDepth) / num;
			float z = Mathf.Max(EditorDepth, (float)HudTuning.Read(6) * 0.01f);
			float num2 = (float)HudTuning.Read(0) * 0.01f;
			___currentPanelPosition += ___currentPanelRotation * new Vector3(OriginalScale.x * (float)HudTuning.Read(1) * 0.01f, OriginalScale.y * (float)HudTuning.Read(2) * 0.01f, z);
			___currentPanelScale = new Vector3(OriginalScale.x * num2, OriginalScale.y * num2, OriginalScale.z);
			___panelObject.transform.position = ___currentPanelPosition;
			___panelObject.transform.localScale = ___currentPanelScale;
		}
	}
}
