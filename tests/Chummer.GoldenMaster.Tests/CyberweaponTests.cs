using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// The only two implants in the data that bring more than one weapon.
	[Collection(AppHost.Collection)]
	public class CyberweaponTests
	{
		[Theory]
		[InlineData("Hydraulic Press", false)]
		[InlineData("Hydraulic Press", true)]
		[InlineData("Jackhammer", false)]
		[InlineData("Jackhammer", true)]
		public void AnImplantTakesAllItsWeaponsAlong(string name, bool reloaded)
		{
			Character character = new Character();
			Cyberware implant = Create(character, name);
			string[] weapons = character.Weapons.Select(weapon => weapon.InternalId).ToArray();
			Assert.Equal(2, weapons.Length);
			if (reloaded)
			{
				implant = Load(character, Saved(implant));
				character.Cyberware[0] = implant;
			}
			Weapon other = new Weapon(character);
			character.Weapons.Add(other);

			EquipmentRemoval removal = new EquipmentRemover(character, new ImprovementManager(character)).RemoveCyberware(implant.InternalId);

			Assert.Same(other, Assert.Single(character.Weapons));
			Assert.Equal(weapons, removal.WeaponIds);
		}

		// Such a save names only the last weapon: the other one stays, as before.
		[Fact]
		public void AnOldSaveStillLoads()
		{
			Character character = new Character();
			XmlNode save = Saved(Create(character, "Jackhammer"));
			XmlNode[] ids = save.SelectNodes("weaponguid").Cast<XmlNode>().ToArray();
			foreach (XmlNode id in ids.Take(ids.Length - 1))
				save.RemoveChild(id);
			character.Cyberware[0] = Load(character, save);
			string first = character.Weapons[0].InternalId;

			new EquipmentRemover(character, new ImprovementManager(character)).RemoveCyberware(character.Cyberware[0].InternalId);

			Assert.Equal(first, Assert.Single(character.Weapons).InternalId);
		}

		// Both ways to the damage: the forms pass the strength, the sheet looks it up itself.
		[Fact]
		public void EveryWeaponOfAnImplantUsesTheStrengthOfItsLimb()
		{
			Character character = new Character();
			CommonFunctions functions = new CommonFunctions(character);
			Cyberware arm = Create(character, "Obvious Full Arm");
			arm.Children.Add(new Cyberware(character) { Name = "Customized Strength", Rating = 5 });
			Cyberware press = Create(character, "Hydraulic Press");
			foreach (Weapon weapon in character.Weapons)
			{
				weapon.Damage = "STRP";
				Assert.Equal(0, functions.LimbStrengthFor(weapon));
				Assert.NotEqual(weapon.CalculatedDamage(5), weapon.CalculatedDamage());
			}

			character.Cyberware.Remove(press);
			arm.Children.Add(press);

			Assert.Equal(new[] { 5, 5 }, character.Weapons.Select(functions.LimbStrengthFor));
			Assert.Equal(character.Weapons.Select(weapon => weapon.CalculatedDamage(5)), character.Weapons.Select(weapon => weapon.CalculatedDamage()));
		}

		// Without improvements: an arm would ask for its side.
		private static Cyberware Create(Character character, string name)
		{
			XmlNode node = XmlManager.Instance.Load("cyberware.xml").SelectSingleNode("/chummer/cyberwares/cyberware[name = \"" + name + "\"]");
			Cyberware implant = new Cyberware(character);
			List<Weapon> weapons = new List<Weapon>();
			Grade grade = implant.ConvertToCyberwareGrade("Standard", Improvement.ImprovementSource.Cyberware);
			implant.Create(node, character, grade, Improvement.ImprovementSource.Cyberware, 0, new TreeNode(), weapons, new List<TreeNode>(), false);
			character.Cyberware.Add(implant);
			character.Weapons.AddRange(weapons);
			return implant;
		}

		private static XmlNode Saved(Cyberware implant)
		{
			StringWriter text = new StringWriter();
			using (XmlTextWriter writer = new XmlTextWriter(text))
				implant.Save(writer);
			XmlDocument save = new XmlDocument();
			save.LoadXml(text.ToString());
			return save.DocumentElement;
		}

		private static Cyberware Load(Character character, XmlNode save)
		{
			Cyberware implant = new Cyberware(character);
			implant.Load(save);
			return implant;
		}
	}
}
