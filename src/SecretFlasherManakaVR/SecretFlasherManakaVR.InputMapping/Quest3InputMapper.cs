using ExposureUnnoticed2.Scripts.Base;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3InputMapper
{
	private const float VirtualMouseScrollStep = 60f;

	private const float ModeButtonShortPressSeconds = 1.5f;

	private bool l3PressOverlappedR3;

	private bool r3PressOverlappedL3;

	private bool stickClickComboConsumed;

	private bool leftGripRightGripComboConsumed;

	private Quest3Button? activeMomentaryModeButton;

	private readonly bool[] suppressedFaceButtonsUntilUp = new bool[4];

	private bool suppressRightTriggerUntilUp;

	private bool suppressRightStickUntilNeutral;

	public Quest3ControllerMode ControllerMode { get; private set; }

	public bool IsCursorMode { get; private set; }

	public Quest3VirtualInputState Map(Quest3InputSnapshot snapshot, Quest3ButtonTrackerSet buttons, Quest3UiContext uiContext, ModConfig settings, Quest3VirtualInputState state)
	{
		state.BeginFrame();
		state.Snapshot = snapshot;
		state.UiContext = uiContext;
		state.LeftStick = snapshot.Left.Stick;
		state.RightStick = snapshot.Right.Stick;
		if (!snapshot.IsFresh || !snapshot.IsAnyControllerConnected)
		{
			state.ControllerMode = ControllerMode;
			state.IsCursorMode = IsCursorMode;
			return state;
		}
		bool suppressRightStickClick = UpdateModes(snapshot, buttons, uiContext, settings.Quest3RightStickDeadzone.Value, state);
		state.ControllerMode = ControllerMode;
		state.IsCursorMode = IsCursorMode;
		ApplySuppressedInputs(snapshot, settings.Quest3RightStickDeadzone.Value, state);
		if (!IsCursorMode)
		{
			MapModeButtons(snapshot, suppressRightStickClick, state);
		}
		if (IsCursorMode)
		{
			MapCursorMode(snapshot, uiContext, settings, suppressRightStickClick, state);
			return state;
		}
		MapControllerMode(snapshot, buttons, uiContext, settings, state);
		return state;
	}

	private bool UpdateModes(Quest3InputSnapshot snapshot, Quest3ButtonTrackerSet buttons, Quest3UiContext uiContext, float rightStickDeadzone, Quest3VirtualInputState state)
	{
		Quest3ButtonTracker quest3ButtonTracker = buttons[Quest3Button.LeftStickClick];
		Quest3ButtonTracker quest3ButtonTracker2 = buttons[Quest3Button.RightStickClick];
		if (quest3ButtonTracker.IsDownFrame)
		{
			l3PressOverlappedR3 = quest3ButtonTracker2.IsDown;
		}
		if (quest3ButtonTracker2.IsDownFrame)
		{
			r3PressOverlappedL3 = quest3ButtonTracker.IsDown;
		}
		if (quest3ButtonTracker.IsDown && quest3ButtonTracker2.IsDown)
		{
			l3PressOverlappedR3 = true;
			r3PressOverlappedL3 = true;
			if (!stickClickComboConsumed)
			{
				IsCursorMode = !IsCursorMode;
				activeMomentaryModeButton = null;
				SetControllerMode(Quest3ControllerMode.Mode0);
				stickClickComboConsumed = true;
			}
		}
		if (quest3ButtonTracker.IsUpFrame)
		{
			if (!l3PressOverlappedR3)
			{
				VrRuntimeState.RequestRecenter();
			}
			l3PressOverlappedR3 = false;
		}
		if (quest3ButtonTracker2.IsUpFrame)
		{
			r3PressOverlappedL3 = false;
		}
		if (!quest3ButtonTracker.IsDown && !quest3ButtonTracker2.IsDown)
		{
			stickClickComboConsumed = false;
		}
		bool result = quest3ButtonTracker2.IsDown && (r3PressOverlappedL3 || stickClickComboConsumed);
		if (IsCursorMode)
		{
			return result;
		}
		Quest3ButtonTracker quest3ButtonTracker3 = buttons[Quest3Button.LeftGrip];
		Quest3ButtonTracker quest3ButtonTracker4 = buttons[Quest3Button.LeftTrigger];
		Quest3ButtonTracker quest3ButtonTracker5 = buttons[Quest3Button.RightGrip];
		Quest3ButtonTracker quest3ButtonTracker6 = buttons[Quest3Button.RightTrigger];
		bool flag = uiContext.Kind == Quest3UiContextKind.Menu;
		bool flag2 = IsAnyFaceButtonDownFrame(buttons) || quest3ButtonTracker6.IsDownFrame;
		bool flag3 = snapshot.PressedAbxyCount > 0 || quest3ButtonTracker6.IsDown;
		if (!flag && ControllerMode == Quest3ControllerMode.Mode0 && quest3ButtonTracker3.IsDown && quest3ButtonTracker5.IsDown)
		{
			leftGripRightGripComboConsumed = true;
		}
		if (ControllerMode == Quest3ControllerMode.Mode0)
		{
			if (!flag && quest3ButtonTracker4.IsDown && (flag2 || (quest3ButtonTracker4.IsDownFrame && flag3)))
			{
				BeginMomentaryMode(Quest3Button.LeftTrigger, Quest3ControllerMode.Mode1);
			}
			else if (!flag && quest3ButtonTracker3.IsDown && (flag2 || (quest3ButtonTracker3.IsDownFrame && flag3)))
			{
				BeginMomentaryMode(Quest3Button.LeftGrip, Quest3ControllerMode.Mode2);
			}
		}
		if (quest3ButtonTracker4.IsUpFrame)
		{
			if (activeMomentaryModeButton.GetValueOrDefault() == Quest3Button.LeftTrigger)
			{
				EndMomentaryMode(snapshot, rightStickDeadzone);
			}
			else if (!flag && quest3ButtonTracker4.WasShortPress(1.5f))
			{
				state.Gamepad.Press(Quest3VirtualGamepadButton.Start);
			}
		}
		if (quest3ButtonTracker3.IsUpFrame)
		{
			if (activeMomentaryModeButton.GetValueOrDefault() == Quest3Button.LeftGrip)
			{
				EndMomentaryMode(snapshot, rightStickDeadzone);
			}
			else if (!flag && !leftGripRightGripComboConsumed && quest3ButtonTracker3.WasShortPress(1.5f))
			{
				state.Gamepad.Press(Quest3VirtualGamepadButton.Select);
			}
			leftGripRightGripComboConsumed = false;
		}
		if (!IsMappedRightTriggerPressed(snapshot))
		{
			return result;
		}
		if (ControllerMode == Quest3ControllerMode.Mode1 && quest3ButtonTracker6.IsDownFrame)
		{
			PressSemanticInput(state, Quest3SemanticInput.DrinkWater);
		}
		else if (ControllerMode == Quest3ControllerMode.Mode2 && quest3ButtonTracker6.IsDownFrame)
		{
			PressSemanticInput(state, Quest3SemanticInput.EyeMask);
		}
		return result;
	}

	private void MapModeButtons(Quest3InputSnapshot snapshot, bool suppressRightStickClick, Quest3VirtualInputState state)
	{
		if (state.ControllerMode == Quest3ControllerMode.Mode0)
		{
			if (state.UiContext.Kind != Quest3UiContextKind.Menu && snapshot.IsPressed(Quest3Button.LeftGrip) && snapshot.IsPressed(Quest3Button.RightGrip))
			{
				state.Gamepad.Press(Quest3VirtualGamepadButton.L3);
			}
			else if (snapshot.IsPressed(Quest3Button.RightGrip))
			{
				state.Gamepad.Press(Quest3VirtualGamepadButton.R1);
			}
			if (IsMappedRightTriggerPressed(snapshot))
			{
				state.Gamepad.Press(Quest3VirtualGamepadButton.R2);
			}
			if (!suppressRightStickClick && snapshot.IsPressed(Quest3Button.RightStickClick))
			{
				state.Gamepad.Press(Quest3VirtualGamepadButton.L1);
			}
		}
		else if (!suppressRightStickClick && snapshot.IsPressed(Quest3Button.RightStickClick))
		{
			state.Gamepad.Press(Quest3VirtualGamepadButton.L1);
		}
	}

	private void MapControllerMode(Quest3InputSnapshot snapshot, Quest3ButtonTrackerSet buttons, Quest3UiContext uiContext, ModConfig settings, Quest3VirtualInputState state)
	{
		if (uiContext.Kind == Quest3UiContextKind.Menu)
		{
			MapMenuPanelSticks(snapshot, uiContext, settings, state);
			MapMenuPanelButtons(snapshot, state.Gamepad);
		}
		if (ControllerMode == Quest3ControllerMode.Mode1)
		{
			MapAbxyToDPad(snapshot, state.Gamepad);
		}
		else
		{
			MapAbxyToPsFaceButtons(snapshot, state.Gamepad);
		}
		if (ControllerMode == Quest3ControllerMode.Mode2)
		{
			state.Gamepad.Press(Quest3VirtualGamepadButton.L2);
			if (snapshot.IsPressed(Quest3Button.RightGrip))
			{
				state.Gamepad.Press(Quest3VirtualGamepadButton.R1);
			}
		}
		else if (ControllerMode == Quest3ControllerMode.Mode1 && snapshot.IsPressed(Quest3Button.RightGrip))
		{
			state.Gamepad.Press(Quest3VirtualGamepadButton.R1);
		}
		if (uiContext.Kind == Quest3UiContextKind.Circle && ControllerMode != 0 && MappedFaceButtonCount(snapshot) == 1 && (IsMappedFaceButtonPressed(snapshot, Quest3Button.A) || IsMappedFaceButtonPressed(snapshot, Quest3Button.B)))
		{
			state.SwapMoveAndCameraSticks = true;
		}
	}

	private static void MapMenuPanelSticks(Quest3InputSnapshot snapshot, Quest3UiContext uiContext, ModConfig settings, Quest3VirtualInputState state)
	{
		state.LeftStick = Vector2.zero;
		state.RightStick = Vector2.zero;
		Quest3StickDirection quest3StickDirection = ResolveStickDirection(snapshot.Left.Stick, settings.Quest3RightStickDeadzone.Value, settings.Quest3RightStickDiagonalGuardDegrees.Value);
		if (uiContext.ShouldScrollChildScrollRect)
		{
			AddScrollDirection(state, quest3StickDirection);
		}
		if (!uiContext.ShouldScrollChildScrollRect || (quest3StickDirection != Quest3StickDirection.Up && quest3StickDirection != Quest3StickDirection.Down))
		{
			PressDPadDirection(state.Gamepad, quest3StickDirection);
		}
	}

	private static void MapMenuPanelButtons(Quest3InputSnapshot snapshot, Quest3VirtualGamepadState gamepad)
	{
		if (snapshot.IsPressed(Quest3Button.LeftGrip))
		{
			gamepad.Press(Quest3VirtualGamepadButton.L1);
		}
		if (snapshot.IsPressed(Quest3Button.LeftTrigger))
		{
			gamepad.Press(Quest3VirtualGamepadButton.L2);
		}
	}

	private static void PressDPadDirection(Quest3VirtualGamepadState gamepad, Quest3StickDirection direction)
	{
		switch (direction)
		{
		case Quest3StickDirection.Up:
			gamepad.Press(Quest3VirtualGamepadButton.DPadUp);
			break;
		case Quest3StickDirection.Down:
			gamepad.Press(Quest3VirtualGamepadButton.DPadDown);
			break;
		case Quest3StickDirection.Left:
			gamepad.Press(Quest3VirtualGamepadButton.DPadLeft);
			break;
		case Quest3StickDirection.Right:
			gamepad.Press(Quest3VirtualGamepadButton.DPadRight);
			break;
		}
	}

	private static void AddScrollDirection(Quest3VirtualInputState state, Quest3StickDirection direction)
	{
		switch (direction)
		{
		case Quest3StickDirection.Up:
			state.AddMouseScroll(60f);
			break;
		case Quest3StickDirection.Down:
			state.AddMouseScroll(-60f);
			break;
		}
	}

	private static void AddChildSliderDirection(Quest3VirtualInputState state, Quest3StickDirection direction)
	{
		switch (direction)
		{
		case Quest3StickDirection.Left:
			state.ChildSliderDelta = -1f;
			break;
		case Quest3StickDirection.Right:
			state.ChildSliderDelta = 1f;
			break;
		}
	}

	private void BeginMomentaryMode(Quest3Button modeButton, Quest3ControllerMode mode)
	{
		activeMomentaryModeButton = modeButton;
		SetControllerMode(mode);
	}

	private void EndMomentaryMode(Quest3InputSnapshot snapshot, float rightStickDeadzone)
	{
		activeMomentaryModeButton = null;
		SetControllerMode(Quest3ControllerMode.Mode0);
		SuppressActionInputsIfHeld(snapshot);
		suppressRightStickUntilNeutral = snapshot.Right.Stick.magnitude > rightStickDeadzone;
	}

	private void SuppressActionInputsIfHeld(Quest3InputSnapshot snapshot)
	{
		SuppressFaceButtonIfHeld(snapshot, Quest3Button.A);
		SuppressFaceButtonIfHeld(snapshot, Quest3Button.B);
		SuppressFaceButtonIfHeld(snapshot, Quest3Button.X);
		SuppressFaceButtonIfHeld(snapshot, Quest3Button.Y);
		if (snapshot.IsPressed(Quest3Button.RightTrigger))
		{
			suppressRightTriggerUntilUp = true;
		}
	}

	private void SuppressFaceButtonIfHeld(Quest3InputSnapshot snapshot, Quest3Button button)
	{
		if (snapshot.IsPressed(button))
		{
			suppressedFaceButtonsUntilUp[(int)button] = true;
		}
	}

	private void ApplySuppressedInputs(Quest3InputSnapshot snapshot, float rightStickDeadzone, Quest3VirtualInputState state)
	{
		UpdateFaceButtonSuppression(snapshot, Quest3Button.A);
		UpdateFaceButtonSuppression(snapshot, Quest3Button.B);
		UpdateFaceButtonSuppression(snapshot, Quest3Button.X);
		UpdateFaceButtonSuppression(snapshot, Quest3Button.Y);
		if (suppressRightTriggerUntilUp && !snapshot.IsPressed(Quest3Button.RightTrigger))
		{
			suppressRightTriggerUntilUp = false;
		}
		if (suppressRightStickUntilNeutral)
		{
			if (snapshot.Right.Stick.magnitude <= rightStickDeadzone)
			{
				suppressRightStickUntilNeutral = false;
			}
			else
			{
				state.RightStick = Vector2.zero;
			}
		}
	}

	private void UpdateFaceButtonSuppression(Quest3InputSnapshot snapshot, Quest3Button button)
	{
		if (suppressedFaceButtonsUntilUp[(int)button] && !snapshot.IsPressed(button))
		{
			suppressedFaceButtonsUntilUp[(int)button] = false;
		}
	}

	private bool IsMappedFaceButtonPressed(Quest3InputSnapshot snapshot, Quest3Button button)
	{
		if (snapshot.IsPressed(button))
		{
			return !suppressedFaceButtonsUntilUp[(int)button];
		}
		return false;
	}

	private bool IsMappedRightTriggerPressed(Quest3InputSnapshot snapshot)
	{
		if (snapshot.IsPressed(Quest3Button.RightTrigger))
		{
			return !suppressRightTriggerUntilUp;
		}
		return false;
	}

	private int MappedFaceButtonCount(Quest3InputSnapshot snapshot)
	{
		int num = 0;
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.A))
		{
			num++;
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.B))
		{
			num++;
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.X))
		{
			num++;
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.Y))
		{
			num++;
		}
		return num;
	}

	private static bool IsAnyFaceButtonDownFrame(Quest3ButtonTrackerSet buttons)
	{
		if (!buttons[Quest3Button.A].IsDownFrame && !buttons[Quest3Button.B].IsDownFrame && !buttons[Quest3Button.X].IsDownFrame)
		{
			return buttons[Quest3Button.Y].IsDownFrame;
		}
		return true;
	}

	private void SetControllerMode(Quest3ControllerMode mode)
	{
		if (ControllerMode != mode)
		{
			ControllerMode = mode;
		}
	}

	private void MapCursorMode(Quest3InputSnapshot snapshot, Quest3UiContext uiContext, ModConfig settings, bool suppressRightStickClick, Quest3VirtualInputState state)
	{
		if (snapshot.IsPressed(Quest3Button.RightTrigger))
		{
			state.PressMouseButton(0);
			state.Press(InputManager.InputType.LeftClick);
		}
		if (snapshot.IsPressed(Quest3Button.LeftTrigger))
		{
			state.Gamepad.Press((uiContext.Kind == Quest3UiContextKind.Menu) ? Quest3VirtualGamepadButton.L2 : Quest3VirtualGamepadButton.Start);
		}
		if (snapshot.IsPressed(Quest3Button.LeftGrip))
		{
			PressSemanticInput(state, Quest3SemanticInput.Left);
		}
		if (snapshot.IsPressed(Quest3Button.RightGrip))
		{
			PressSemanticInput(state, Quest3SemanticInput.Right);
		}
		if (!suppressRightStickClick && snapshot.IsPressed(Quest3Button.RightStickClick))
		{
			state.Gamepad.Press(Quest3VirtualGamepadButton.L1);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.A))
		{
			PressSemanticInput(state, Quest3SemanticInput.Confirm);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.B))
		{
			PressSemanticInput(state, Quest3SemanticInput.Cancel);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.Y))
		{
			state.Gamepad.Press(Quest3VirtualGamepadButton.Square);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.X))
		{
			state.Gamepad.Press(Quest3VirtualGamepadButton.Triangle);
		}
		state.CursorStickDirection = ResolveStickDirection(snapshot.Left.Stick, settings.Quest3RightStickDeadzone.Value, settings.Quest3RightStickDiagonalGuardDegrees.Value);
		if (uiContext.ShouldScrollChildScrollRect)
		{
			state.LeftStick = Vector2.zero;
			AddScrollDirection(state, state.CursorStickDirection);
			if (uiContext.ShouldDriveChildSlider)
			{
				AddChildSliderDirection(state, state.CursorStickDirection);
			}
		}
	}

	private static Quest3StickDirection ResolveStickDirection(Vector2 stick, float deadzone, float diagonalGuardDegrees)
	{
		if (stick.magnitude < deadzone)
		{
			return Quest3StickDirection.None;
		}
		float num = Mathf.Abs(stick.x);
		float num2 = Mathf.Abs(stick.y);
		if (Mathf.Abs(Mathf.Atan2(num2, num) * 57.29578f - 45f) <= diagonalGuardDegrees)
		{
			return Quest3StickDirection.None;
		}
		if (num > num2)
		{
			if (!(stick.x < 0f))
			{
				return Quest3StickDirection.Right;
			}
			return Quest3StickDirection.Left;
		}
		if (!(stick.y > 0f))
		{
			return Quest3StickDirection.Down;
		}
		return Quest3StickDirection.Up;
	}

	private static void PressSemanticInput(Quest3VirtualInputState state, Quest3SemanticInput input)
	{
		switch (input)
		{
		case Quest3SemanticInput.Left:
			PressAll(state, InputManager.InputType.UiRingLeft, InputManager.InputType.TabLeft, InputManager.InputType.Tab2Left);
			break;
		case Quest3SemanticInput.Right:
			PressAll(state, InputManager.InputType.UiRingRight, InputManager.InputType.TabRight, InputManager.InputType.Tab2Right);
			break;
		case Quest3SemanticInput.Confirm:
			PressAll(state, InputManager.InputType.Interact, InputManager.InputType.Accept);
			break;
		case Quest3SemanticInput.Cancel:
			PressAll(state, InputManager.InputType.Cancel, InputManager.InputType.SystemMenu);
			break;
		case Quest3SemanticInput.EyeMask:
			state.Press(InputManager.InputType.EyeMask);
			break;
		case Quest3SemanticInput.DrinkWater:
			state.Press(InputManager.InputType.DrinkWater);
			break;
		case Quest3SemanticInput.Up:
		case Quest3SemanticInput.Down:
			break;
		}
	}

	private static void PressAll(Quest3VirtualInputState state, params InputManager.InputType[] types)
	{
		for (int i = 0; i < types.Length; i++)
		{
			state.Press(types[i]);
		}
	}

	private void MapAbxyToDPad(Quest3InputSnapshot snapshot, Quest3VirtualGamepadState gamepad)
	{
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.X))
		{
			gamepad.Press(Quest3VirtualGamepadButton.DPadUp);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.A))
		{
			gamepad.Press(Quest3VirtualGamepadButton.DPadDown);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.Y))
		{
			gamepad.Press(Quest3VirtualGamepadButton.DPadLeft);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.B))
		{
			gamepad.Press(Quest3VirtualGamepadButton.DPadRight);
		}
	}

	private void MapAbxyToPsFaceButtons(Quest3InputSnapshot snapshot, Quest3VirtualGamepadState gamepad)
	{
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.X))
		{
			gamepad.Press(Quest3VirtualGamepadButton.Triangle);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.A))
		{
			gamepad.Press(Quest3VirtualGamepadButton.Cross);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.Y))
		{
			gamepad.Press(Quest3VirtualGamepadButton.Square);
		}
		if (IsMappedFaceButtonPressed(snapshot, Quest3Button.B))
		{
			gamepad.Press(Quest3VirtualGamepadButton.Circle);
		}
	}
}
