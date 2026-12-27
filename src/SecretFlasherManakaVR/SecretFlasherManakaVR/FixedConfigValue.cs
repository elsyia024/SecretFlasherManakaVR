namespace SecretFlasherManakaVR;

public sealed class FixedConfigValue<T>
{
	public T Value { get; }

	public FixedConfigValue(T value)
	{
		Value = value;
	}
}
