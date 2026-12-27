namespace SecretFlasherManakaVR.OpenVR;

public readonly struct OpenVRInitResult
{
	public bool IsSuccess { get; }

	public uint RecommendedWidth { get; }

	public uint RecommendedHeight { get; }

	public string Error { get; }

	public OpenVRInitResult(bool isSuccess, uint recommendedWidth, uint recommendedHeight, string error)
	{
		IsSuccess = isSuccess;
		RecommendedWidth = recommendedWidth;
		RecommendedHeight = recommendedHeight;
		Error = error ?? string.Empty;
	}

	public static OpenVRInitResult Success(uint recommendedWidth, uint recommendedHeight)
	{
		return new OpenVRInitResult(isSuccess: true, recommendedWidth, recommendedHeight, string.Empty);
	}

	public static OpenVRInitResult Failure(string error)
	{
		return new OpenVRInitResult(isSuccess: false, 0u, 0u, error);
	}
}
