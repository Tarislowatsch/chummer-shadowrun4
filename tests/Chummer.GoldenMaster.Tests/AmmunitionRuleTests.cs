using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Which ammunition of the data files goes into which weapon.
	[Collection(AppHost.Collection)]
	public class AmmunitionRuleTests
	{
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{ "Ammo Drum/Box", "1: none" },
			{ "Battery Pack", "3: none" },
			{ "Cruise Missile", "9: none" },
			{ "Flamethrower Tank", "1: Aztechnology F3a, Shiawase Blazer" },
			{ "Grenade", "22: none" },
			{ "Grenade Plugin", "1: none" },
			{ "Gyrojet Rocket", "5: FN-AAL Gyrojet Pistol" },
			{ "Howitzer Round", "17: Howitzer" },
			{ "Howitzer Round Plugin", "3: none" },
			{ "Mine", "8: none" },
			{
				"Minigrenade",
				"21: AK-98 Grenade Launcher, Ares Alpha Grenade Launcher, Colt M22A3 Grenade Launcher, HK XM30 "
				+ "Grenade Launcher, FN SCAR-H3 Grenade Launcher, Ares Antioch-2, ArmTech MGL-6, ArmTech MGL-12, "
				+ "Enfield GL-67 Grenade Launcher, ArmTech MGL-18, ITS Gonryu, Grenade Launcher, FA XM-407, Jianshi "
				+ "QBZ-21 Grenade Launcher, ArmTech SSG-69, Izom Aphrodite Grenade Launcher, Cavalier Arms Lancer "
				+ "Grenade Launcher, ArmTech SSG-67 Special Security Gun, AK-98 Grenade Launcher (2050), Colt M22A2 "
				+ "Grenade Launcher (2050), ArmTech MGL-12 (2050), AGS-35"
			},
			{
				"Missile",
				"38: Arbelast II MAW, Aztechnology Striker, Ballista, Great Dragon ATGM Launcher, M79B1 LAW, "
				+ "Mitsubishi Yakusoku MRL, Phalanx Vogeljäger, Fleche Hail Barrage Rocket Launcher, Esprit RMM-6, "
				+ "Ribble, Aztechnology Striker (2050), Disposable Rocket Launcher (2050), Launcher (2050)"
			},
			{ "Mortar Round", "17: M-12 Portable Mortar System, Esprit MPML-3" },
			{
				"Rocket",
				"13: Arbelast II MAW, Aztechnology Striker, Ballista, Great Dragon ATGM Launcher, M79B1 LAW, "
				+ "Mitsubishi Yakusoku MRL, Phalanx Vogeljäger, Fleche Hail Barrage Rocket Launcher, Esprit RMM-6, "
				+ "Ribble, Aztechnology Striker (2050), Disposable Rocket Launcher (2050), Launcher (2050)"
			},
			{ "Spare Clip", "1: none" },
			{ "Spare Clip (HK Urban Fighter)", "1: none" },
			{ "Throwing", "3: none" },
			{ "Vehicle Heavy Mortar Round", "17: Heavy Mortar" },
			{ "Vehicle Missile", "30: none" },
		};

		// - "Ammo:" is left out: the user picks its category
		// - one of each kind is enough: NameRules compares the field of every entry
		[Fact]
		public void EveryKindOfAmmunitionHasItsWeapons()
		{
			Character character = new Character();
			Weapon[] weapons = XmlManager.Instance.Load("weapons.xml").SelectNodes("/chummer/weapons/weapon").Cast<XmlNode>()
				.Select(node => ProbeObjects.NewWeapon(character, node)).Where(WeaponFire.UsesRounds).ToArray();
			foreach (Weapon weapon in weapons)
				weapon.RequireAmmo = true;
			WeaponLoader loader = new WeaponLoader(character);

			Dictionary<string, string> actual = XmlManager.Instance.Load("gear.xml").SelectNodes("/chummer/gears/gear[category = 'Ammunition']").Cast<XmlNode>()
				.Select(node => node["name"].InnerText).Where(name => !name.StartsWith("Ammo:"))
				.GroupBy(name => name.Split(':')[0])
				.ToDictionary(kind => kind.Key, kind => kind.Count() + ": " + WeaponsFor(loader, character, kind.First(), weapons));

			PinnedLines.AssertEqual("ammunition", Pinned, actual);
		}

		private static string WeaponsFor(WeaponLoader loader, Character character, string name, IEnumerable<Weapon> weapons)
		{
			character.Gear.Clear();
			Gear ammo = ProbeObjects.AddPlainGear(character, name, 1, character.Gear);
			ammo.Category = "Ammunition";
			string[] names = weapons.Where(weapon => loader.AmmunitionFor(weapon, null).Contains(ammo)).Select(weapon => weapon.Name).ToArray();
			return names.Length == 0 ? "none" : string.Join(", ", names);
		}
	}
}
