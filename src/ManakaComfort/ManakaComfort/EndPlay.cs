using HarmonyLib;
using SecretFlasherManakaVR.Runtime;

namespace ManakaComfort;

[HarmonyPatch(typeof(VrRuntimeManager), "Shutdown")]
internal static class EndPlay
{
	private static void Prefix()
	{
		SprintInput.Reset();
		PlayView.Stop();
	}
}
