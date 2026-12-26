using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.EquipmentOutfit;

namespace Chummer.GoldenMaster.Tests
{
	// What the Delete buttons for equipment take along and what they leave.
	[Collection(AppHost.Collection)]
	public class EquipmentRemovalTests
	{
		// - an item takes along whatever is inside it, and nothing else
		// - one form per tree: opening it is slow, and so is every click with much equipment
		// - all trees at once ran into the time limit of the form host under Stryker
		[Theory]
		[MemberData(nameof(FormsAndTrees))]
		public void AnItemTakesAlongWhatIsInsideIt(string fixture, string kind)
		{
			Dictionary<string, string> faults = OutcomePerCase(fixture, DeletableIn(kind),
				(character, item) => new EquipmentOutfit(character, kind), (form, character, outfit, item) =>
				{
					outfit.PickAndClick(form, item, DeleteHandler(item));
					return string.Join(", ", outfit.FaultsWithout(item, form));
				}, dialog => false, new[] { FormHost.IDYES, FormHost.IDOK });
			Assert.Equal("", Lines(faults.Where(fault => fault.Value != "")));
		}

		public static IEnumerable<object[]> FormsAndTrees()
		{
			return from fixture in new[] { DeleteButtonTests.MagicianInCreation, KarmaRaiseTests.Magician }
				from kind in Trees
				select new object[] { fixture, kind };
		}

		private static string DeleteHandler(string item)
		{
			return "cmdDelete" + ShownAs(item) + "_Click";
		}

		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation, false)]
		[InlineData(DeleteButtonTests.MagicianInCreation, true)]
		[InlineData(KarmaRaiseTests.Magician, false)]
		[InlineData(KarmaRaiseTests.Magician, true)]
		public void AnItemThatBelongsToAnotherStays(string fixture, bool ignoreRules)
		{
			EquipmentOutfit outfit = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ShowTrees(form);
				string before = Saved(character);
				foreach (string item in BroughtByAnother.Concat(new[] { "skill" }))
					outfit.PickAndClick(form, item, DeleteHandler(item));
				Assert.Equal(before, Saved(character));

				outfit.PickAndClick(form, "ware/builtin", DeleteHandler("ware/builtin"));
				// Only creation lets an ignored rule set take it.
				Assert.Equal(!ignoreRules || character.Created, Saved(character) == before);
			}, dialog => false, character =>
			{
				character.IgnoreRules = ignoreRules;
				outfit = new EquipmentOutfit(character);
				outfit.AddRefused();
			}, new[] { FormHost.IDYES, FormHost.IDOK });
			Assert.Equal(new[] { "Cyberweapon", "Gear Weapon", "Gear Weapon", "Quality Weapon" },
				result.DialogTitles.Where(title => title.StartsWith("Cannot Remove")).Select(title => title.Substring(14)).Take(4));
		}

		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation, "Armor", "armor")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "Weapon", "rifle")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "Gear", "pack")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "Vehicle", "van/stored")]
		[InlineData(KarmaRaiseTests.Magician, "Armor", "armor")]
		[InlineData(KarmaRaiseTests.Magician, "Weapon", "rifle")]
		[InlineData(KarmaRaiseTests.Magician, "Gear", "pack")]
		[InlineData(KarmaRaiseTests.Magician, "Vehicle", "van/stored")]
		public void ADeletedLocationLeavesItsItems(string fixture, string kind, string stored)
		{
			EquipmentOutfit outfit = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ShowTrees(form);
				string tree = TreeName(kind);
				TreeNode node = KarmaUndoTests.Node(form, tree, outfit.Ids[stored]);
				TreeNode location = node.Parent;
				Assert.Equal(LocationOf(kind), location.Text);
				TreeNode home = kind == "Vehicle" ? location.Parent : node.TreeView.Nodes[0];
				string[] inside = FormHost.Nodes(node.Nodes).Select(child => Convert.ToString(child.Tag)).ToArray();
				Assert.NotEmpty(inside);
				home.Collapse();
				node.TreeView.SelectedNode = location;
				FormHost.SetClean(form);

				FormHost.Click(form, "cmdDelete" + kind + "_Click");

				node = KarmaUndoTests.Node(form, tree, outfit.Ids[stored]);
				Assert.Same(home, node.Parent);
				Assert.True(home.IsExpanded);
				Assert.Equal(inside, FormHost.Nodes(node.Nodes).Select(child => Convert.ToString(child.Tag)));
				Assert.DoesNotContain(LocationOf(kind), FormHost.Nodes(node.TreeView.Nodes).Select(left => left.Text));
				Assert.DoesNotContain(">" + LocationOf(kind) + "<", Saved(character));
				Assert.True(FormHost.IsDirty(form));
			}, dialog => false, character =>
			{
				outfit = new EquipmentOutfit(character);
				outfit.Store(kind);
			}, new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation, "van/mount/turret/scope/gear")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "van/mount/arm/gun/scope/gear")]
		[InlineData(KarmaRaiseTests.Magician, "van/mount/turret/scope/gear")]
		[InlineData(KarmaRaiseTests.Magician, "van/mount/arm/gun/scope/gear")]
		public void GearDraggedOutOfAnAccessoryIsThereOnce(string fixture, string dragged)
		{
			EquipmentOutfit outfit = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ShowTrees(form);
				KarmaUndoTests.Pick(form, "treVehicles", outfit.Ids[dragged]);
				TreeNode location = KarmaUndoTests.Node(form, "treVehicles", outfit.Ids["van/stored"]).Parent;

				new MainController(character).MoveVehicleGearParent(0, location, location.TreeView, null);

				Assert.Same(location, KarmaUndoTests.Node(form, "treVehicles", outfit.Ids[dragged]).Parent);
				Assert.Equal(2, Saved(character).Split(new[] { "<guid>" + outfit.Ids[dragged] }, StringSplitOptions.None).Length);
			}, dialog => false, character => outfit = new EquipmentOutfit(character), new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData("van/gear")]
		[InlineData("van/gear/box")]
		[InlineData("van/mount/turret/scope/gear")]
		[InlineData("van/mount/arm/gun/scope/gear")]
		public void TheLastPieceOfVehicleGearGoes(string reduced)
		{
			EquipmentOutfit outfit = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				ShowTrees(form);

				outfit.PickAndClick(form, reduced, "cmdVehicleGearReduceQty_Click");

				Assert.DoesNotContain("<guid>" + outfit.Ids[reduced], Saved(character));
			}, dialog => false, character => outfit = new EquipmentOutfit(character), new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation)]
		[InlineData(KarmaRaiseTests.Magician)]
		public void AModThatImprovedTheSensorTakesThatAlong(string fixture)
		{
			EquipmentOutfit outfit = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ShowTrees(form);

				outfit.PickAndClick(form, "van/mount", DeleteHandler("van/mount"));

				Assert.Equal("Large Drone Sensor", character.Vehicles.Last().Gear[0].Name);
				Assert.StartsWith("Large Drone Sensor", KarmaUndoTests.Node(form, "treVehicles", outfit.Ids["van/gear"]).Text);
			}, dialog => false, character =>
			{
				outfit = new EquipmentOutfit(character, "Vehicle");
				Vehicle van = character.Vehicles.Last();
				ImproveSensor(van.Mods[0], van.Gear[0]);
			}, new[] { FormHost.IDYES });
		}

		private static string Lines(IEnumerable<KeyValuePair<string, string>> faults)
		{
			return string.Join("\n", faults.OrderBy(fault => fault.Key, StringComparer.Ordinal).Select(fault => fault.Key + ": " + fault.Value));
		}
	}
}
