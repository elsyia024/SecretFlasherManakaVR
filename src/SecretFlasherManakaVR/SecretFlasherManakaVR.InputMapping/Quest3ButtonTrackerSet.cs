namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3ButtonTrackerSet
{
	private readonly Quest3ButtonTracker[] trackers;

	public Quest3ButtonTracker this[Quest3Button button] => trackers[(int)button];

	public Quest3ButtonTrackerSet()
	{
		trackers = new Quest3ButtonTracker[11];
		for (int i = 0; i < trackers.Length; i++)
		{
			trackers[i] = new Quest3ButtonTracker();
		}
	}

	public void Update(Quest3InputSnapshot snapshot)
	{
		for (int i = 0; i < trackers.Length; i++)
		{
			trackers[i].Update(snapshot.IsPressed((Quest3Button)i));
		}
	}
}
