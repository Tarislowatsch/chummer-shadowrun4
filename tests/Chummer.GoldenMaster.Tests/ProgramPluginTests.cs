using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// A program brings its plugins along for free: which ones depends on who runs it.
	[Collection(AppHost.Collection)]
	public class ProgramPluginTests
	{
		[Theory]
		[InlineData("Human", 3, false, false, "Copy Protection 3, Registration 0")]
		[InlineData("Human", 0, false, false, "Copy Protection 1, Registration 0")]
		[InlineData("Human", 3, true, false, "")]
		[InlineData("Human", 3, false, true, "")]
		[InlineData("A.I.", 3, false, false, "Copy Protection 3, Registration 0")]
		[InlineData("A.I.", 3, false, true, "Ergonomic 0, Optimization 3")]
		[InlineData("A.I.", 0, false, true, "Ergonomic 0, Optimization 1")]
		public void AProgramBringsItsPlugins(string metatype, int rating, bool hacked, bool inherent, string expected)
		{
			Character character = new Character { Metatype = metatype };
			if (!character.Options.Books.Contains("UN"))
				character.Options.Books.Add("UN");
			Gear program = new Gear(character);

			program.Create(CreateBaseline.Record("gear", "Analyze"), character, rating, new List<Weapon>(), "", hacked, inherent);

			Assert.Equal(expected, string.Join(", ", program.Children.Select(plugin => plugin.Name + " " + plugin.Rating)));
			Assert.All(program.Children, plugin =>
			{
				Assert.Same(program, plugin.Parent);
				Assert.Equal("0 0 0 0 0 [0]", string.Join(" ", plugin.Avail, plugin.Cost, plugin.Cost3, plugin.Cost6,
					plugin.Cost10, plugin.Capacity));
			});
		}
	}
}
