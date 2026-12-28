using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - every finder searches one tree with a named object in each container it walks
	// - each found case targets a later sibling or a nested object: a finder that stops early fails
	[Collection(AppHost.Collection)]
	public class FindFunctionTests
	{
		private const string Unknown = "unknown";

		// - case -> found object, then the out parameter where the finder has one
		// - "empty" is a fresh object without a name, "null" is null
		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "gear later sibling", "G2" },
				{ "gear grandchild", "G1a-i" },
				{ "gear child of a later sibling", "G2a" },
				// - a match without a name counts as not found
				{ "gear nameless", "null" },
				{ "gear unknown", "null" },
				{ "gear empty list", "null" },
				{ "gear by weapon id", "GW" },
				{ "gear by weapon id unknown", "null" },
				// - every gear without a weapon carries the empty id
				{ "gear by empty weapon id", "G1" },
				{ "vehicle", "V2" },
				{ "vehicle unknown", "null" },
				{ "vehicle mod", "V2-Mod / V2" },
				{ "vehicle mod unknown", "null / null" },
				{ "vehicle weapon", "V2-W / V2" },
				{ "vehicle weapon underbarrel", "V1-W-UB / V1" },
				{ "vehicle weapon in mod", "V1-Mod-W / V1" },
				{ "vehicle weapon unknown", "null / null" },
				{ "vehicle weapon accessory", "V2-W-Acc" },
				{ "vehicle weapon accessory in mod", "V1-Mod-W-Acc" },
				{ "vehicle weapon accessory unknown", "null" },
				{ "vehicle weapon mod", "V2-W-Mod" },
				{ "vehicle weapon mod in mod", "V1-Mod-W-Mod" },
				{ "vehicle weapon mod unknown", "null" },
				{ "vehicle cyberware", "V2-Mod-C" },
				{ "vehicle cyberware child", "V1-Mod-C-c" },
				{ "vehicle cyberware unknown", "null" },
				{ "vehicle gear", "V2-G / V2" },
				{ "vehicle gear child", "V1-G-c / V1" },
				{ "vehicle gear on weapon accessory", "V1-W-Acc-G / V1" },
				{ "vehicle gear on mod weapon accessory", "V1-Mod-W-Acc-G / V1" },
				{ "vehicle gear in mod cyberware", "V1-Mod-C-G / V1" },
				{ "vehicle gear unknown", "null / null" },
				{ "armor", "A2" },
				{ "armor unknown", "null" },
				{ "armor mod", "A2-Mod" },
				{ "armor mod unknown", "null" },
				{ "armor gear", "A2-G / A2" },
				{ "armor gear child", "A1-G-c / A1" },
				{ "armor gear unknown", "null / null" },
				// - an empty list returns the fresh Gear the finder starts with
				{ "armor gear empty list", "empty / null" },
				{ "cyberware", "C2" },
				{ "cyberware grandchild", "C1-Grand" },
				{ "cyberware unknown", "null" },
				{ "cyberware gear", "C2-G / C2" },
				{ "cyberware gear in child", "C1-Child-G / C1-Child" },
				{ "cyberware gear in grandchild", "C1-Grand-G / C1-Grand" },
				{ "cyberware gear unknown", "null / null" },
				{ "cyberware gear empty list", "empty / null" },
				{ "weapon", "W2" },
				{ "weapon underbarrel", "W1-UB" },
				{ "weapon unknown", "null" },
				{ "weapon accessory", "W2-Acc" },
				{ "weapon accessory underbarrel", "W1-UB-Acc" },
				{ "weapon accessory unknown", "null" },
				{ "weapon mod", "W2-Mod" },
				{ "weapon mod underbarrel", "W1-UB-Mod" },
				{ "weapon mod unknown", "null" },
				{ "weapon gear", "W2-Acc-G / W2-Acc" },
				{ "weapon gear child", "W1-Acc-G-c / W1-Acc" },
				{ "weapon gear underbarrel", "W1-UB-Acc-G / W1-UB-Acc" },
				{ "weapon gear unknown", "null / null" },
				// - a bare underbarrel last: the final return hands back the nameless Gear
				{ "weapon gear unknown, last underbarrel bare", "empty / null" },
				{ "weapon gear unknown, no accessories", "empty / null" },
				{ "weapon gear empty list", "empty / null" },
				{ "lifestyle", "L2" },
				{ "lifestyle unknown", "null" },
				{ "program", "P2" },
				{ "program unknown", "null" },
				{ "program option", "P2-O / P2" },
				{ "program option unknown", "null / null" },
				{ "spell", "S2" },
				{ "spell unknown", "null" },
				{ "critter power", "CP2" },
				{ "critter power unknown", "null" },
				{ "quality", "Q2" },
				{ "quality unknown", "null" },
				{ "metamagic", "M2" },
				{ "metamagic unknown", "null" },
				{ "martial art by name", "MA2" },
				{ "martial art advantage", "MA2-Adv / MA2" },
				{ "martial art advantage unknown", "null / null" },
				{ "maneuver", "MM2" },
				{ "maneuver unknown", "null" },
				{ "commlinks", "CL2, CL3, CL1" },
				{ "node later sibling", "N2" },
				{ "node grandchild", "N1a-i" },
				{ "node unknown", "null" },
				{ "node below a node", "N1a-i" },
				{ "node beside a node", "null" },
				// - Tag.ToString() on a node without a tag
				{ "node after an untagged node", "throws NullReferenceException" },
				{ "node below an untagged node", "throws NullReferenceException" },
			};

		private static readonly IReadOnlyDictionary<string, Func<Tree, string>> Cases =
			new Dictionary<string, Func<Tree, string>>(StringComparer.Ordinal)
			{
				{ "gear later sibling", t => Label(t.Find.FindGear(t.Id("G2"), t.Gear)) },
				{ "gear grandchild", t => Label(t.Find.FindGear(t.Id("G1a-i"), t.Gear)) },
				{ "gear child of a later sibling", t => Label(t.Find.FindGear(t.Id("G2a"), t.Gear)) },
				{ "gear nameless", t => Label(t.Find.FindGear(t.Id(""), t.Gear)) },
				{ "gear unknown", t => Label(t.Find.FindGear(Unknown, t.Gear)) },
				{ "gear empty list", t => Label(t.Find.FindGear(Unknown, new List<Gear>())) },
				{ "gear by weapon id", t => Label(t.Find.FindGearByWeaponID(t.WeaponId, t.Gear)) },
				{ "gear by weapon id unknown", t => Label(t.Find.FindGearByWeaponID(Guid.NewGuid().ToString(), t.Gear)) },
				{ "gear by empty weapon id", t => Label(t.Find.FindGearByWeaponID(Guid.Empty.ToString(), t.Gear)) },

				{ "vehicle", t => Label(t.Find.FindVehicle(t.Id("V2"), t.Vehicles)) },
				{ "vehicle unknown", t => Label(t.Find.FindVehicle(Unknown, t.Vehicles)) },
				{ "vehicle mod", t => { Vehicle v; return Pair(t.Find.FindVehicleMod(t.Id("V2-Mod"), t.Vehicles, out v), v); } },
				{ "vehicle mod unknown", t => { Vehicle v; return Pair(t.Find.FindVehicleMod(Unknown, t.Vehicles, out v), v); } },
				{ "vehicle weapon", t => { Vehicle v; return Pair(t.Find.FindVehicleWeapon(t.Id("V2-W"), t.Vehicles, out v), v); } },
				{ "vehicle weapon underbarrel", t => { Vehicle v; return Pair(t.Find.FindVehicleWeapon(t.Id("V1-W-UB"), t.Vehicles, out v), v); } },
				{ "vehicle weapon in mod", t => { Vehicle v; return Pair(t.Find.FindVehicleWeapon(t.Id("V1-Mod-W"), t.Vehicles, out v), v); } },
				{ "vehicle weapon unknown", t => { Vehicle v; return Pair(t.Find.FindVehicleWeapon(Unknown, t.Vehicles, out v), v); } },
				{ "vehicle weapon accessory", t => Label(t.Find.FindVehicleWeaponAccessory(t.Id("V2-W-Acc"), t.Vehicles)) },
				{ "vehicle weapon accessory in mod", t => Label(t.Find.FindVehicleWeaponAccessory(t.Id("V1-Mod-W-Acc"), t.Vehicles)) },
				{ "vehicle weapon accessory unknown", t => Label(t.Find.FindVehicleWeaponAccessory(Unknown, t.Vehicles)) },
				{ "vehicle weapon mod", t => Label(t.Find.FindVehicleWeaponMod(t.Id("V2-W-Mod"), t.Vehicles)) },
				{ "vehicle weapon mod in mod", t => Label(t.Find.FindVehicleWeaponMod(t.Id("V1-Mod-W-Mod"), t.Vehicles)) },
				{ "vehicle weapon mod unknown", t => Label(t.Find.FindVehicleWeaponMod(Unknown, t.Vehicles)) },
				{ "vehicle cyberware", t => Label(t.Find.FindVehicleCyberware(t.Id("V2-Mod-C"), t.Vehicles)) },
				{ "vehicle cyberware child", t => Label(t.Find.FindVehicleCyberware(t.Id("V1-Mod-C-c"), t.Vehicles)) },
				{ "vehicle cyberware unknown", t => Label(t.Find.FindVehicleCyberware(Unknown, t.Vehicles)) },
				{ "vehicle gear", t => { Vehicle v; return Pair(t.Find.FindVehicleGear(t.Id("V2-G"), t.Vehicles, out v), v); } },
				{ "vehicle gear child", t => { Vehicle v; return Pair(t.Find.FindVehicleGear(t.Id("V1-G-c"), t.Vehicles, out v), v); } },
				{ "vehicle gear on weapon accessory", t => { Vehicle v; return Pair(t.Find.FindVehicleGear(t.Id("V1-W-Acc-G"), t.Vehicles, out v), v); } },
				{ "vehicle gear on mod weapon accessory", t => { Vehicle v; return Pair(t.Find.FindVehicleGear(t.Id("V1-Mod-W-Acc-G"), t.Vehicles, out v), v); } },
				{ "vehicle gear in mod cyberware", t => { Vehicle v; return Pair(t.Find.FindVehicleGear(t.Id("V1-Mod-C-G"), t.Vehicles, out v), v); } },
				{ "vehicle gear unknown", t => { Vehicle v; return Pair(t.Find.FindVehicleGear(Unknown, t.Vehicles, out v), v); } },

				{ "armor", t => Label(t.Find.FindArmor(t.Id("A2"), t.Armor)) },
				{ "armor unknown", t => Label(t.Find.FindArmor(Unknown, t.Armor)) },
				{ "armor mod", t => Label(t.Find.FindArmorMod(t.Id("A2-Mod"), t.Armor)) },
				{ "armor mod unknown", t => Label(t.Find.FindArmorMod(Unknown, t.Armor)) },
				{ "armor gear", t => { Armor a; return Pair(t.Find.FindArmorGear(t.Id("A2-G"), t.Armor, out a), a); } },
				{ "armor gear child", t => { Armor a; return Pair(t.Find.FindArmorGear(t.Id("A1-G-c"), t.Armor, out a), a); } },
				{ "armor gear unknown", t => { Armor a; return Pair(t.Find.FindArmorGear(Unknown, t.Armor, out a), a); } },
				{ "armor gear empty list", t => { Armor a; return Pair(t.Find.FindArmorGear(Unknown, new List<Armor>(), out a), a); } },

				{ "cyberware", t => Label(t.Find.FindCyberware(t.Id("C2"), t.Cyberware)) },
				{ "cyberware grandchild", t => Label(t.Find.FindCyberware(t.Id("C1-Grand"), t.Cyberware)) },
				{ "cyberware unknown", t => Label(t.Find.FindCyberware(Unknown, t.Cyberware)) },
				{ "cyberware gear", t => { Cyberware c; return Pair(t.Find.FindCyberwareGear(t.Id("C2-G"), t.Cyberware, out c), c); } },
				{ "cyberware gear in child", t => { Cyberware c; return Pair(t.Find.FindCyberwareGear(t.Id("C1-Child-G"), t.Cyberware, out c), c); } },
				{ "cyberware gear in grandchild", t => { Cyberware c; return Pair(t.Find.FindCyberwareGear(t.Id("C1-Grand-G"), t.Cyberware, out c), c); } },
				{ "cyberware gear unknown", t => { Cyberware c; return Pair(t.Find.FindCyberwareGear(Unknown, t.Cyberware, out c), c); } },
				{ "cyberware gear empty list", t => { Cyberware c; return Pair(t.Find.FindCyberwareGear(Unknown, new List<Cyberware>(), out c), c); } },

				{ "weapon", t => Label(t.Find.FindWeapon(t.Id("W2"), t.Weapons)) },
				{ "weapon underbarrel", t => Label(t.Find.FindWeapon(t.Id("W1-UB"), t.Weapons)) },
				{ "weapon unknown", t => Label(t.Find.FindWeapon(Unknown, t.Weapons)) },
				{ "weapon accessory", t => Label(t.Find.FindWeaponAccessory(t.Id("W2-Acc"), t.Weapons)) },
				{ "weapon accessory underbarrel", t => Label(t.Find.FindWeaponAccessory(t.Id("W1-UB-Acc"), t.Weapons)) },
				{ "weapon accessory unknown", t => Label(t.Find.FindWeaponAccessory(Unknown, t.Weapons)) },
				{ "weapon mod", t => Label(t.Find.FindWeaponMod(t.Id("W2-Mod"), t.Weapons)) },
				{ "weapon mod underbarrel", t => Label(t.Find.FindWeaponMod(t.Id("W1-UB-Mod"), t.Weapons)) },
				{ "weapon mod unknown", t => Label(t.Find.FindWeaponMod(Unknown, t.Weapons)) },
				{ "weapon gear", t => { WeaponAccessory a; return Pair(t.Find.FindWeaponGear(t.Id("W2-Acc-G"), t.Weapons, out a), a); } },
				{ "weapon gear child", t => { WeaponAccessory a; return Pair(t.Find.FindWeaponGear(t.Id("W1-Acc-G-c"), t.Weapons, out a), a); } },
				{ "weapon gear underbarrel", t => { WeaponAccessory a; return Pair(t.Find.FindWeaponGear(t.Id("W1-UB-Acc-G"), t.Weapons, out a), a); } },
				{ "weapon gear unknown", t => { WeaponAccessory a; return Pair(t.Find.FindWeaponGear(Unknown, t.Weapons, out a), a); } },
				{ "weapon gear unknown, last underbarrel bare", t => { WeaponAccessory a; return Pair(t.Find.FindWeaponGear(Unknown, t.Weapons.Take(2).ToList(), out a), a); } },
				{ "weapon gear unknown, no accessories", t => { WeaponAccessory a; return Pair(t.Find.FindWeaponGear(Unknown, new List<Weapon> { new Weapon(new Character()) }, out a), a); } },
				{ "weapon gear empty list", t => { WeaponAccessory a; return Pair(t.Find.FindWeaponGear(Unknown, new List<Weapon>(), out a), a); } },

				{ "lifestyle", t => Label(t.Find.FindLifestyle(t.Id("L2"), t.Lifestyles)) },
				{ "lifestyle unknown", t => Label(t.Find.FindLifestyle(Unknown, t.Lifestyles)) },
				{ "program", t => Label(t.Find.FindTechProgram(t.Id("P2"), t.Programs)) },
				{ "program unknown", t => Label(t.Find.FindTechProgram(Unknown, t.Programs)) },
				{ "program option", t => { TechProgram p; return Pair(t.Find.FindTechProgramOption(t.Id("P2-O"), t.Programs, out p), p); } },
				{ "program option unknown", t => { TechProgram p; return Pair(t.Find.FindTechProgramOption(Unknown, t.Programs, out p), p); } },
				{ "spell", t => Label(t.Find.FindSpell(t.Id("S2"), t.Spells)) },
				{ "spell unknown", t => Label(t.Find.FindSpell(Unknown, t.Spells)) },
				{ "critter power", t => Label(t.Find.FindCritterPower(t.Id("CP2"), t.Powers)) },
				{ "critter power unknown", t => Label(t.Find.FindCritterPower(Unknown, t.Powers)) },
				{ "quality", t => Label(t.Find.FindQuality(t.Id("Q2"), t.Qualities)) },
				{ "quality unknown", t => Label(t.Find.FindQuality(Unknown, t.Qualities)) },
				{ "metamagic", t => Label(t.Find.FindMetamagic(t.Id("M2"), t.Metamagics)) },
				{ "metamagic unknown", t => Label(t.Find.FindMetamagic(Unknown, t.Metamagics)) },
				{ "martial art by name", t => Label(t.Find.FindMartialArt("MA2", t.MartialArts)) },
				{ "martial art advantage", t => { MartialArt m; return Pair(t.Find.FindMartialArtAdvantage(t.Id("MA2-Adv"), t.MartialArts, out m), m); } },
				{ "martial art advantage unknown", t => { MartialArt m; return Pair(t.Find.FindMartialArtAdvantage(Unknown, t.MartialArts, out m), m); } },
				{ "maneuver", t => Label(t.Find.FindMartialArtManeuver(t.Id("MM2"), t.Maneuvers)) },
				{ "maneuver unknown", t => Label(t.Find.FindMartialArtManeuver(Unknown, t.Maneuvers)) },

				{ "commlinks", t => string.Join(", ", t.Find.FindCharacterCommlinks(t.CommlinkGear).Select(Label)) },

				{ "node later sibling", t => Label(t.Find.FindNode("N2", t.Nodes)) },
				{ "node grandchild", t => Label(t.Find.FindNode("N1a-i", t.Nodes)) },
				{ "node unknown", t => Label(t.Find.FindNode(Unknown, t.Nodes)) },
				{ "node below a node", t => Label(t.Find.FindNode("N1a-i", t.Nodes.Nodes[0])) },
				{ "node beside a node", t => Label(t.Find.FindNode("N2", t.Nodes.Nodes[0])) },
				{ "node after an untagged node", t => Throws(() => Label(t.Find.FindNode("N3", t.UntaggedNodes))) },
				{ "node below an untagged node", t => Throws(() => Label(t.Find.FindNode("N4a", t.UntaggedChildParent))) },
			};

		public static IEnumerable<object[]> CaseNames()
		{
			return Cases.Keys.Select(name => new object[] { name });
		}

		[Theory]
		[MemberData(nameof(CaseNames))]
		public void FinderReturnsThePinnedObject(string name)
		{
			string actual = Cases[name](new Tree());

			Assert.True(Pinned.ContainsKey(name), name + " has no pin, actual: " + actual);
			Assert.Equal(Pinned[name], actual);
		}

		[Fact]
		public void EveryPinHasACase()
		{
			Assert.Empty(Pinned.Keys.Except(Cases.Keys));
		}

		private static string Throws(Func<string> call)
		{
			try
			{
				return call();
			}
			catch (Exception exception)
			{
				return "throws " + exception.GetType().Name;
			}
		}

		private static string Pair(object found, object holder)
		{
			return Label(found) + " / " + Label(holder);
		}

		private static string Label(object found)
		{
			if (found == null)
				return "null";
			string name = (string)found.GetType().GetProperty("Name").GetValue(found);
			return name == "" ? "empty" : name;
		}

		private sealed class Tree
		{
			private readonly Dictionary<string, string> _ids = new Dictionary<string, string>();
			private readonly Character _character = new Character();

			internal readonly FormFunctions Find;
			internal readonly List<Gear> Gear = new List<Gear>();
			internal readonly List<Gear> CommlinkGear = new List<Gear>();
			internal readonly List<Vehicle> Vehicles = new List<Vehicle>();
			internal readonly List<Armor> Armor = new List<Armor>();
			internal readonly List<Cyberware> Cyberware = new List<Cyberware>();
			internal readonly List<Weapon> Weapons = new List<Weapon>();
			internal readonly List<Lifestyle> Lifestyles = new List<Lifestyle>();
			internal readonly List<TechProgram> Programs = new List<TechProgram>();
			internal readonly List<Spell> Spells = new List<Spell>();
			internal readonly List<CritterPower> Powers = new List<CritterPower>();
			internal readonly List<Quality> Qualities = new List<Quality>();
			internal readonly List<Metamagic> Metamagics = new List<Metamagic>();
			internal readonly List<MartialArt> MartialArts = new List<MartialArt>();
			internal readonly List<MartialArtManeuver> Maneuvers = new List<MartialArtManeuver>();
			internal readonly string WeaponId = Guid.NewGuid().ToString();
			internal readonly TreeView Nodes = new TreeView();
			internal readonly TreeView UntaggedNodes = new TreeView();
			internal TreeNode UntaggedChildParent;

			internal Tree()
			{
				Find = new FormFunctions(_character);
				BuildNodes();

				Gear g1 = NewGear("G1", Gear);
				Gear g1a = NewGear("G1a", g1.Children);
				NewGear("G1a-i", g1a.Children);
				NewGear("", g1a.Children);
				NewGear("GW", g1a.Children).WeaponID = WeaponId;
				Gear g2 = NewGear("G2", Gear);
				NewGear("G2a", g2.Children);

				Gear holder = NewGear("Holder", CommlinkGear);
				Named("CL1", new Commlink(_character), CommlinkGear);
				Commlink nested = Named("CL2", new Commlink(_character), holder.Children);
				Named("CL3", new Commlink(_character), nested.Children);

				Vehicle v1 = Named("V1", new Vehicle(_character), Vehicles);
				NewGear("V1-G-c", NewGear("V1-G", v1.Gear).Children);
				Weapon v1Weapon = NewWeapon("V1-W", v1.Weapons);
				NewWeapon("V1-W-UB", v1Weapon.UnderbarrelWeapons);
				NewGear("V1-W-Acc-G", NewAccessory("V1-W-Acc", v1Weapon).Gear);
				VehicleMod v1Mod = Named("V1-Mod", new VehicleMod(_character), v1.Mods);
				Weapon v1ModWeapon = NewWeapon("V1-Mod-W", v1Mod.Weapons);
				NewGear("V1-Mod-W-Acc-G", NewAccessory("V1-Mod-W-Acc", v1ModWeapon).Gear);
				Named("V1-Mod-W-Mod", new WeaponMod(_character), v1ModWeapon.WeaponMods);
				Cyberware v1ModCyberware = NewCyberware("V1-Mod-C", v1Mod.Cyberware);
				NewCyberware("V1-Mod-C-c", v1ModCyberware.Children);
				NewGear("V1-Mod-C-G", v1ModCyberware.Gear);
				Vehicle v2 = Named("V2", new Vehicle(_character), Vehicles);
				NewGear("V2-G", v2.Gear);
				Weapon v2Weapon = NewWeapon("V2-W", v2.Weapons);
				NewAccessory("V2-W-Acc", v2Weapon);
				Named("V2-W-Mod", new WeaponMod(_character), v2Weapon.WeaponMods);
				VehicleMod v2Mod = Named("V2-Mod", new VehicleMod(_character), v2.Mods);
				NewCyberware("V2-Mod-C", v2Mod.Cyberware);
				// - a mod without cyberware: FindCyberwareGear returns a nameless Gear
				Named("V2-Bare", new VehicleMod(_character), v2.Mods);

				Armor a1 = Named("A1", new Armor(_character), Armor);
				NewGear("A1-G-c", NewGear("A1-G", a1.Gear).Children);
				Armor a2 = Named("A2", new Armor(_character), Armor);
				Named("A2-Mod", new ArmorMod(_character), a2.ArmorMods);
				NewGear("A2-G", a2.Gear);

				Cyberware c1 = NewCyberware("C1", Cyberware);
				Cyberware c1Child = NewCyberware("C1-Child", c1.Children);
				Cyberware c1Grand = NewCyberware("C1-Grand", c1Child.Children);
				NewGear("C1-Child-G", c1Child.Gear);
				NewGear("C1-Grand-G", c1Grand.Gear);
				Cyberware c2 = NewCyberware("C2", Cyberware);
				NewGear("C2-G", c2.Gear);

				Weapon w1 = NewWeapon("W1", Weapons);
				Gear w1AccessoryGear = NewGear("W1-Acc-G", NewAccessory("W1-Acc", w1).Gear);
				NewGear("W1-Acc-G-c", w1AccessoryGear.Children);
				Weapon w1Underbarrel = NewWeapon("W1-UB", w1.UnderbarrelWeapons);
				NewGear("W1-UB-Acc-G", NewAccessory("W1-UB-Acc", w1Underbarrel).Gear);
				Named("W1-UB-Mod", new WeaponMod(_character), w1Underbarrel.WeaponMods);
				Weapon w2 = NewWeapon("W2", Weapons);
				NewGear("W2-Acc-G", NewAccessory("W2-Acc", w2).Gear);
				Named("W2-Mod", new WeaponMod(_character), w2.WeaponMods);
				// - an underbarrel without accessories: its recursion returns a nameless Gear
				NewWeapon("W2-UB", w2.UnderbarrelWeapons);
				// - W3 resets the result: only an early return keeps the nameless Gear
				NewAccessory("W3-Acc", NewWeapon("W3", Weapons));

				Named("L1", new Lifestyle(_character), Lifestyles);
				Named("L2", new Lifestyle(_character), Lifestyles);
				Named("P1", new TechProgram(_character), Programs);
				TechProgram p2 = Named("P2", new TechProgram(_character), Programs);
				Named("P2-O", new TechProgramOption(_character), p2.Options);
				Named("S1", new Spell(_character), Spells);
				Named("S2", new Spell(_character), Spells);
				Named("CP1", new CritterPower(_character), Powers);
				Named("CP2", new CritterPower(_character), Powers);
				Named("Q1", new Quality(_character), Qualities);
				Named("Q2", new Quality(_character), Qualities);
				Named("M1", new Metamagic(_character), Metamagics);
				Named("M2", new Metamagic(_character), Metamagics);
				Named("MA1", new MartialArt(_character), MartialArts);
				MartialArt ma2 = Named("MA2", new MartialArt(_character), MartialArts);
				Named("MA2-Adv", new MartialArtAdvantage(_character), ma2.Advantages);
				Named("MM1", new MartialArtManeuver(_character), Maneuvers);
				Named("MM2", new MartialArtManeuver(_character), Maneuvers);
			}

			private void BuildNodes()
			{
				TreeNode n1 = NewNode("N1", Nodes.Nodes);
				NewNode("N1a-i", NewNode("N1a", n1.Nodes).Nodes);
				NewNode("N2", Nodes.Nodes);
				UntaggedNodes.Nodes.Add(new TreeNode { Name = "untagged" });
				NewNode("N3", UntaggedNodes.Nodes);
				UntaggedChildParent = NewNode("N4", UntaggedNodes.Nodes);
				UntaggedChildParent.Nodes.Add(new TreeNode { Name = "untagged child" });
				NewNode("N4a", UntaggedChildParent.Nodes);
			}

			private static TreeNode NewNode(string name, TreeNodeCollection holder)
			{
				TreeNode node = new TreeNode { Name = name, Tag = name };
				holder.Add(node);
				return node;
			}

			internal string Id(string name)
			{
				return _ids[name];
			}

			private Gear NewGear(string name, List<Gear> holder)
			{
				return Named(name, new Gear(_character), holder);
			}

			private Cyberware NewCyberware(string name, List<Cyberware> holder)
			{
				return Named(name, new Cyberware(_character), holder);
			}

			private Weapon NewWeapon(string name, List<Weapon> holder)
			{
				return Named(name, new Weapon(_character), holder);
			}

			private WeaponAccessory NewAccessory(string name, Weapon weapon)
			{
				return Named(name, new WeaponAccessory(_character), weapon.WeaponAccessories);
			}

			private T Named<T, THolder>(string name, T item, List<THolder> holder) where T : THolder
			{
				item.GetType().GetProperty("Name").SetValue(item, name);
				// - MartialArt has no InternalId: its finder takes the name
				PropertyInfo id = item.GetType().GetProperty("InternalId");
				if (id != null)
					_ids.Add(name, (string)id.GetValue(item));
				holder.Add(item);
				return item;
			}
		}
	}
}
