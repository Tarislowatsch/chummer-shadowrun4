using System;
using System.Collections.Generic;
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
				implant = Load(character, ProbeObjects.Saved(implant.Save).DocumentElement);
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
			XmlNode save = ProbeObjects.Saved(Create(character, "Jackhammer").Save).DocumentElement;
			XmlNode[] ids = save.SelectNodes("weaponguid").Cast<XmlNode>().ToArray();
			foreach (XmlNode id in ids.Take(ids.Length - 1))
				save.RemoveChild(id);
			character.Cyberware[0] = Load(character, save);
			string first = character.Weapons[0].InternalId;

			new EquipmentRemover(character, new ImprovementManager(character)).RemoveCyberware(character.Cyberware[0].InternalId);

			Assert.Equal(first, Assert.Single(character.Weapons).InternalId);
		}

		// A hand or a lower leg has no limb slot in the data, unlike a full arm.
		[Theory]
		[InlineData("Obvious Full Arm")]
		[InlineData("Obvious Hand")]
		[InlineData("Synthetic Lower Leg")]
		public void EveryWeaponOfAnImplantUsesTheStrengthOfItsLimb(string name)
		{
			Character character = new Character();
			Cyberware limb = Create(character, name);
			limb.Children.Add(new Cyberware(character) { Name = "Customized Strength", Rating = 5 });
			Cyberware press = Create(character, "Hydraulic Press");
			string[] body = Damages(character, character.STR.TotalValue + "P");
			string[] strong = Damages(character, "5P");
			Assert.NotEqual(body, strong);
			Assert.Equal(body, Damages(character, "STRP"));

			character.Cyberware.Remove(press);
			limb.Children.Add(press);

			Assert.Equal(strong, Damages(character, "STRP"));
		}

		// No limb in the data brings a weapon, custom data may.
		[Fact]
		public void TheWeaponOfALimbUsesItsStrength()
		{
			Character character = new Character();
			Cyberware limb = Create(character, "Obvious Full Arm");
			limb.Children.Add(new Cyberware(character) { Name = "Customized Strength", Rating = 5 });
			Create(character, "Hydraulic Press");
			limb.WeaponIDs.AddRange(character.Weapons.Select(weapon => weapon.InternalId));

			Assert.Equal(Damages(character, "5P"), Damages(character, "STRP"));
		}

		private static string[] Damages(Character character, string damage)
		{
			return character.Weapons.Select(weapon =>
			{
				weapon.Damage = damage;
				return weapon.CalculatedDamage();
			}).ToArray();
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

		private static Cyberware Load(Character character, XmlNode save)
		{
			Cyberware implant = new Cyberware(character);
			implant.Load(save);
			return implant;
		}
	}
}
