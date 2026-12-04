using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Facepunch;
using HarmonyLib;

namespace Carbon.Extensions;

public static class AccessToolsEx
{
	private static Dictionary<string, Type> searchCache = new Dictionary<string, Type>();

	public static Type TypeByName(string name)
	{
		if (searchCache.TryGetValue(name, out var value))
		{
			return value;
		}
		return searchCache[name] = Type.GetType(name, throwOnError: false) ?? AccessTools.TypeByName(name) ?? SearchTypeByName(name);
	}

	private static Type SearchTypeByName(string name)
	{
		Type type = Type.GetType(name, throwOnError: false);
		if (type != null)
		{
			return type;
		}
		if (name.Contains('`'))
		{
			if (name.Contains("["))
			{
				name = name.Replace("[", "<").Replace("]", ">");
			}
			int num = name.IndexOf('<');
			if (num >= 0)
			{
				string text = name;
				if (text[text.Length - 1] == '>')
				{
					string text2 = name.Substring(0, num);
					PooledList<string> val = Pool.Get<PooledList<string>>();
					try
					{
						SplitGenericArguments(name.Substring(num + 1, name.Length - num - 2), (List<string>)(object)val);
						Type[] array = ((IEnumerable<string>)val).Select(TypeByName).ToArray();
						if (array.Any((Type x) => x == null))
						{
							Logger.Warn("AccessTools.TypeByName: Failed to resolve one or more generic arguments for " + name);
							return null;
						}
						Type type2 = AccessTools.TypeByName(text2) ?? FindTypeByFullName(text2);
						if (type2 == null)
						{
							Logger.Warn("AccessTools.TypeByName: Could not find generic type definition " + text2);
							return null;
						}
						if (!type2.IsGenericTypeDefinition)
						{
							type2 = type2.GetGenericTypeDefinition();
						}
						try
						{
							return type2.MakeGenericType(array);
						}
						catch (Exception ex)
						{
							Logger.Error("AccessTools.TypeByName: Failed to MakeGenericType for " + name + " - " + ex.Message);
						}
					}
					finally
					{
						((IDisposable)val)?.Dispose();
					}
					goto IL_01d9;
				}
			}
			return FindTypeByFullName(name);
		}
		goto IL_01d9;
		IL_01d9:
		IEnumerable<Type> source = AccessTools.AllTypes();
		type = source.FirstOrDefault((Type t) => t.FullName == name);
		if (type != null)
		{
			return type;
		}
		return source.FirstOrDefault((Type t) => t.Name == name) ?? FindTypeByFullName(name);
	}

	private static Type FindTypeByFullName(string name)
	{
		if (!name.Contains('/'))
		{
			return null;
		}
		string reflectionName = name.Replace('/', '+');
		return AccessTools.TypeByName(reflectionName) ?? AccessTools.AllTypes().FirstOrDefault((Type t) => t.FullName == reflectionName);
	}

	private static void SplitGenericArguments(string value, List<string> output)
	{
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < value.Length; i++)
		{
			switch (value[i])
			{
			case '<':
				num++;
				break;
			case '>':
				num--;
				break;
			case ',':
				if (num == 0)
				{
					int num3 = num2;
					output.Add(value.Substring(num3, i - num3).Trim());
					num2 = i + 1;
				}
				break;
			}
		}
		output.Add(value.Substring(num2).Trim());
	}

	public static IEnumerable<Type> AllTypes()
	{
		return AllAssemblies().SelectMany((Assembly a) => GetTypesFromAssembly(a));
	}

	public static Type[] GetTypesFromAssembly(Assembly assembly)
	{
		try
		{
			return assembly.GetTypes();
		}
		catch (ReflectionTypeLoadException ex)
		{
			return ex.Types.Where((Type type) => (object)type != null).ToArray();
		}
	}

	public static IEnumerable<Assembly> AllAssemblies()
	{
		return from a in AppDomain.CurrentDomain.GetAssemblies()
			where !a.FullName.StartsWith("Microsoft.VisualStudio")
			select a;
	}

	public static IEnumerable<Type> GetConstraints(Type type)
	{
		Type[] genericArguments = type.GetGenericArguments();
		if (genericArguments.Count() > 1)
		{
			throw new Exception("GetConstraints only supports generics with one type");
		}
		Type type2 = genericArguments.First();
		return type2.GetGenericParameterConstraints();
	}

	public static IEnumerable<Type> MatchConstrains(IEnumerable<Type> constrains)
	{
		IEnumerable<Type> interfaces = constrains.Where((Type x) => x.IsInterface);
		Type @base = constrains.Single((Type x) => !x.IsInterface);
		return from type in AllTypes()
			where type.IsSubclassOf(@base) && type.GetInterfaces().Intersect(interfaces).Any()
			select type;
	}

	public static CodeInstruction WithLabel(this CodeInstruction instruction, Label label)
	{
		instruction.labels.Add(label);
		return instruction;
	}
}
