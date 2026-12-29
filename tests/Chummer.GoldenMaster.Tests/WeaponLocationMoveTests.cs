using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class WeaponLocationMoveTests
	{
		// The Gear has a location of the same name: moving the one of the Weapons leaves it alone.
		[Theory]
		[InlineData("Belt", "Car", "Car, Belt, Home")]
		[InlineData("Belt", "Home", "Car, Home, Belt")]
		[InlineData("Home", "Belt", "Home, Belt, Car")]
		public void AMovedLocationStaysOnce(string moved, string target, string expected)
		{
			string[] locations = { "Belt", "Car", "Home" };
			string[] saved = null, shown = null, gear = null;

			FormHost.Result result = FormHost.Shared.Run("weapon locations", run =>
			{
				Character character = new Character();
				character.WeaponLocations.AddRange(locations);
				character.Locations.AddRange(locations);
				using (TreeView tree = TreeFunctionTests.NewTree("Weapons", "Belt", "Car", "Home"))
				{
					TreeNode[] nodes = FormHost.Nodes(tree.Nodes).ToArray();
					foreach (TreeNode node in nodes)
						node.Tag = node.Text;
					tree.SelectedNode = nodes.Single(node => node.Text == moved);

					new MainController(character).MoveWeaponRoot(0, nodes.Single(node => node.Text == target), tree);

					shown = FormHost.Nodes(tree.Nodes).Select(node => node.Text).ToArray();
				}
				saved = character.WeaponLocations.ToArray();
				gear = character.Locations.ToArray();
				return null;
			});

			Assert.Null(result.Error);
			Assert.Equal(expected, string.Join(", ", saved));
			Assert.Equal("Weapons, " + expected, string.Join(", ", shown));
			Assert.Equal(locations, gear);
		}
	}
}
