using SecretFlasherManakaVR.OpenVR;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

internal readonly struct Quest3ControllerState
{
	public bool IsConnected { get; }

	public bool HasPose { get; }

	public OpenVRPose Pose { get; }

	public bool PrimaryButton { get; }

	public bool SecondaryButton { get; }

	public bool MenuButton { get; }

	public bool Grip { get; }

	public bool Trigger { get; }

	public float TriggerValue { get; }

	public bool StickClick { get; }

	public Vector2 Stick { get; }

	public static Quest3ControllerState Disconnected { get; } = new Quest3ControllerState(isConnected: false, hasPose: false, OpenVRPose.Invalid("Disconnected"), primaryButton: false, secondaryButton: false, menuButton: false, grip: false, trigger: false, 0f, stickClick: false, Vector2.zero);


	public Quest3ControllerState(bool isConnected, bool hasPose, OpenVRPose pose, bool primaryButton, bool secondaryButton, bool menuButton, bool grip, bool trigger, float triggerValue, bool stickClick, Vector2 stick)
	{
		IsConnected = isConnected;
		HasPose = hasPose;
		Pose = pose;
		PrimaryButton = primaryButton;
		SecondaryButton = secondaryButton;
		MenuButton = menuButton;
		Grip = grip;
		Trigger = trigger;
		TriggerValue = triggerValue;
		StickClick = stickClick;
		Stick = stick;
	}
}
