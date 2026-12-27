using HarmonyLib;
using SecretFlasherManakaVR.InputMapping;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.InputMapping.Quest3ModeStatusOverlay), "Tick")]
internal static class WheelLabel
{
	private static void Postfix()
	{
		DeckDisplay.Draw();
	}
}
