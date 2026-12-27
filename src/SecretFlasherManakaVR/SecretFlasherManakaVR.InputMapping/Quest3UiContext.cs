using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3UiContext
{
	public Quest3UiContextKind Kind { get; }

	public string MenuPanelTypeName { get; }

	public GameObject? MenuPanelObject { get; }

	public bool ShouldScrollChildScrollRect { get; }

	public bool ShouldDriveChildSlider { get; }

	public static Quest3UiContext None { get; } = new Quest3UiContext(Quest3UiContextKind.None);


	public static Quest3UiContext Menu { get; } = new Quest3UiContext(Quest3UiContextKind.Menu);


	public static Quest3UiContext Circle { get; } = new Quest3UiContext(Quest3UiContextKind.Circle);


	private Quest3UiContext(Quest3UiContextKind kind, string menuPanelTypeName = "", GameObject? menuPanelObject = null, bool shouldScrollChildScrollRect = false, bool shouldDriveChildSlider = false)
	{
		Kind = kind;
		MenuPanelTypeName = menuPanelTypeName;
		MenuPanelObject = menuPanelObject;
		ShouldScrollChildScrollRect = shouldScrollChildScrollRect;
		ShouldDriveChildSlider = shouldDriveChildSlider;
	}

	public static Quest3UiContext ForMenu(string menuPanelTypeName, GameObject? menuPanelObject, bool shouldScrollChildScrollRect, bool shouldDriveChildSlider)
	{
		return new Quest3UiContext(Quest3UiContextKind.Menu, menuPanelTypeName, menuPanelObject, shouldScrollChildScrollRect, shouldDriveChildSlider);
	}
}
