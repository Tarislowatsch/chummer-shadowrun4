using System;
using System.Linq;
using System.Reflection;

namespace Chummer.GoldenMaster.Tests
{
	// - Stryker sets the active mutant in a static field of the test's AppDomain only
	// - LanguageWorker.Enter copies it over: a worker domain would run every mutant off
	// - without Stryker both methods do nothing
	public static class ActiveMutant
	{
		public static object Read(Assembly mutated)
		{
			FieldInfo field = Field(mutated);
			return field == null ? null : field.GetValue(null);
		}

		public static void Write(Assembly mutated, object value)
		{
			FieldInfo field = Field(mutated);
			if (field != null)
				field.SetValue(null, value);
		}

		// Stryker picks a new namespace for the type on every run.
		private static FieldInfo Field(Assembly mutated)
		{
			Type control = mutated.GetTypes().FirstOrDefault(type => type.Name == "MutantControl");
			if (control == null)
				return null;
			return control.GetField("ActiveMutant", BindingFlags.Public | BindingFlags.Static);
		}
	}
}
