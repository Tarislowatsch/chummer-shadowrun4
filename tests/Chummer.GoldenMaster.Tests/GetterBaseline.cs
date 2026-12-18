using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;

namespace Chummer.GoldenMaster.Tests
{
	// - getters that forms read but no print shows, one element per object
	// - hand-kept, no reflection: a getter with a dialog or side effect stays out
	// - a getter that throws is written as its exception type, not skipped
	internal static class GetterBaseline
	{
		private static readonly UTF8Encoding NoBom = new UTF8Encoding(false);

		internal static string Of(Character character)
		{
			using (MemoryStream stream = new MemoryStream())
			{
				XmlTextWriter writer = new XmlTextWriter(stream, NoBom);
				writer.WriteStartDocument();
				writer.WriteStartElement("getters");
				WriteLeaf(writer, "character", character.Name,
					Value("CyberwareEssence", () => character.CyberwareEssence),
					Value("BiowareEssence", () => character.BiowareEssence),
					Value("EssenceHole", () => character.EssenceHole),
					Value("BallisticArmorRating", () => character.BallisticArmorRating),
					Value("ImpactArmorRating", () => character.ImpactArmorRating),
					Value("BallisticArmorEncumbrance", () => character.BallisticArmorEncumbrance),
					Value("ImpactArmorEncumbrance", () => character.ImpactArmorEncumbrance),
					Value("Initiative", () => character.Initiative),
					Value("InitiativePasses", () => character.InitiativePasses),
					Value("AstralInitiative", () => character.AstralInitiative));
				foreach (Cyberware cyberware in character.Cyberware)
					Write(writer, cyberware);
				foreach (Gear gear in character.Gear)
					Write(writer, gear);
				foreach (Armor armor in character.Armor)
					Write(writer, armor);
				foreach (Weapon weapon in character.Weapons)
					Write(writer, weapon);
				foreach (Vehicle vehicle in character.Vehicles)
					Write(writer, vehicle);
				foreach (Lifestyle lifestyle in character.Lifestyles)
					WriteLeaf(writer, "lifestyle", lifestyle.Name,
						Value("TotalCost", () => lifestyle.TotalCost),
						Value("TotalMonthlyCost", () => lifestyle.TotalMonthlyCost));
				foreach (StackedFocus focus in character.StackedFoci)
					WriteLeaf(writer, "stackedfocus", focus.Name,
						Value("BindingCost", () => focus.BindingCost));
				foreach (Quality quality in character.Qualities)
					WriteLeaf(writer, "quality", quality.Name,
						Value("MutantPoints", () => quality.MutantPoints));
				foreach (Power power in character.Powers)
					WriteLeaf(writer, "power", power.Name,
						Value("DoubledPoints", () => power.DoubledPoints));
				foreach (Spell spell in character.Spells)
					WriteLeaf(writer, "spell", spell.Name, Value("DicePool", () => spell.DicePool));
				foreach (TechProgram program in character.TechPrograms)
					Write(writer, program);
				writer.WriteEndElement();
				writer.WriteEndDocument();
				writer.Flush();
				return NoBom.GetString(stream.ToArray());
			}
		}

		private static void Write(XmlTextWriter writer, Cyberware cyberware)
		{
			Write(writer, "cyberware", cyberware.Name,
				Value("CalculatedCapacity", () => cyberware.CalculatedCapacity),
				Value("CapacityRemaining", () => cyberware.CapacityRemaining));
			foreach (Cyberware child in cyberware.Children)
				Write(writer, child);
			foreach (Gear gear in cyberware.Gear)
				Write(writer, gear);
			writer.WriteEndElement();
		}

		private static void Write(XmlTextWriter writer, Gear gear)
		{
			Write(writer, "gear", gear.Name,
				Value("CalculatedCapacity", () => gear.CalculatedCapacity),
				Value("CapacityRemaining", () => gear.CapacityRemaining),
				Value("CalculatedCost", () => gear.CalculatedCost));
			foreach (Gear child in gear.Children)
				Write(writer, child);
			writer.WriteEndElement();
		}

		private static void Write(XmlTextWriter writer, Armor armor)
		{
			Write(writer, "armor", armor.Name,
				Value("CalculatedCapacity", () => armor.CalculatedCapacity),
				Value("CapacityRemaining", () => armor.CapacityRemaining));
			foreach (ArmorMod mod in armor.ArmorMods)
				WriteLeaf(writer, "armormod", mod.Name,
					Value("CalculatedCapacity", () => mod.CalculatedCapacity),
					Value("Cost", () => mod.Cost));
			foreach (Gear gear in armor.Gear)
				Write(writer, gear);
			writer.WriteEndElement();
		}

		private static void Write(XmlTextWriter writer, Weapon weapon)
		{
			Write(writer, "weapon", weapon.Name,
				Value("SlotsRemaining", () => weapon.SlotsRemaining),
				Value("AmmoSlots", () => weapon.AmmoSlots),
				Value("ModMultiplier", () => weapon.ModMultiplier));
			foreach (WeaponAccessory accessory in weapon.WeaponAccessories)
			{
				Write(writer, "accessory", accessory.Name);
				foreach (Gear gear in accessory.Gear)
					Write(writer, gear);
				writer.WriteEndElement();
			}
			foreach (Weapon underbarrel in weapon.UnderbarrelWeapons)
				Write(writer, underbarrel);
			writer.WriteEndElement();
		}

		private static void Write(XmlTextWriter writer, TechProgram program)
		{
			Write(writer, "techprogram", program.Name,
				Value("DisplayName", () => program.DisplayName),
				Value("MaxRating", () => program.MaxRating),
				Value("CalculatedCapacity", () => program.CalculatedCapacity),
				Value("CapacityRemaining", () => program.CapacityRemaining));
			foreach (TechProgramOption option in program.Options)
				WriteLeaf(writer, "programoption", option.Name,
					Value("DisplayName", () => option.DisplayName),
					Value("MaxRating", () => option.MaxRating));
			writer.WriteEndElement();
		}

		private static void Write(XmlTextWriter writer, Vehicle vehicle)
		{
			Write(writer, "vehicle", vehicle.Name,
				Value("SlotsUsed", () => vehicle.SlotsUsed),
				Value("MaxArmor", () => vehicle.MaxArmor));
			foreach (VehicleMod mod in vehicle.Mods)
			{
				Write(writer, "vehiclemod", mod.Name);
				foreach (Weapon weapon in mod.Weapons)
					Write(writer, weapon);
				foreach (Cyberware cyberware in mod.Cyberware)
					Write(writer, cyberware);
				writer.WriteEndElement();
			}
			foreach (Weapon weapon in vehicle.Weapons)
				Write(writer, weapon);
			foreach (Gear gear in vehicle.Gear)
				Write(writer, gear);
			writer.WriteEndElement();
		}

		// Leaves the element open for the object's children.
		private static void Write(XmlTextWriter writer, string element, string name,
			params KeyValuePair<string, string>[] values)
		{
			writer.WriteStartElement(element);
			writer.WriteAttributeString("name", name);
			foreach (KeyValuePair<string, string> value in values)
				writer.WriteAttributeString(value.Key, value.Value);
		}

		private static void WriteLeaf(XmlTextWriter writer, string element, string name,
			params KeyValuePair<string, string>[] values)
		{
			Write(writer, element, name, values);
			writer.WriteEndElement();
		}

		// - under the thread culture: the test runs the whole baseline in en-US
		// - only the exception type: messages carry paths and change with the runtime
		internal static KeyValuePair<string, string> Value(string getter, Func<object> read)
		{
			string text;
			try
			{
				text = Convert.ToString(read());
			}
			catch (Exception e)
			{
				text = "throws " + e.GetType().Name;
			}
			return new KeyValuePair<string, string>(getter, text);
		}
	}
}
