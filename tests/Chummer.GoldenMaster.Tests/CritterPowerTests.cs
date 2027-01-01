using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;
using static Chummer.GoldenMaster.Tests.KarmaPurchaseTests;

namespace Chummer.GoldenMaster.Tests
{
	// The powers and complex forms a character gets without picking them one by one.
	[Collection(AppHost.Collection)]
	public class CritterPowerTests
	{
		// - another immunity does not count
		// - the choice of Dual Natured does not matter
		[Theory]
		[InlineData("", "Dual Natured, Immunity (Normal Weapons)")]
		[InlineData("Dual Natured/", "Immunity (Normal Weapons)")]
		[InlineData("Dual Natured/Any", "Immunity (Normal Weapons)")]
		[InlineData("Immunity/Fire", "Dual Natured, Immunity (Normal Weapons)")]
		[InlineData("Immunity/Normal Weapons", "Dual Natured")]
		public void ACyberzombieGetsItsPowersOnce(string owned, string added)
		{
			Character character = new Character();
			if (owned != "")
				character.CritterPowers.Add(new CritterPower(character) { Name = owned.Split('/')[0], Extra = owned.Split('/')[1] });
			string[] results = null;

			PromptHost.Run("cyberzombie", run =>
			{
				results = Enumerable.Range(0, 2)
					.Select(i => Names(CritterPower.AddCyberzombiePowers(character).Select(power => power.DisplayName))).ToArray();
				return null;
			});

			Assert.Equal(new[] { added, "" }, results);
			Assert.Equal(added, Names(character.CritterPowers.Skip(owned == "" ? 0 : 1).Select(power => power.DisplayName)));
		}

		// Both prompts are cancelled: nothing may answer them for the user.
		[Fact]
		public void AGrantedPowerStaysWithoutItsChoice()
		{
			Character character = Grant("<powers><power>Natural Weapon</power><power>Natural Weapon</power></powers>",
				(added, owner) => CritterPower.AddGranted(added, owner));

			Assert.Equal(new[] { "", "" }, character.CritterPowers.Select(power => power.Extra));
			AssertOwnIds(character.CritterPowers.Select(power => power.InternalId));
		}

		// No critter in the data has an option with a rating or a choice.
		[Fact]
		public void AGrantedComplexFormStaysWithoutItsChoice()
		{
			Character character = Grant("<complexforms>"
				+ "<complexform rating=\"F\" select=\"Music\" option=\"Limitation\" optionrating=\"floor(F/2)\""
				+ " optionselect=\"Weekends\">Knowsoft</complexform>"
				+ "<complexform option=\"Limitation\">Knowsoft</complexform></complexforms>",
				(added, owner) => TechProgram.AddGranted(added, owner, 6));

			Assert.Equal(new[] { "5 Music, 3 Weekends", "0 , 0 " }, character.TechPrograms.Select(program =>
				program.Rating + " " + program.Extra + ", " + program.Options.Single().Rating + " " + program.Options.Single().Extra));
			AssertOwnIds(character.TechPrograms.SelectMany(program =>
				new[] { program.InternalId, program.Options.Single().InternalId }));
		}

		[Theory]
		[InlineData("Entropic Sprites", "Spike Sprite", 7, "Cascading 3")]
		[InlineData("Entropic Sprites", "Spike Sprite", 8, "Cascading 3")]
		[InlineData("Protosapients", "Daemon", 8, "Cascading 3, Expert Offense 3")]
		[InlineData("Protosapients", "Grue", 12, "Cascading 3, Expert Offense 3")]
		public void AGrantedComplexFormHasAtMostItsMaximumRating(string category, string metatype, int force, string expected)
		{
			Character character = new Character();

			MetatypeForm.Choose(character, "critters.xml", category, metatype, "None",
				form => FormHost.ControlField<NumericUpDown>(form, "nudForce").Value = force);

			Assert.Equal(expected, string.Join(", ", character.TechPrograms.Where(program => program.MaxRating > 0)
				.Select(program => program.Name + " " + program.Rating)));
		}

		// - older versions saved critters with a rating above the maximum
		// - a critter has the technomancer tab without an active RES
		// - Attack above RES stays as the data has it, and its field does not accept that yet
		[Theory]
		[InlineData("Entropic Sprites", "Spike Sprite", "Cascading", "4 -> 3, Cascading (Rating 3), 3 of 3; 2, Cascading (Rating 2)")]
		[InlineData("Protosapients", "Daemon", "Cascading", "4 -> 3, Cascading (Rating 3), 3 of 3; 2, Cascading (Rating 2)")]
		[InlineData("Protosapients", "Cyberwerewolf", "Attack", "10 -> 10, Attack (Rating 10), 0 of 8; 10, Attack (Rating 10)")]
		public void ASavedCritterOpensWithinTheMaximumRating(string category, string metatype, string name, string expected)
		{
			string path = Path.Combine(AppHost.AppDirectory, "savedcrittertest.chum");
			Character critter = new Character { MugshotStore = new RecordingMugshotStore() };
			MetatypeForm.Choose(critter, "critters.xml", category, metatype, "None",
				form => FormHost.ControlField<NumericUpDown>(form, "nudForce").Value = 8);
			TechProgram saved = critter.TechPrograms.Single(program => program.Name == name);
			if (saved.MaxRating > 0)
				saved.Rating = 4;
			string shown = saved.Rating + " -> ";
			try
			{
				Fixtures.Save(critter, path);
				FormHost.Shared.OpenChecked(path, (form, character) =>
				{
					TechProgram program = character.TechPrograms.Single(entry => entry.Name == name);
					OpenAndPick(form, "treComplexForms", program.InternalId);
					TreeNode node = FormHost.ControlField<TreeView>(form, "treComplexForms").SelectedNode;
					NumericUpDown rating = FormHost.ControlField<NumericUpDown>(form, "nudComplexFormRating");
					shown += program.Rating + ", " + node.Text + ", " + rating.Value + " of " + rating.Maximum;
					rating.Value = 2;
					shown += "; " + program.Rating + ", " + node.Text;
				});
			}
			finally
			{
				File.Delete(path);
			}

			PinnedLines.AssertEqual(metatype, new[] { expected }, new[] { shown });
		}

		private static Character Grant(string entries, Action<Character, XmlNode> grant)
		{
			Character character = new Character();
			XmlDocument owner = new XmlDocument();
			owner.LoadXml("<owner>" + entries + "</owner>");

			PromptHost.Run("granted entries", run =>
			{
				grant(character, owner.DocumentElement);
				return null;
			});

			return character;
		}

		private static void AssertOwnIds(IEnumerable<string> ids)
		{
			Assert.DoesNotContain(Guid.Empty.ToString(), ids);
			Assert.Equal(ids.Distinct(), ids);
		}

		[Theory]
		[InlineData("Insect Spirits", "Worker Spirit", "Fly", "",
			"Animal Control, Astral Form, Enhanced Senses (Smell, Thermographic Vision), Hive Mind, Inhabitation, Movement, "
				+ "Sapience, Search, Allergy (insecticides, Severe), Evanescence, Pestilence, Immunity (Disease)", "")]
		[InlineData("Entropic Sprites", "Blight Sprite", "None", "", "Datavore, Resonance Drain",
			"Attack (Rating 6) + Shredder, Corrupt (Rating 6), Edit (Rating 6), Exploit (Rating 6)")]
		[InlineData("Spirits", "Spirit of Air", "None", "chkBloodSpirit",
			"Accident, Astral Form, Concealment, Confusion, Engulf, Materialization, Movement, Sapience, Search, Energy Drain, Fear, "
				+ "Natural Weapon (DV 6P, AP 0), Evanescence", "")]
		[InlineData("Insect Spirits", "Soldier Spirit", "None", "chkBloodSpirit",
			"Animal Control, Astral Form, Fear, Hive Mind, Inhabitation, Natural Weapon (DV Force+2P, AP -1), Sapience, "
				+ "Allergy (Insecticides, Light), Evanescence, Energy Drain, Natural Weapon (DV 6P, AP 0)", "")]
		[InlineData("Shadow Spirits", "Nightmare", "None", "chkBloodSpirit",
			"Astral Form, Banishing Resistance, Influence, Energy Drain, Magical Guard, Materialization, Sapience, Spirit Pact, "
				+ "Engulf, Fear, Mind Link, Shadow Cloak, Natural Weapon (DV 6P, AP 0), Evanescence", "")]
		[InlineData("Protosapients", "Cyberwerewolf", "None", "", "",
			"Analyze (Rating 6), Armor (Rating 6), Attack (Rating 8), Cascading (Rating 3), Homeground (Rating 6) (Home), Medic (Rating 3)")]
		[InlineData("Mundane Critters", "Rabbit", "None", "", "Fragile (2)", "")]
		[InlineData("Spirits", "Spirit of Air", "None", "chkPossessionBased",
			"Accident, Astral Form, Concealment, Confusion, Engulf, Movement, Sapience, Search, Possession", "")]
		public void ACritterComesWithPowersAndComplexForms(string category, string metatype, string metavariant, string option,
			string powers, string forms)
		{
			Character character = new Character();

			MetatypeForm.Choose(character, "critters.xml", category, metatype, metavariant, form =>
			{
				// Above 1: the lowest rating of a complex form is 1 as well.
				FormHost.ControlField<NumericUpDown>(form, "nudForce").Value = 6;
				if (option != "")
					FormHost.ControlField<CheckBox>(form, option).Checked = true;
			});

			PinnedLines.AssertEqual(metatype, new[] { powers, forms }, new[]
			{
				Names(character.CritterPowers.Select(power => power.DisplayName)),
				Names(character.TechPrograms.Select(program =>
					program.DisplayName + string.Concat(program.Options.Select(entry => " + " + entry.DisplayName)))),
			});
			Assert.All(character.CritterPowers, power => Assert.False(power.CountTowardsLimit));
		}
	}
}
