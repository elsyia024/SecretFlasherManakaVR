using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3ButtonTracker
{
	private bool previous;

	private bool current;

	private float pressedAt;

	public bool IsDownFrame
	{
		get
		{
			if (current)
			{
				return !previous;
			}
			return false;
		}
	}

	public bool IsUpFrame
	{
		get
		{
			if (!current)
			{
				return previous;
			}
			return false;
		}
	}

	public bool IsDown => current;

	public float HeldSeconds
	{
		get
		{
			if (!current)
			{
				return 0f;
			}
			return Mathf.Max(0f, Time.unscaledTime - pressedAt);
		}
	}

	public bool WasLongPress(float thresholdSeconds)
	{
		if (IsUpFrame)
		{
			return Time.unscaledTime - pressedAt >= thresholdSeconds;
		}
		return false;
	}

	public bool WasShortPress(float thresholdSeconds)
	{
		if (IsUpFrame)
		{
			return Time.unscaledTime - pressedAt < thresholdSeconds;
		}
		return false;
	}

	public void Update(bool pressed)
	{
		previous = current;
		current = pressed;
		if (current && !previous)
		{
			pressedAt = Time.unscaledTime;
		}
	}
}
