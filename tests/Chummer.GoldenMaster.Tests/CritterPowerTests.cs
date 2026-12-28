using System;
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

			FormHost.Result result = FormHost.Shared.Run("cyberzombie", run =>
			{
				results = Enumerable.Range(0, 2)
					.Select(i => Names(CritterPower.AddCyberzombiePowers(character).Select(power => power.DisplayName))).ToArray();
				return null;
			});

			Assert.Null(result.Error);
			Assert.Equal(new[] { added, "" }, results);
			Assert.Equal(added, Names(character.CritterPowers.Skip(owned == "" ? 0 : 1).Select(power => power.DisplayName)));
		}

		// Both prompts are cancelled: nothing may answer them for the user.
		[Fact]
		public void AGrantedPowerStaysWithoutItsChoice()
		{
			Character character = new Character();
			XmlDocument owner = new XmlDocument();
			owner.LoadXml("<quality><powers><power>Natural Weapon</power><power>Natural Weapon</power></powers></quality>");

			FormHost.Result result = FormHost.Shared.Run("granted powers", run =>
			{
				CritterPower.AddGranted(character, owner.DocumentElement);
				return null;
			});

			Assert.Null(result.Error);
			Assert.Equal(new[] { "", "" }, character.CritterPowers.Select(power => power.Extra));
			string[] ids = character.CritterPowers.Select(power => power.InternalId).ToArray();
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

			FormHost.Result result = MetatypeForm.Choose(character, "critters.xml", category, metatype, metavariant, form =>
			{
				// Above 1: the lowest rating of a complex form is 1 as well.
				FormHost.ControlField<NumericUpDown>(form, "nudForce").Value = 6;
				if (option != "")
					FormHost.ControlField<CheckBox>(form, option).Checked = true;
			});

			Assert.Null(result.Error);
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
