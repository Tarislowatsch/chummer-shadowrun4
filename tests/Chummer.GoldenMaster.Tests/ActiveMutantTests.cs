using System;
using System.Reflection;
using Chummer.GoldenMaster.Tests.StrykerStandIn;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class ActiveMutantTests
	{
		private static readonly Assembly StandIn = typeof(MutantControl).Assembly;

		[Fact]
		public void TheValueReachesAnotherDomain()
		{
			AppDomain domain = AppDomain.CreateDomain(
				"ActiveMutantTests", null, AppDomain.CurrentDomain.SetupInformation);
			MutantControl.ActiveMutant = 7;
			try
			{
				Receiver receiver = (Receiver)domain.CreateInstanceAndUnwrap(
					typeof(Receiver).Assembly.FullName, typeof(Receiver).FullName);
				Assert.Equal("-2 -> 7", receiver.Receive(ActiveMutant.Read(StandIn)));
			}
			finally
			{
				MutantControl.ActiveMutant = -2;
				AppDomain.Unload(domain);
			}
		}

		[Fact]
		public void WithoutStrykerNothingHappens()
		{
			Assembly plain = typeof(object).Assembly;
			Assert.Null(ActiveMutant.Read(plain));
			ActiveMutant.Write(plain, 7);
		}

		public sealed class Receiver : MarshalByRefObject
		{
			public string Receive(object value)
			{
				int before = MutantControl.ActiveMutant;
				ActiveMutant.Write(StandIn, value);
				return before + " -> " + MutantControl.ActiveMutant;
			}
		}
	}
}

namespace Chummer.GoldenMaster.Tests.StrykerStandIn
{
	// Shaped like the type Stryker 4.16 compiles into the mutated assembly.
	public static class MutantControl
	{
		public static int ActiveMutant = -2;
	}
}
