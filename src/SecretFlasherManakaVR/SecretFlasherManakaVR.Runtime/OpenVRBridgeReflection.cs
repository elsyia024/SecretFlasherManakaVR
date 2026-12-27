using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class OpenVRBridgeReflection
{
	private static readonly string[] PoseMethodNames = new string[7] { "TryGetHmdPose", "TryGetHeadPose", "TryGetPose", "GetHmdPose", "GetHeadPose", "GetPose", "WaitGetPoses" };

	private static readonly string[] SubmitMethodNames = new string[4] { "Submit", "SubmitEye", "SubmitTexture", "SubmitRenderTexture" };

	private static readonly string[] ProjectionMethodNames = new string[3] { "TryGetProjectionMatrix", "GetProjectionMatrix", "GetProjection" };

	private readonly object bridge;

	private readonly Type bridgeType;

	public OpenVRBridgeReflection(object bridge)
	{
		this.bridge = bridge;
		bridgeType = bridge.GetType();
	}

	public bool Initialize(bool autoStartSteamVR, IVrRuntimeLogger logger, out string message)
	{
		message = string.Empty;
		MethodInfo methodInfo = FindMethod("Initialize", "Init", "Start");
		if (methodInfo == null)
		{
			logger.Warning("OpenVR bridge reflection did not find an Initialize/Init/Start method; checking readiness properties.");
			return ReadBoolProperty("IsInitialized", "Initialized", "IsAvailable", "Available", fallback: true);
		}
		object obj;
		try
		{
			logger.Info($"Invoking reflected OpenVR bridge initialization method: {bridgeType.FullName}.{methodInfo.Name}.");
			object[] parameters = BuildArguments(methodInfo, autoStartSteamVR);
			obj = methodInfo.Invoke(bridge, parameters);
		}
		catch (Exception ex)
		{
			message = ex.ToString();
			logger.Error("Reflected OpenVR bridge initialization failed.", ex);
			return false;
		}
		if (TryReadInitResult(obj, out var success, out message))
		{
			return success;
		}
		if (obj is bool)
		{
			return (bool)obj;
		}
		return ReadBoolProperty("IsInitialized", "Initialized", "IsAvailable", "Available", fallback: true);
	}

	public bool IsReady()
	{
		return ReadBoolProperty("IsInitialized", "Initialized", "IsAvailable", "Available", fallback: true);
	}

	public bool TryGetRecommendedRenderTargetSize(out int width, out int height)
	{
		width = 0;
		height = 0;
		MethodInfo methodInfo = FindMethod("GetRecommendedRenderTargetSize", "GetRenderTargetSize", "GetRecommendedSize");
		if (methodInfo == null)
		{
			return false;
		}
		object[] array = new object[methodInfo.GetParameters().Length];
		try
		{
			object value = methodInfo.Invoke(bridge, array);
			if (ReadWidthHeight(value, out width, out height))
			{
				return true;
			}
			if (array.Length >= 2)
			{
				width = Convert.ToInt32(array[0]);
				height = Convert.ToInt32(array[1]);
				return width > 0 && height > 0;
			}
		}
		catch
		{
			return false;
		}
		return false;
	}

	public bool TryGetHmdPose(out RuntimePose pose)
	{
		pose = RuntimePose.Identity;
		for (int i = 0; i < PoseMethodNames.Length; i++)
		{
			MethodInfo methodInfo = FindMethod(PoseMethodNames[i]);
			if (!(methodInfo == null) && TryInvokePoseMethod(methodInfo, out pose))
			{
				return true;
			}
		}
		return false;
	}

	public bool TryGetProjectionMatrix(RuntimeEye eye, float nearClip, float farClip, out Matrix4x4 projection)
	{
		projection = Matrix4x4.identity;
		for (int i = 0; i < ProjectionMethodNames.Length; i++)
		{
			MethodInfo methodInfo = FindMethod(ProjectionMethodNames[i]);
			if (!(methodInfo == null) && TryInvokeProjectionMethod(methodInfo, eye, nearClip, farClip, out projection))
			{
				return true;
			}
		}
		return false;
	}

	public float GetIpdMeters(float fallback)
	{
		MethodInfo methodInfo = FindMethod("GetIpdMeters", "GetIPD", "GetIpd", "GetInterpupillaryDistance");
		if (methodInfo != null && methodInfo.GetParameters().Length == 0)
		{
			try
			{
				return Convert.ToSingle(methodInfo.Invoke(bridge, null));
			}
			catch
			{
				return fallback;
			}
		}
		return ReadFloatProperty(fallback, "IpdMeters", "IPD", "Ipd", "InterpupillaryDistance");
	}

	public bool Submit(RuntimeEye eye, RenderTexture texture)
	{
		if (texture == null)
		{
			return false;
		}
		int i;
		for (i = 0; i < SubmitMethodNames.Length; i++)
		{
			MethodInfo[] array = (from method in bridgeType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				where method.Name == SubmitMethodNames[i]
				select method).ToArray();
			for (int j = 0; j < array.Length; j++)
			{
				if (TryInvokeSubmitMethod(array[j], eye, texture))
				{
					return true;
				}
			}
		}
		return false;
	}

	public void BeginFrame()
	{
		MethodInfo methodInfo = FindMethod("BeginFrame", "ClearLastSubmittedFrame");
		if (methodInfo == null || methodInfo.GetParameters().Length != 0)
		{
			return;
		}
		try
		{
			methodInfo.Invoke(bridge, null);
		}
		catch
		{
		}
	}

	public string GetLastError()
	{
		object obj = ReadMember(bridgeType, bridge, "LastError", "Error", "ErrorMessage", "LastSubmitError");
		if (obj != null)
		{
			return obj.ToString();
		}
		return string.Empty;
	}

	public void Shutdown()
	{
		MethodInfo methodInfo = FindMethod("Shutdown", "Dispose", "Stop");
		if (methodInfo == null || methodInfo.GetParameters().Length != 0)
		{
			return;
		}
		try
		{
			methodInfo.Invoke(bridge, null);
		}
		catch
		{
		}
	}

	private bool TryInvokePoseMethod(MethodInfo method, out RuntimePose pose)
	{
		pose = RuntimePose.Identity;
		ParameterInfo[] parameters = method.GetParameters();
		object[] array = new object[parameters.Length];
		try
		{
			object obj = method.Invoke(bridge, array);
			if (obj is bool && parameters.Length != 0)
			{
				if (!(bool)obj)
				{
					return false;
				}
				return TryReadPose(array[0], out pose);
			}
			if (TryReadPose(obj, out pose))
			{
				return true;
			}
		}
		catch
		{
			return false;
		}
		return false;
	}

	private bool TryInvokeProjectionMethod(MethodInfo method, RuntimeEye eye, float nearClip, float farClip, out Matrix4x4 projection)
	{
		projection = Matrix4x4.identity;
		ParameterInfo[] parameters = method.GetParameters();
		object[] array = new object[parameters.Length];
		if (!FillProjectionArguments(parameters, array, eye, nearClip, farClip))
		{
			return false;
		}
		try
		{
			object obj = method.Invoke(bridge, array);
			if (obj is bool)
			{
				if (!(bool)obj)
				{
					return false;
				}
				for (int i = 0; i < array.Length; i++)
				{
					if (array[i] is Matrix4x4)
					{
						projection = (Matrix4x4)array[i];
						return true;
					}
				}
				return false;
			}
			if (obj is Matrix4x4)
			{
				projection = (Matrix4x4)obj;
				return true;
			}
		}
		catch
		{
			return false;
		}
		return false;
	}

	private bool TryInvokeSubmitMethod(MethodInfo method, RuntimeEye eye, RenderTexture texture)
	{
		ParameterInfo[] parameters = method.GetParameters();
		object[] array = new object[parameters.Length];
		if (!FillSubmitArguments(parameters, array, eye, texture))
		{
			return false;
		}
		try
		{
			object obj = method.Invoke(bridge, array);
			return !(obj is bool) || (bool)obj;
		}
		catch
		{
			return false;
		}
	}

	private bool FillProjectionArguments(ParameterInfo[] parameters, object[] args, RuntimeEye eye, float nearClip, float farClip)
	{
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		for (int i = 0; i < parameters.Length; i++)
		{
			Type parameterType = GetParameterType(parameters[i]);
			if (!flag && TryMakeEyeArgument(parameterType, eye, out args[i]))
			{
				flag = true;
				continue;
			}
			if (!flag2 && IsFloatLike(parameterType))
			{
				args[i] = ConvertNumber(nearClip, parameterType);
				flag2 = true;
				continue;
			}
			if (!flag3 && IsFloatLike(parameterType))
			{
				args[i] = ConvertNumber(farClip, parameterType);
				flag3 = true;
				continue;
			}
			if (parameters[i].ParameterType.IsByRef)
			{
				args[i] = null;
				continue;
			}
			return false;
		}
		return flag && flag2 && flag3;
	}

	private bool FillSubmitArguments(ParameterInfo[] parameters, object[] args, RuntimeEye eye, RenderTexture texture)
	{
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		bool flag4 = false;
		for (int i = 0; i < parameters.Length; i++)
		{
			Type parameterType = GetParameterType(parameters[i]);
			if (!flag && TryMakeEyeArgument(parameterType, eye, out args[i]))
			{
				flag = true;
				continue;
			}
			if (!flag2 && parameterType.IsAssignableFrom(texture.GetType()))
			{
				args[i] = texture;
				flag2 = true;
				continue;
			}
			if (!flag2 && parameterType == typeof(Texture))
			{
				args[i] = texture;
				flag2 = true;
				continue;
			}
			if (!flag2 && parameterType == typeof(IntPtr))
			{
				args[i] = texture.GetNativeTexturePtr();
				flag2 = true;
				continue;
			}
			if (!flag3 && IsIntegerLike(parameterType))
			{
				args[i] = ConvertNumber(texture.width, parameterType);
				flag3 = true;
				continue;
			}
			if (!flag4 && IsIntegerLike(parameterType))
			{
				args[i] = ConvertNumber(texture.height, parameterType);
				flag4 = true;
				continue;
			}
			return false;
		}
		return flag && flag2;
	}

	private object[] BuildArguments(MethodInfo method, bool autoStartSteamVR)
	{
		ParameterInfo[] parameters = method.GetParameters();
		object[] array = new object[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			Type parameterType = GetParameterType(parameters[i]);
			if (parameterType == typeof(bool))
			{
				array[i] = autoStartSteamVR;
			}
			else
			{
				array[i] = (parameterType.IsValueType ? Activator.CreateInstance(parameterType) : null);
			}
		}
		return array;
	}

	private bool TryMakeEyeArgument(Type parameterType, RuntimeEye eye, out object value)
	{
		value = null;
		if (parameterType.IsEnum)
		{
			string value2 = ((eye == RuntimeEye.Left) ? "Left" : "Right");
			value = Enum.Parse(parameterType, value2);
			return true;
		}
		if (parameterType == typeof(string))
		{
			value = ((eye == RuntimeEye.Left) ? "Left" : "Right");
			return true;
		}
		if (IsIntegerLike(parameterType))
		{
			value = ConvertNumber((int)eye, parameterType);
			return true;
		}
		return false;
	}

	private bool TryReadInitResult(object result, out bool success, out string message)
	{
		success = false;
		message = string.Empty;
		if (result == null)
		{
			return false;
		}
		Type type = result.GetType();
		object obj = ReadMember(type, result, "Success", "Succeeded", "IsSuccess", "IsInitialized");
		object obj2 = ReadMember(type, result, "Message", "ErrorMessage", "Error", "FailureReason");
		if (obj == null)
		{
			return false;
		}
		success = Convert.ToBoolean(obj);
		message = ((obj2 == null) ? string.Empty : obj2.ToString());
		return true;
	}

	private bool TryReadPose(object value, out RuntimePose pose)
	{
		pose = RuntimePose.Identity;
		if (value == null)
		{
			return false;
		}
		Type type = value.GetType();
		object obj = ReadMember(type, value, "Position", "HeadPosition", "HmdPosition", "LocalPosition");
		object obj2 = ReadMember(type, value, "Rotation", "HeadRotation", "HmdRotation", "LocalRotation");
		object obj3 = ReadMember(type, value, "IsValid", "Valid", "PoseIsValid");
		if (obj is Vector3)
		{
			pose.Position = (Vector3)obj;
		}
		if (obj2 is Quaternion)
		{
			pose.Rotation = (Quaternion)obj2;
		}
		pose.IsValid = obj3 == null || Convert.ToBoolean(obj3);
		return pose.IsValid;
	}

	private bool ReadWidthHeight(object value, out int width, out int height)
	{
		width = 0;
		height = 0;
		if (value == null)
		{
			return false;
		}
		if (value is Vector2Int vector2Int)
		{
			width = vector2Int.x;
			height = vector2Int.y;
			if (width > 0)
			{
				return height > 0;
			}
			return false;
		}
		if (value is Vector2 vector)
		{
			width = Mathf.RoundToInt(vector.x);
			height = Mathf.RoundToInt(vector.y);
			if (width > 0)
			{
				return height > 0;
			}
			return false;
		}
		Type type = value.GetType();
		object obj = ReadMember(type, value, "Width", "width", "X", "x");
		object obj2 = ReadMember(type, value, "Height", "height", "Y", "y");
		if (obj == null || obj2 == null)
		{
			return false;
		}
		width = Convert.ToInt32(obj);
		height = Convert.ToInt32(obj2);
		if (width > 0)
		{
			return height > 0;
		}
		return false;
	}

	private object ReadMember(Type type, object instance, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			PropertyInfo property = type.GetProperty(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null)
			{
				return property.GetValue(instance, null);
			}
			FieldInfo field = type.GetField(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return field.GetValue(instance);
			}
		}
		return null;
	}

	private bool ReadBoolProperty(string name1, string name2, string name3, string name4, bool fallback)
	{
		object obj = ReadMember(bridgeType, bridge, name1, name2, name3, name4);
		if (obj != null)
		{
			return Convert.ToBoolean(obj);
		}
		return fallback;
	}

	private float ReadFloatProperty(float fallback, params string[] names)
	{
		object obj = ReadMember(bridgeType, bridge, names);
		if (obj != null)
		{
			return Convert.ToSingle(obj);
		}
		return fallback;
	}

	private MethodInfo FindMethod(params string[] names)
	{
		MethodInfo[] methods = bridgeType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < names.Length; i++)
		{
			for (int j = 0; j < methods.Length; j++)
			{
				if (methods[j].Name == names[i])
				{
					return methods[j];
				}
			}
		}
		return null;
	}

	private static Type GetParameterType(ParameterInfo parameter)
	{
		Type parameterType = parameter.ParameterType;
		if (!parameterType.IsByRef)
		{
			return parameterType;
		}
		return parameterType.GetElementType();
	}

	private static bool IsFloatLike(Type type)
	{
		if (!(type == typeof(float)))
		{
			return type == typeof(double);
		}
		return true;
	}

	private static bool IsIntegerLike(Type type)
	{
		if (!(type == typeof(int)) && !(type == typeof(uint)) && !(type == typeof(long)) && !(type == typeof(ulong)) && !(type == typeof(short)))
		{
			return type == typeof(ushort);
		}
		return true;
	}

	private static object ConvertNumber(float value, Type type)
	{
		return Convert.ChangeType(value, type);
	}

	private static object ConvertNumber(int value, Type type)
	{
		return Convert.ChangeType(value, type);
	}
}
