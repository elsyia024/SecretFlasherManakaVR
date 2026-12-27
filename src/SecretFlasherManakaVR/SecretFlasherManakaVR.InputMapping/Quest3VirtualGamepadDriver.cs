using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3VirtualGamepadDriver
{
	private Gamepad? gamepad;

	private bool creationFailed;

	public void Tick(Quest3VirtualInputState state)
	{
		if (EnsureDevice())
		{
			Gamepad? obj = gamepad;
			GamepadState state2 = BuildState(state);
			InputSystem.QueueStateEvent(obj, state2);
			obj.MakeCurrent();
		}
	}

	public void Shutdown()
	{
		if (gamepad == null)
		{
			return;
		}
		try
		{
			InputSystem.RemoveDevice(gamepad);
		}
		catch (Exception t)
		{
			ManualLogSource logger = Plugin.Logger;
			bool isEnabled;
			BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(40, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("Quest 3 virtual gamepad removal failed. ");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger.LogError(bepInExErrorLogInterpolatedStringHandler);
		}
		gamepad = null;
	}

	private bool EnsureDevice()
	{
		if (gamepad != null)
		{
			return true;
		}
		if (creationFailed)
		{
			return false;
		}
		try
		{
			gamepad = InputSystem.AddDevice<Gamepad>("SecretFlasherManakaVR Gamepad");
			gamepad.MakeCurrent();
			Plugin.Logger.LogInfo("Quest 3 virtual gamepad device created.");
			return true;
		}
		catch (Exception t)
		{
			creationFailed = true;
			ManualLogSource logger = Plugin.Logger;
			bool isEnabled;
			BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(48, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("Quest 3 virtual gamepad device creation failed. ");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(t);
			}
			logger.LogError(bepInExErrorLogInterpolatedStringHandler);
			return false;
		}
	}

	private static GamepadState BuildState(Quest3VirtualInputState state)
	{
		Vector2 leftStick = state.LeftStick;
		Vector2 vector = state.RightStick;
		if (state.SwapMoveAndCameraSticks)
		{
			leftStick = state.RightStick;
			vector = state.LeftStick;
		}
		if (!state.IsCursorMode && state.ControllerMode == Quest3ControllerMode.Mode0 && PlayerHeadPoseController.ShouldSuppressMode0RightStickY)
		{
			vector.y = 0f;
		}
		GamepadState gamepadState = default(GamepadState);
		gamepadState.leftStick = leftStick;
		gamepadState.rightStick = (state.IsCursorMode ? Vector2.zero : vector);
		GamepadState state2 = gamepadState;
		ApplyPressedButtons(ref state2, state.Gamepad);
		return state2;
	}

	private static void ApplyPressedButtons(ref GamepadState state, Quest3VirtualGamepadState buttons)
	{
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.Cross);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.Circle);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.Square);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.Triangle);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.DPadUp);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.DPadDown);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.DPadLeft);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.DPadRight);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.L1);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.L2);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.R1);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.R2);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.L3);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.R3);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.Start);
		ApplyButtonIfPressed(ref state, buttons, Quest3VirtualGamepadButton.Select);
	}

	private static void ApplyButtonIfPressed(ref GamepadState state, Quest3VirtualGamepadState buttons, Quest3VirtualGamepadButton button)
	{
		if (buttons.IsPressed(button))
		{
			ApplyButton(ref state, button);
		}
	}

	private static void ApplyButton(ref GamepadState state, Quest3VirtualGamepadButton button)
	{
		switch (button)
		{
		case Quest3VirtualGamepadButton.Cross:
			state = state.WithButton(GamepadButton.South);
			break;
		case Quest3VirtualGamepadButton.Circle:
			state = state.WithButton(GamepadButton.East);
			break;
		case Quest3VirtualGamepadButton.Square:
			state = state.WithButton(GamepadButton.West);
			break;
		case Quest3VirtualGamepadButton.Triangle:
			state = state.WithButton(GamepadButton.North);
			break;
		case Quest3VirtualGamepadButton.DPadUp:
			state = state.WithButton(GamepadButton.DpadUp);
			break;
		case Quest3VirtualGamepadButton.DPadDown:
			state = state.WithButton(GamepadButton.DpadDown);
			break;
		case Quest3VirtualGamepadButton.DPadLeft:
			state = state.WithButton(GamepadButton.DpadLeft);
			break;
		case Quest3VirtualGamepadButton.DPadRight:
			state = state.WithButton(GamepadButton.DpadRight);
			break;
		case Quest3VirtualGamepadButton.L1:
			state = state.WithButton(GamepadButton.LeftShoulder);
			break;
		case Quest3VirtualGamepadButton.L2:
			state.leftTrigger = 1f;
			break;
		case Quest3VirtualGamepadButton.R1:
			state = state.WithButton(GamepadButton.RightShoulder);
			break;
		case Quest3VirtualGamepadButton.R2:
			state.rightTrigger = 1f;
			break;
		case Quest3VirtualGamepadButton.L3:
			state = state.WithButton(GamepadButton.LeftStick);
			break;
		case Quest3VirtualGamepadButton.R3:
			state = state.WithButton(GamepadButton.RightStick);
			break;
		case Quest3VirtualGamepadButton.Start:
			state = state.WithButton(GamepadButton.Start);
			break;
		case Quest3VirtualGamepadButton.Select:
			state = state.WithButton(GamepadButton.Select);
			break;
		}
	}
}
