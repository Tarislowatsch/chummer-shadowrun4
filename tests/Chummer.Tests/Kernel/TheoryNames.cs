using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Chummer.Tests.Kernel
{
	// - the names xUnit shows for theory cases, built by xUnit's own formatter
	public static class TheoryNames
	{
		public sealed class Collision
		{
			public Collision(string method, string name, int count)
			{
				Method = method;
				Name = name;
				Count = count;
			}

			public string Method { get; }

			public string Name { get; }

			public int Count { get; }
		}

		public static IEnumerable<MethodInfo> RunnableTheories => TheoriesIn(CasePins.RunnableTypes);

		// - xUnit runs no test in an abstract class: the detection probes live there
		// - inherited too: a concrete class runs the theories of its base as its own
		public static IEnumerable<MethodInfo> TheoriesIn(IEnumerable<Type> types)
		{
			return CasePins.TestMethods(types.Where(type => !type.IsAbstract), inherited: true);
		}

		// - public so the detection tests can drive it with probe methods
		public static IReadOnlyList<Collision> CollisionsAmong(IEnumerable<MethodInfo> theories)
		{
			return theories
				.SelectMany(method => NamesOf(method)
					.GroupBy(name => name, StringComparer.Ordinal)
					.Where(group => group.Count() > 1)
					.Select(group => new Collision(KeyOf(method), group.Key, group.Count())))
				.ToArray();
		}

		// - sees only a string argument under RepoRoot: arrays, "/" paths and %TEMP% paths pass
		public static IReadOnlyList<string> TakingAbsolutePaths(IEnumerable<MethodInfo> theories)
		{
			return theories
				.Where(method => RowsOf(method).SelectMany(row => row.OfType<string>())
					.Any(argument => argument.StartsWith(DataPaths.RepoRoot, StringComparison.OrdinalIgnoreCase)))
				.Select(KeyOf)
				.ToArray();
		}

		// - "Class.Method", as failures name a theory
		public static string KeyOf(MethodInfo theory)
		{
			return theory.ReflectedType.Name + "." + theory.Name;
		}

		public static IEnumerable<object[]> RowsOf(MethodInfo theory)
		{
			return theory.GetCustomAttributes<DataAttribute>().SelectMany(data => data.GetData(theory));
		}

		public static IEnumerable<string> NamesOf(MethodInfo theory)
		{
			IMethodInfo wrapped = Reflector.Wrap(theory);
			return RowsOf(theory)
				.Select(arguments => wrapped.GetDisplayNameWithArguments(theory.Name, arguments, null));
		}
	}
}
