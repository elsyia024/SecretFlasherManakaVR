using System;
using System.Runtime.InteropServices;
using UnityEngine;
using Valve.VR;

namespace SecretFlasherManakaVR.OpenVR;

public sealed class OpenVRBridge : IOpenVRBridge, IDisposable
{
	private CVRSystem? system;

	private CVRCompositor? compositor;

	private TrackedDevicePose_t[] poses = Array.Empty<TrackedDevicePose_t>();

	private readonly TrackedDevicePose_t[] gamePoses = Array.Empty<TrackedDevicePose_t>();

	private bool initialized;

	private bool poseFrameAvailable;

	private bool hasCompositorFrameIndex;

	private uint compositorFrameIndex;

	private bool submittedLeftThisFrame;

	private bool submittedRightThisFrame;

	public bool IsInitialized => initialized;

	public string LastError { get; private set; } = string.Empty;


	public OpenVRInitResult Initialize(bool autoStartSteamVR)
	{
		if (initialized && TryGetRecommendedRenderTargetSize(out uint width, out uint height, out string _))
		{
			return OpenVRInitResult.Success(width, height);
		}
		try
		{
			if (!Valve.VR.OpenVR.IsRuntimeInstalled())
			{
				return FailInit("OpenVR runtime is not installed. Install SteamVR or place the official OpenVR runtime where it can be loaded.");
			}
			if (!autoStartSteamVR && !Valve.VR.OpenVR.IsHmdPresent())
			{
				return FailInit("No OpenVR HMD is present. SteamVR auto-start is disabled.");
			}
			EVRInitError peError = EVRInitError.None;
			system = Valve.VR.OpenVR.Init(ref peError);
			if (peError != 0 || system == null)
			{
				return FailInit("OpenVR init failed: " + ErrorName(peError));
			}
			compositor = Valve.VR.OpenVR.Compositor;
			if (compositor == null)
			{
				Shutdown();
				return FailInit("OpenVR compositor interface is not available.");
			}
			poses = new TrackedDevicePose_t[64];
			compositor.SetTrackingSpace(ETrackingUniverseOrigin.TrackingUniverseStanding);
			initialized = true;
			if (!TryGetRecommendedRenderTargetSize(out uint width2, out uint height2, out string error2))
			{
				Shutdown();
				return FailInit(error2);
			}
			LastError = string.Empty;
			return OpenVRInitResult.Success(width2, height2);
		}
		catch (DllNotFoundException ex)
		{
			return FailInit("openvr_api.dll could not be loaded: " + ex);
		}
		catch (EntryPointNotFoundException ex2)
		{
			return FailInit("The loaded openvr_api.dll is missing a required entry point: " + ex2);
		}
		catch (Exception ex3)
		{
			return FailInit("Unexpected OpenVR init failure: " + ex3);
		}
	}

	public void Shutdown()
	{
		if (!initialized && system == null && compositor == null)
		{
			return;
		}
		try
		{
			Valve.VR.OpenVR.Shutdown();
		}
		catch (Exception ex)
		{
			LastError = "OpenVR shutdown failed: " + ex;
		}
		finally
		{
			initialized = false;
			system = null;
			compositor = null;
			poses = Array.Empty<TrackedDevicePose_t>();
			poseFrameAvailable = false;
			hasCompositorFrameIndex = false;
			compositorFrameIndex = 0u;
			submittedLeftThisFrame = false;
			submittedRightThisFrame = false;
		}
	}

	public bool TryGetRecommendedRenderTargetSize(out uint width, out uint height, out string error)
	{
		width = 0u;
		height = 0u;
		if (!EnsureInitialized(out error) || system == null)
		{
			return false;
		}
		try
		{
			system.GetRecommendedRenderTargetSize(ref width, ref height);
			if (width == 0 || height == 0)
			{
				error = SetError("OpenVR returned an invalid recommended render target size.");
				return false;
			}
			error = string.Empty;
			return true;
		}
		catch (Exception ex)
		{
			error = SetError("Failed to read OpenVR render target size: " + ex.Message);
			return false;
		}
	}

	public bool TryUpdatePoses(out string error)
	{
		if (!EnsureInitialized(out error) || compositor == null)
		{
			return false;
		}
		try
		{
			EVRCompositorError eVRCompositorError = compositor.WaitGetPoses(poses, gamePoses);
			if (eVRCompositorError != 0)
			{
				error = SetError("OpenVR WaitGetPoses failed: " + eVRCompositorError);
				return false;
			}
			UpdateSubmitFrameState();
			poseFrameAvailable = true;
			error = string.Empty;
			return true;
		}
		catch (Exception ex)
		{
			error = SetError("Failed to update OpenVR poses: " + ex.Message);
			return false;
		}
	}

	public bool TryGetHmdPose(out OpenVRPose pose, out string error)
	{
		pose = OpenVRPose.Invalid("NotInitialized");
		if (!EnsureInitialized(out error))
		{
			return false;
		}
		try
		{
			if (!poseFrameAvailable && !TryUpdatePoses(out error))
			{
				return false;
			}
			TrackedDevicePose_t trackedDevicePose_t = poses[0];
			if (!trackedDevicePose_t.bDeviceIsConnected || !trackedDevicePose_t.bPoseIsValid)
			{
				error = SetError("OpenVR HMD pose is not valid: " + trackedDevicePose_t.eTrackingResult);
				pose = OpenVRPose.Invalid(trackedDevicePose_t.eTrackingResult.ToString());
				return false;
			}
			Matrix4x4 matrix4x = ToUnityMatrix(trackedDevicePose_t.mDeviceToAbsoluteTracking);
			pose = new OpenVRPose(isValid: true, trackedDevicePose_t.bDeviceIsConnected, MatrixPosition(matrix4x), MatrixRotation(matrix4x), matrix4x, trackedDevicePose_t.eTrackingResult.ToString());
			error = string.Empty;
			return true;
		}
		catch (Exception ex)
		{
			error = SetError("Failed to read OpenVR HMD pose: " + ex.Message);
			return false;
		}
	}

	public bool GetRecommendedRenderTargetSize(out uint width, out uint height)
	{
		string error;
		return TryGetRecommendedRenderTargetSize(out width, out height, out error);
	}

	public bool TryGetProjectionMatrix(OpenVREye eye, float nearClip, float farClip, out Matrix4x4 projection)
	{
		string error;
		return TryGetEyeProjection(eye, nearClip, farClip, OpenVRProjectionMode.RawSwapVertical, out projection, out error);
	}

	public Matrix4x4 GetProjectionMatrix(OpenVREye eye, float nearClip, float farClip)
	{
		if (!TryGetEyeProjection(eye, nearClip, farClip, OpenVRProjectionMode.RawSwapVertical, out Matrix4x4 projection, out string _))
		{
			return Matrix4x4.identity;
		}
		return projection;
	}

	public float GetIpdMeters()
	{
		if (!TryGetEyeToHeadTransform(OpenVREye.Left, out Vector3 position, out Quaternion rotation, out Matrix4x4 matrix, out string error) || !TryGetEyeToHeadTransform(OpenVREye.Right, out Vector3 position2, out rotation, out matrix, out error))
		{
			return 0.064f;
		}
		return Mathf.Abs(position2.x - position.x);
	}

	public bool TryGetEyeProjection(OpenVREye eye, float nearClip, float farClip, OpenVRProjectionMode mode, out Matrix4x4 projection, out string error)
	{
		projection = Matrix4x4.identity;
		if (!EnsureInitialized(out error) || system == null)
		{
			return false;
		}
		try
		{
			if (mode == OpenVRProjectionMode.ValveMatrix)
			{
				projection = ToMatrix4x4(system.GetProjectionMatrix(ToValveEye(eye), nearClip, farClip));
				error = string.Empty;
				return true;
			}
			float pfLeft = 0f;
			float pfRight = 0f;
			float pfTop = 0f;
			float pfBottom = 0f;
			system.GetProjectionRaw(ToValveEye(eye), ref pfLeft, ref pfRight, ref pfTop, ref pfBottom);
			projection = BuildUnityProjectionFromRaw(pfLeft, pfRight, pfTop, pfBottom, nearClip, farClip, mode);
			error = string.Empty;
			return true;
		}
		catch (Exception ex)
		{
			error = SetError($"Failed to read OpenVR {eye} projection: {ex.Message}");
			return false;
		}
	}

	public bool TryGetEyeToHeadTransform(OpenVREye eye, out Vector3 position, out Quaternion rotation, out Matrix4x4 matrix, out string error)
	{
		position = Vector3.zero;
		rotation = Quaternion.identity;
		matrix = Matrix4x4.identity;
		if (!EnsureInitialized(out error) || system == null)
		{
			return false;
		}
		try
		{
			matrix = ToUnityMatrix(system.GetEyeToHeadTransform(ToValveEye(eye)));
			position = MatrixPosition(matrix);
			rotation = MatrixRotation(matrix);
			error = string.Empty;
			return true;
		}
		catch (Exception ex)
		{
			error = SetError($"Failed to read OpenVR {eye} eye-to-head transform: {ex.Message}");
			return false;
		}
	}

	public void BeginFrame()
	{
		TryUpdatePoses(out string _);
	}

	public bool Submit(OpenVREye eye, RenderTexture texture)
	{
		if (texture == null)
		{
			LastError = "Cannot submit a null RenderTexture to OpenVR.";
			return false;
		}
		string error;
		return Submit(eye, texture.GetNativeTexturePtr(), QualitySettings.activeColorSpace == ColorSpace.Linear, out error);
	}

	public bool Submit(OpenVREye eye, IntPtr nativeTexturePtr)
	{
		string error;
		return Submit(eye, nativeTexturePtr, QualitySettings.activeColorSpace == ColorSpace.Linear, out error);
	}

	public bool Submit(OpenVREye eye, IntPtr nativeTexturePtr, bool isLinearColorSpace, out string error)
	{
		return Submit(eye, nativeTexturePtr, OpenVRTextureSubmitType.DirectX, isLinearColorSpace, flipV: true, out error);
	}

	public bool Submit(OpenVREye eye, IntPtr nativeTexturePtr, OpenVRTextureSubmitType submitType, bool isLinearColorSpace, out string error)
	{
		return Submit(eye, nativeTexturePtr, submitType, isLinearColorSpace, flipV: true, out error);
	}

	public bool Submit(OpenVREye eye, IntPtr nativeTexturePtr, OpenVRTextureSubmitType submitType, bool isLinearColorSpace, bool flipV, out string error)
	{
		if (!EnsureInitialized(out error) || compositor == null)
		{
			return false;
		}
		if (nativeTexturePtr == IntPtr.Zero)
		{
			error = SetError("Cannot submit a null native texture pointer to OpenVR.");
			return false;
		}
		if ((eye == OpenVREye.Left && submittedLeftThisFrame) || (eye == OpenVREye.Right && submittedRightThisFrame))
		{
			error = string.Empty;
			return true;
		}
		try
		{
			Texture_t texture_t = default(Texture_t);
			texture_t.handle = nativeTexturePtr;
			texture_t.eType = ToValveTextureType(submitType);
			texture_t.eColorSpace = EColorSpace.Auto;
			Texture_t pTexture = texture_t;
			VRTextureBounds_t vRTextureBounds_t = default(VRTextureBounds_t);
			vRTextureBounds_t.uMin = 0f;
			vRTextureBounds_t.vMin = (flipV ? 1f : 0f);
			vRTextureBounds_t.uMax = 1f;
			vRTextureBounds_t.vMax = (flipV ? 0f : 1f);
			VRTextureBounds_t pBounds = vRTextureBounds_t;
			EVRCompositorError eVRCompositorError = compositor.Submit(ToValveEye(eye), ref pTexture, ref pBounds, EVRSubmitFlags.Submit_Default);
			if (eVRCompositorError != 0)
			{
				if (eVRCompositorError == EVRCompositorError.AlreadySubmitted)
				{
					MarkEyeSubmitted(eye);
				}
				error = SetError($"OpenVR Submit({eye}) failed: {eVRCompositorError}");
				return false;
			}
			MarkEyeSubmitted(eye);
			if (eye == OpenVREye.Right)
			{
				poseFrameAvailable = false;
			}
			error = string.Empty;
			return true;
		}
		catch (Exception ex)
		{
			error = SetError($"Failed to submit {eye} texture to OpenVR: {ex.Message}");
			return false;
		}
	}

	public void PostPresentHandoff()
	{
		if (!initialized || compositor == null)
		{
			return;
		}
		try
		{
			compositor.PostPresentHandoff();
		}
		catch
		{
			SetError("OpenVR PostPresentHandoff failed.");
		}
	}

	public void Dispose()
	{
		Shutdown();
	}

	private static EVREye ToValveEye(OpenVREye eye)
	{
		if (eye != OpenVREye.Right)
		{
			return EVREye.Eye_Left;
		}
		return EVREye.Eye_Right;
	}

	private static ETextureType ToValveTextureType(OpenVRTextureSubmitType submitType)
	{
		if (submitType != OpenVRTextureSubmitType.DXGISharedHandle)
		{
			return ETextureType.DirectX;
		}
		return ETextureType.DXGISharedHandle;
	}

	private void MarkEyeSubmitted(OpenVREye eye)
	{
		if (eye == OpenVREye.Left)
		{
			submittedLeftThisFrame = true;
		}
		else
		{
			submittedRightThisFrame = true;
		}
	}

	private void UpdateSubmitFrameState()
	{
		if (compositor == null || !TryGetCompositorFrameIndex(out var frameIndex))
		{
			hasCompositorFrameIndex = false;
			submittedLeftThisFrame = false;
			submittedRightThisFrame = false;
		}
		else if (!hasCompositorFrameIndex || frameIndex != compositorFrameIndex)
		{
			hasCompositorFrameIndex = true;
			compositorFrameIndex = frameIndex;
			submittedLeftThisFrame = false;
			submittedRightThisFrame = false;
		}
	}

	private bool TryGetCompositorFrameIndex(out uint frameIndex)
	{
		frameIndex = 0u;
		if (compositor == null)
		{
			return false;
		}
		try
		{
			Compositor_FrameTiming compositor_FrameTiming = default(Compositor_FrameTiming);
			compositor_FrameTiming.m_nSize = (uint)Marshal.SizeOf<Compositor_FrameTiming>();
			Compositor_FrameTiming pTiming = compositor_FrameTiming;
			if (!compositor.GetFrameTiming(ref pTiming, 0u))
			{
				return false;
			}
			frameIndex = pTiming.m_nFrameIndex;
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static Matrix4x4 ToMatrix4x4(HmdMatrix44_t source)
	{
		Matrix4x4 identity = Matrix4x4.identity;
		identity[0, 0] = source.m0;
		identity[0, 1] = source.m1;
		identity[0, 2] = source.m2;
		identity[0, 3] = source.m3;
		identity[1, 0] = source.m4;
		identity[1, 1] = source.m5;
		identity[1, 2] = source.m6;
		identity[1, 3] = source.m7;
		identity[2, 0] = source.m8;
		identity[2, 1] = source.m9;
		identity[2, 2] = source.m10;
		identity[2, 3] = source.m11;
		identity[3, 0] = source.m12;
		identity[3, 1] = source.m13;
		identity[3, 2] = source.m14;
		identity[3, 3] = source.m15;
		return identity;
	}

	private static Matrix4x4 BuildUnityProjectionFromRaw(float leftTan, float rightTan, float topTan, float bottomTan, float nearClip, float farClip, OpenVRProjectionMode mode)
	{
		float left = leftTan * nearClip;
		float right = rightTan * nearClip;
		float num = topTan * nearClip;
		float num2 = bottomTan * nearClip;
		switch (mode)
		{
		case OpenVRProjectionMode.RawInvertVertical:
			num = 0f - num;
			num2 = 0f - num2;
			break;
		case OpenVRProjectionMode.RawNoSwap:
			return Matrix4x4.Frustum(left, right, num2, num, nearClip, farClip);
		}
		if (num < num2)
		{
			float num3 = num;
			num = num2;
			num2 = num3;
		}
		return Matrix4x4.Frustum(left, right, num2, num, nearClip, farClip);
	}

	private static Matrix4x4 ToUnityMatrix(HmdMatrix34_t source)
	{
		Matrix4x4 identity = Matrix4x4.identity;
		identity[0, 0] = source.m0;
		identity[0, 1] = source.m1;
		identity[0, 2] = 0f - source.m2;
		identity[0, 3] = source.m3;
		identity[1, 0] = source.m4;
		identity[1, 1] = source.m5;
		identity[1, 2] = 0f - source.m6;
		identity[1, 3] = source.m7;
		identity[2, 0] = 0f - source.m8;
		identity[2, 1] = 0f - source.m9;
		identity[2, 2] = source.m10;
		identity[2, 3] = 0f - source.m11;
		identity[3, 0] = 0f;
		identity[3, 1] = 0f;
		identity[3, 2] = 0f;
		identity[3, 3] = 1f;
		return identity;
	}

	private static Vector3 MatrixPosition(Matrix4x4 matrix)
	{
		return new Vector3(matrix[0, 3], matrix[1, 3], matrix[2, 3]);
	}

	private static Quaternion MatrixRotation(Matrix4x4 matrix)
	{
		Vector3 vector = new Vector3(matrix[0, 2], matrix[1, 2], matrix[2, 2]);
		Vector3 vector2 = new Vector3(matrix[0, 1], matrix[1, 1], matrix[2, 1]);
		if (vector.sqrMagnitude < 1E-06f || vector2.sqrMagnitude < 1E-06f)
		{
			return Quaternion.identity;
		}
		return Quaternion.LookRotation(vector.normalized, vector2.normalized);
	}

	private bool EnsureInitialized(out string error)
	{
		if (initialized)
		{
			error = string.Empty;
			return true;
		}
		error = SetError("OpenVR bridge is not initialized.");
		return false;
	}

	private OpenVRInitResult FailInit(string error)
	{
		LastError = error ?? string.Empty;
		initialized = false;
		return OpenVRInitResult.Failure(LastError);
	}

	private string SetError(string error)
	{
		LastError = error ?? string.Empty;
		return LastError;
	}

	private static string ErrorName(EVRInitError error)
	{
		try
		{
			return Valve.VR.OpenVR.GetStringForHmdError(error) ?? error.ToString();
		}
		catch
		{
			return error.ToString();
		}
	}
}
