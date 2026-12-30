using System;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - an old or edited save may lack these fields, or hold something that is no value
	// - the item is loaded anyway, with the value it starts with
	[Collection(AppHost.Collection)]
	public class OptionalSavedFieldTests
	{
		private const string Id = "11111111-2222-3333-4444-555555555555";
		private const string NoId = "00000000-0000-0000-0000-000000000000";

		// An item without any data: its save holds the values it starts with.
		private static (Action<XmlTextWriter> Save, Action<XmlNode> Load) NewItem(string type, bool created = false)
		{
			Character character = new Character { Created = created };
			switch (type)
			{
				case "Armor":
					Armor armor = new Armor(character);
					return (armor.Save, node => armor.Load(node));
				case "ArmorMod":
					ArmorMod armorMod = new ArmorMod(character);
					return (armorMod.Save, node => armorMod.Load(node));
				case "Commlink":
					Commlink commlink = new Commlink(character);
					return (commlink.Save, node => commlink.Load(node));
				case "Cyberware":
					Cyberware cyberware = new Cyberware(character);
					return (cyberware.Save, node => cyberware.Load(node));
				case "Gear":
					Gear gear = new Gear(character);
					return (gear.Save, node => gear.Load(node));
				case "Lifestyle":
					Lifestyle lifestyle = new Lifestyle(character);
					return (lifestyle.Save, node => lifestyle.Load(node));
				case "OperatingSystem":
					OperatingSystem operatingSystem = new OperatingSystem(character);
					return (operatingSystem.Save, node => operatingSystem.Load(node));
				case "Vehicle":
					Vehicle vehicle = new Vehicle(character);
					return (vehicle.Save, node => vehicle.Load(node));
				case "VehicleMod":
					VehicleMod vehicleMod = new VehicleMod(character);
					return (vehicleMod.Save, node => vehicleMod.Load(node));
				case "Weapon":
					Weapon weapon = new Weapon(character);
					return (weapon.Save, node => weapon.Load(node));
				case "WeaponAccessory":
					WeaponAccessory accessory = new WeaponAccessory(character);
					return (accessory.Save, node => accessory.Load(node));
				case "WeaponMod":
					WeaponMod weaponMod = new WeaponMod(character);
					return (weaponMod.Save, node => weaponMod.Load(node));
				default:
					throw new ArgumentException(type);
			}
		}

		// The save of an item loaded from a save with these fields, null leaves one out.
		private static XmlNode Reloaded(string type, params (string Name, string Text)[] fields)
		{
			XmlNode saved = ProbeObjects.Saved(NewItem(type).Save).DocumentElement;
			foreach ((string name, string text) in fields)
				ProbeObjects.SetField(saved, name, text);

			return Resaved(type, saved);
		}

		private static XmlNode Resaved(string type, XmlNode saved, bool created = false)
		{
			(Action<XmlTextWriter> save, Action<XmlNode> load) = NewItem(type, created);
			load(saved);
			return ProbeObjects.Saved(save).DocumentElement;
		}

		// - a start that is empty here is not saved
		[Theory]
		[InlineData("Armor", "0", "7", "bdamage idamage")]
		[InlineData("Armor", "False", "True", "discountedcost")]
		[InlineData("Armor", "True", "False", "equipped")]
		[InlineData("ArmorMod", "False", "True", "included discountedcost")]
		[InlineData("ArmorMod", "True", "False", "equipped")]
		[InlineData("ArmorMod", "", Id, "weaponguid")]
		[InlineData("Commlink", "False", "True", "bonded homenode discountedcost active")]
		[InlineData("Commlink", "True", "False", "equipped")]
		[InlineData("Cyberware", "0", "7", "minrating essdiscount")]
		[InlineData("Cyberware", "False", "True", "suite discountedcost")]
		[InlineData("Gear", "0", "7", "minrating signal system firewall response")]
		[InlineData("Gear", "", "7", "costfor childcostmultiplier childavailmodifier")]
		[InlineData("Gear", "False", "True", "bonded homenode includedinparent discountedcost")]
		[InlineData("Gear", "True", "False", "equipped")]
		[InlineData("Gear", "", Id, "weaponguid")]
		[InlineData("Lifestyle", "0", "7", "roommates")]
		[InlineData("Lifestyle", "100", "7", "percentage")]
		[InlineData("Lifestyle", "Standard", "Safehouse", "type")]
		[InlineData("OperatingSystem", "False", "True", "bonded homenode discountedcost")]
		[InlineData("OperatingSystem", "True", "False", "equipped")]
		[InlineData("Vehicle", "0", "7", "addslots physicalcmfilled")]
		[InlineData("Vehicle", "3", "7", "devicerating")]
		[InlineData("Vehicle", "False", "True", "homenode discountedcost")]
		[InlineData("VehicleMod", "0", "7", "response system firewall signal pilot")]
		[InlineData("VehicleMod", "False", "True", "discountedcost")]
		[InlineData("VehicleMod", "True", "False", "installed")]
		[InlineData("Weapon", "0", "7", "ammoremaining ammoremaining2 ammoremaining3 ammoremaining4 conceal")]
		[InlineData("Weapon", "10", "7", "fullburst")]
		[InlineData("Weapon", "20", "7", "suppressive")]
		[InlineData("Weapon", "1", "1.5", "rangemultiply")]
		[InlineData("Weapon", "False", "True", "included discountedcost")]
		[InlineData("Weapon", "True", "False", "installed requireammo")]
		[InlineData("Weapon", NoId, Id, "ammoloaded ammoloaded2 ammoloaded3 ammoloaded4")]
		[InlineData("WeaponAccessory", "0", "7", "rcgroup conceal")]
		[InlineData("WeaponAccessory", "False", "True", "discountedcost")]
		[InlineData("WeaponAccessory", "True", "False", "installed")]
		[InlineData("WeaponMod", "0", "7", "rcgroup conceal rating fullburst suppressive dvbonus apbonus rangebonus")]
		[InlineData("WeaponMod", "", "7", "ammobonus accessorycostmultiplier modcostmultiplier")]
		[InlineData("WeaponMod", "False", "True", "discountedcost")]
		[InlineData("WeaponMod", "True", "False", "installed")]
		public void AFieldThatIsNoValueKeepsTheStart(string type, string start, string value, string fields)
		{
			AssertLoaded(type, fields, (null, start), ("", start), ("x", start), (value, value));
		}

		[Theory]
		[InlineData("Armor", "0", "armorcapacity")]
		[InlineData("Armor", "", "page armorname extra location notes")]
		[InlineData("ArmorMod", "[0]", "armorcapacity")]
		[InlineData("ArmorMod", "", "page extra notes")]
		[InlineData("Commlink", "", "armorcapacity page gearname location notes")]
		[InlineData("Cyberware", "", "limbslot page location forcegrade notes")]
		[InlineData("Gear", "", "armorcapacity avail3 avail6 avail10 cost10 page gearname location notes")]
		[InlineData("Lifestyle", "", "lifestylename comforts entertainment necessities neighborhood security page notes")]
		[InlineData("OperatingSystem", "", "page location notes gearname")]
		[InlineData("Vehicle", "", "page vehiclename notes")]
		[InlineData("VehicleMod", "", "page subsystems notes extra")]
		[InlineData("Weapon", "", "ammocategory page weaponname range useskill notes location")]
		[InlineData("WeaponAccessory", "", "page dicepool notes")]
		[InlineData("WeaponMod", "", "rc page ammoreplace addmode notes extra dicepool")]
		public void AMissingTextKeepsTheStart(string type, string start, string fields)
		{
			AssertLoaded(type, fields, (null, start), ("", ""), ("x", "x"));
		}

		private static void AssertLoaded(string type, string fields, params (string Text, string Loaded)[] cases)
		{
			string[] names = fields.Split(' ');
			PinnedLines.AssertEqual(type,
				names.SelectMany(name => cases.Select(entry => name + " " + entry.Text + ": " + entry.Loaded)),
				names.SelectMany(name => cases.Select(entry =>
					name + " " + entry.Text + ": " + Reloaded(type, (name, entry.Text))[name]?.InnerText)));
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("x")]
		public void ALifestyleWithoutAnIdGetsItsOwn(string id)
		{
			string first = Reloaded("Lifestyle", ("guid", id))["guid"].InnerText;

			Assert.NotEqual(Guid.Empty, Guid.Parse(first));
			Assert.NotEqual(first, Reloaded("Lifestyle", ("guid", id))["guid"].InnerText);
		}

		[Theory]
		[InlineData("Armor")]
		[InlineData("ArmorMod")]
		[InlineData("Commlink")]
		[InlineData("Cyberware")]
		[InlineData("Gear")]
		[InlineData("OperatingSystem")]
		[InlineData("Vehicle")]
		[InlineData("VehicleMod")]
		[InlineData("Weapon")]
		[InlineData("WeaponAccessory")]
		[InlineData("WeaponMod")]
		public void ADiscountEndsWithTheCreation(string type)
		{
			XmlNode saved = Reloaded(type, ("discountedcost", "True"));

			Assert.Equal("False", Resaved(type, saved, created: true)["discountedcost"].InnerText);
		}

		[Fact]
		public void ALifestyleKeepsItsId()
		{
			Assert.Equal(Id, Reloaded("Lifestyle", ("guid", Id))["guid"].InnerText);
		}

		[Theory]
		[InlineData("Armor", "bonus")]
		[InlineData("ArmorMod", "bonus")]
		[InlineData("Cyberware", "allowgear")]
		[InlineData("Gear", "weaponbonus")]
		[InlineData("Lifestyle", "qualities")]
		[InlineData("VehicleMod", "bonus")]
		[InlineData("WeaponAccessory", "allowgear")]
		public void AFieldWithElementsKeepsThem(string type, string field)
		{
			const string Elements = "<quality>First</quality><quality>Second</quality>";
			XmlNode saved = Reloaded(type);
			ProbeObjects.SetField(saved, field, "");
			saved[field].InnerXml = Elements;

			Assert.Equal(Elements, Resaved(type, saved)[field].InnerXml);
		}

		[Fact]
		public void ADiscountThatIsSetEndsWithTheCreation()
		{
			Character character = new Character();
			Gear gear = new Gear(character) { DiscountCost = true };
			Assert.True(gear.DiscountCost);

			character.Created = true;
			Assert.False(gear.DiscountCost);
		}

		[Fact]
		public void TheOldNameOfARangeIsReplaced()
		{
			Assert.Equal("Holdouts", Reloaded("Weapon", ("range", "Hold-Outs"))["range"].InnerText);
		}

		// A broken field says nothing about the ones saved next to it.
		[Theory]
		[InlineData("VehicleMod", "x", "response", "system firewall signal")]
		[InlineData("Lifestyle", null, "comforts", "entertainment necessities neighborhood security")]
		public void AFieldThatIsNoValueLeavesTheOthersAlone(string type, string text, string broken, string others)
		{
			string[] names = others.Split(' ');
			XmlNode loaded = Reloaded(type, names.Select(name => (name, "7")).Concat(new[] { (broken, text) }).ToArray());

			Assert.All(names, name => Assert.Equal("7", loaded[name].InnerText));
		}
	}
}
