using ExposureUnnoticed2.Object3D.Player.Scripts;
using ExposureUnnoticed2.ObjectUI.InventoryPanel;
using HarmonyLib;
using SecretFlasherManakaVR.InputMapping;
using SecretFlasherManakaVR.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.Runtime.VrUiBridge), "UpdateAnchor")]
internal static class MenuAnchor
{
	private static SecretFlasherManakaVR.Runtime.VrUiBridge bridge;

	private static int scene;

	private static bool fixedPose;

	private static Vector3 position;

	private static Quaternion rotation;

	private static void Postfix(SecretFlasherManakaVR.Runtime.VrUiBridge __instance, ref Vector3 ___uiPosition, ref Quaternion ___uiRotation)
	{
		InventoryPanelView instance = InventoryPanelView.Instance;
		SecretFlasherManakaVR.InputMapping.Quest3UiContext uiContext = SecretFlasherManakaVR.InputMapping.Quest3InputSystem.Current.UiContext;
		GameObject gameObject = uiContext?.MenuPanelObject;
		bool flag = uiContext != null && uiContext.Kind == SecretFlasherManakaVR.InputMapping.Quest3UiContextKind.Menu && gameObject != null && gameObject.activeInHierarchy;
		if (PlayerController.Instance == null || (!flag && (instance == null || !instance.gameObject.activeInHierarchy)))
		{
			fixedPose = false;
			return;
		}
		int handle = SceneManager.GetActiveScene().handle;
		if (!fixedPose || bridge != __instance || scene != handle)
		{
			bridge = __instance;
			scene = handle;
			fixedPose = true;
			rotation = ___uiRotation;
			position = ___uiPosition + rotation * (Vector3.forward * 0.45f);
		}
		___uiPosition = position;
		___uiRotation = rotation;
	}
}
