using System.Collections.Generic;
using ExposureUnnoticed2.Scripts.Base;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3VirtualInputState
{
	private readonly HashSet<InputManager.InputType> previousInputButtons = new HashSet<InputManager.InputType>();

	private readonly HashSet<InputManager.InputType> currentInputButtons = new HashSet<InputManager.InputType>();

	private readonly Dictionary<InputManager.InputType, int> inputHeldFrames = new Dictionary<InputManager.InputType, int>();

	private readonly HashSet<int> previousMouseButtons = new HashSet<int>();

	private readonly HashSet<int> currentMouseButtons = new HashSet<int>();

	public Quest3ControllerMode ControllerMode { get; set; }

	public bool IsCursorMode { get; set; }

	public Vector2 LeftStick { get; set; }

	public Vector2 RightStick { get; set; }

	public bool SwapMoveAndCameraSticks { get; set; }

	public Quest3StickDirection CursorStickDirection { get; set; }

	public Quest3UiContext UiContext { get; set; } = Quest3UiContext.None;


	public Quest3InputSnapshot Snapshot { get; set; }

	public Quest3VirtualGamepadState Gamepad { get; } = new Quest3VirtualGamepadState();


	public bool HasVirtualMousePosition { get; set; }

	public Vector3 VirtualMousePosition { get; set; }

	public Vector2 MouseScrollDelta { get; set; }

	public float ChildSliderDelta { get; set; }

	public void BeginFrame()
	{
		CopySet(currentInputButtons, previousInputButtons);
		CopySet(currentMouseButtons, previousMouseButtons);
		currentInputButtons.Clear();
		currentMouseButtons.Clear();
		LeftStick = Vector2.zero;
		RightStick = Vector2.zero;
		SwapMoveAndCameraSticks = false;
		CursorStickDirection = Quest3StickDirection.None;
		UiContext = Quest3UiContext.None;
		Gamepad.Clear();
		HasVirtualMousePosition = false;
		VirtualMousePosition = Vector3.zero;
		MouseScrollDelta = Vector2.zero;
		ChildSliderDelta = 0f;
	}

	public void Press(InputManager.InputType type)
	{
		if (type != InputManager.InputType.None && currentInputButtons.Add(type))
		{
			inputHeldFrames[type] = ((!previousInputButtons.Contains(type) || !inputHeldFrames.TryGetValue(type, out var value)) ? 1 : (value + 1));
		}
	}

	public void PressMouseButton(int button)
	{
		currentMouseButtons.Add(button);
	}

	public void AddMouseScroll(float deltaY)
	{
		MouseScrollDelta += new Vector2(0f, deltaY);
	}

	public bool IsInputDown(InputManager.InputType type)
	{
		return currentInputButtons.Contains(type);
	}

	public bool IsInputDownFrame(InputManager.InputType type)
	{
		if (currentInputButtons.Contains(type))
		{
			return !previousInputButtons.Contains(type);
		}
		return false;
	}

	public bool IsInputUpFrame(InputManager.InputType type)
	{
		if (!currentInputButtons.Contains(type))
		{
			return previousInputButtons.Contains(type);
		}
		return false;
	}

	public bool IsInputDownLongRepeat(InputManager.InputType type, int overCount, int interval)
	{
		if (!currentInputButtons.Contains(type))
		{
			return false;
		}
		if (!inputHeldFrames.TryGetValue(type, out var value))
		{
			return false;
		}
		if (value == 1)
		{
			return true;
		}
		if (value >= overCount && interval > 0)
		{
			return (value - overCount) % interval == 0;
		}
		return false;
	}

	public bool IsInputLongDown(InputManager.InputType type, int longCount)
	{
		if (currentInputButtons.Contains(type) && inputHeldFrames.TryGetValue(type, out var value))
		{
			return value >= longCount;
		}
		return false;
	}

	public bool IsMouseButtonDown(int button)
	{
		return currentMouseButtons.Contains(button);
	}

	public bool IsMouseButtonDownFrame(int button)
	{
		if (currentMouseButtons.Contains(button))
		{
			return !previousMouseButtons.Contains(button);
		}
		return false;
	}

	public bool IsMouseButtonUpFrame(int button)
	{
		if (!currentMouseButtons.Contains(button))
		{
			return previousMouseButtons.Contains(button);
		}
		return false;
	}

	private static void CopySet<T>(HashSet<T> source, HashSet<T> destination)
	{
		destination.Clear();
		foreach (T item in source)
		{
			destination.Add(item);
		}
	}
}
