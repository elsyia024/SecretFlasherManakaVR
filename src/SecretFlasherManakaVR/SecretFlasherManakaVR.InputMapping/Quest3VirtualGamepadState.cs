namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3VirtualGamepadState
{
	private ulong buttons;

	public void Clear()
	{
		buttons = 0uL;
	}

	public void Press(Quest3VirtualGamepadButton button)
	{
		buttons |= Mask(button);
	}

	public bool IsPressed(Quest3VirtualGamepadButton button)
	{
		return (buttons & Mask(button)) != 0;
	}

	private static ulong Mask(Quest3VirtualGamepadButton button)
	{
		return (ulong)(1L << (int)button);
	}
}
