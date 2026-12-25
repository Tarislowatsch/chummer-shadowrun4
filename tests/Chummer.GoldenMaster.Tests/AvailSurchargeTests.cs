using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - a surcharge is an availability with a plus, e.g. +4R
	// - German has other letters for Restricted and Forbidden, English hides a missing translation
	[Collection(AppHost.Collection)]
	public class AvailSurchargeTests
	{
		private const string Modification = "Dermal Sheath, Chameleon Modification";

		[Fact]
		public void TheLettersInGerman()
		{
			Assert.Equal(new[]
			{
				"Cyberware: +4E +4V 13E 13V 4",
				"Cyberware/Cyberware: +4E +4V 13E 13V 4",
				"Armor: +4E +4V 13E 13V 4",
				"Armor/ArmorMod: +4E +4V 13E 13V 4",
				"Vehicle/VehicleMod: +4E +4V 13E 13V 4",
				"Cyberware by rating: +2V",
			}, InGerman(worker => worker.Letters()));
		}

		[Fact]
		public void TheReadersOfTheLetterInGerman()
		{
			Assert.Equal(new[]
			{
				"Cyberware: license, price 300, 0 above the limit",
				"Cyberware/Cyberware: license, price 300, 0 above the limit",
				"Armor: license, price 300, 0 above the limit",
				"Armor/ArmorMod: license, price 300, 0 above the limit",
				"Vehicle/VehicleMod: license, price 300, 0 above the limit",
			}, InGerman(worker => worker.Readers()));
		}

		// The only surcharge with a letter that these kinds have in the data files.
		[Fact]
		public void TheChameleonModificationInGerman()
		{
			Assert.Equal(new[] { "print +4E, English +4R", "finishing accepted" }, InGerman(worker => worker.Shipped()));
		}

		[Fact]
		public void ThePrintInGerman()
		{
			Assert.Equal(new[]
			{
				"Cyberware: +4E, English +4R",
				"Cyberware/Cyberware: +4E, English +4R",
				"Armor: +4E, English +4R",
				"Armor/ArmorMod: +4E, English +4R",
				"Vehicle/VehicleMod: +4E, English +4R",
			}, InGerman(worker => worker.Printed()));
		}

		// Career mode hands this availability to the price at every purchase of gear.
		[Fact]
		public void ThePriceOfGearInGerman()
		{
			Assert.Equal(new[]
			{
				"+4E 300, English +4R",
				"+4V 500, English +4F",
				"+(Rating)E 300, English +(Rating)R",
				"13E 300, English 13R",
				"+4 100, English +4",
			}, InGerman(worker => worker.GearPrices()));
		}

		private static string[] InGerman(Func<Worker, string[]> run)
		{
			return TranslatedLoad.InLanguage("de", run);
		}

		public sealed class Worker : LanguageWorker
		{
			private static readonly string[] Paths =
				{ "Cyberware", "Cyberware/Cyberware", "Armor", "Armor/ArmorMod", "Vehicle/VehicleMod" };

			public string[] Letters()
			{
				Character character = new Character();
				FinishProbe.Put(character, "Cyberware", "+(Rating)F");
				character.Cyberware[0].Rating = 2;
				return Paths.Select(path => path + ": " + string.Join(" ",
						new[] { "+4R", "+4F", "13R", "13F", "4" }.Select(avail => EquipmentWalk.All(With(path, avail)).Last().Avail)))
					.Concat(new[] { "Cyberware by rating: " + character.Cyberware[0].TotalAvail }).ToArray();
			}

			public string[] Readers()
			{
				return Paths.Select(path =>
				{
					Character character = WithMultipliers(path, "+4R");
					string avail = EquipmentWalk.All(character).Last().Avail;
					return path + ": " + (LicensableItems.Of(character).Any(place => place.Name == "Item") ? "license" : "no license")
						+ ", price " + NuyenPurchase.Price(character.Options, 100, avail)
						+ ", " + RestrictedItems.Of(character).Count + " above the limit";
				}).ToArray();
			}

			public string[] Printed()
			{
				Character character = NewMage();
				foreach (string path in Paths)
					FinishProbe.Put(character, path, "+4R", path);
				return Paths.Select(path => path + ": " + PrintedAvail(character, path)).ToArray();
			}

			public string[] GearPrices()
			{
				return new[] { "+4R", "+4F", "+(Rating)R", "13R", "+4" }.Select(avail =>
				{
					Character character = WithMultipliers("Gear", avail);
					Gear gear = character.Gear[0];
					return gear.TotalAvail() + " " + NuyenPurchase.Price(character.Options, 100, gear.TotalAvail())
						+ ", English " + gear.TotalAvail(false, true);
				}).ToArray();
			}

			public string[] Shipped()
			{
				Character character = NewMage();
				character.Cyberware.Add(NewModification(character));
				return new[]
				{
					"print " + PrintedAvail(character, Modification),
					"finishing " + (FinishProbe.Finish(AddFreeModification).Finished ? "accepted" : "refused"),
				};
			}

			private static Character NewMage()
			{
				return Fixtures.Load(@"examples\Combat Mage.chum", new RecordingMugshotStore());
			}

			private static string PrintedAvail(Character character, string name)
			{
				XmlDocument print = new XmlDocument();
				print.LoadXml(Fixtures.PrintLoaded(character));
				// The mage has a spell called Armor as well.
				XmlNode item = print.SelectSingleNode("//*[avail_english and name_english = '" + name + "']");
				return item["avail"].InnerText + ", English " + item["avail_english"].InnerText;
			}

			private static Character With(string path, string avail)
			{
				Character character = new Character();
				FinishProbe.Put(character, path, avail);
				return character;
			}

			private static Character WithMultipliers(string path, string avail)
			{
				Character character = With(path, avail);
				character.Options.MultiplyRestrictedCost = true;
				character.Options.RestrictedCostMultiplier = 3;
				character.Options.MultiplyForbiddenCost = true;
				character.Options.ForbiddenCostMultiplier = 5;
				return character;
			}

			// The character has neither Nuyen nor points left.
			private static void AddFreeModification(Character character)
			{
				Cyberware modification = NewModification(character);
				modification.Cost = "0";
				modification.ESS = "0";
				character.Cyberware.Add(modification);
			}

			private static Cyberware NewModification(Character character)
			{
				Cyberware modification = new Cyberware(character);
				modification.Create(XmlManager.Instance.Load("cyberware.xml")
						.SelectSingleNode("/chummer/cyberwares/cyberware[name = '" + Modification + "']"),
					character, GlobalOptions.CyberwareGrades.GetGrade("Standard"), Improvement.ImprovementSource.Cyberware,
					0, new TreeNode(), new List<Weapon>(), new List<TreeNode>());
				return modification;
			}
		}
	}
}
