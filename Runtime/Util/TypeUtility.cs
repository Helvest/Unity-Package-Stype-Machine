using System;

namespace HFSM
{
internal static class TypeUtility
{
	/// <summary>
	/// Returns the type of an instance, or the instance itself if it already is a Type.
	/// Without this, passing typeof(Foo) to a generic overload would give System.RuntimeType.
	/// </summary>
	public static Type GetTypeId<T>(T instance)
	{
		return instance as Type ?? instance.GetType();
	}
}
}