namespace SecretFlasherManakaVR.InputMapping;

internal readonly struct Quest3InputSnapshot
{
	public Quest3ControllerState Left { get; }

	public Quest3ControllerState Right { get; }

	public bool IsFresh { get; }

	public string Source { get; }

	public bool IsAnyControllerConnected
	{
		get
		{
			if (!Left.IsConnected)
			{
				return Right.IsConnected;
			}
			return true;
		}
	}

	public int PressedAbxyCount
	{
		get
		{
			int num = 0;
			if (IsPressed(Quest3Button.A))
			{
				num++;
			}
			if (IsPressed(Quest3Button.B))
			{
				num++;
			}
			if (IsPressed(Quest3Button.X))
			{
				num++;
			}
			if (IsPressed(Quest3Button.Y))
			{
				num++;
			}
			return num;
		}
	}

	public Quest3InputSnapshot(Quest3ControllerState left, Quest3ControllerState right, bool isFresh, string source)
	{
		Left = left;
		Right = right;
		IsFresh = isFresh;
		Source = source ?? string.Empty;
	}

	public bool IsPressed(Quest3Button button)
	{
		return button switch
		{
			Quest3Button.A => Right.PrimaryButton, 
			Quest3Button.B => Right.SecondaryButton, 
			Quest3Button.X => Left.PrimaryButton, 
			Quest3Button.Y => Left.SecondaryButton, 
			Quest3Button.LeftMenu => Left.MenuButton, 
			Quest3Button.LeftGrip => Left.Grip, 
			Quest3Button.RightGrip => Right.Grip, 
			Quest3Button.LeftTrigger => Left.Trigger, 
			Quest3Button.RightTrigger => Right.Trigger, 
			Quest3Button.LeftStickClick => Left.StickClick, 
			Quest3Button.RightStickClick => Right.StickClick, 
			_ => false, 
		};
	}
}
