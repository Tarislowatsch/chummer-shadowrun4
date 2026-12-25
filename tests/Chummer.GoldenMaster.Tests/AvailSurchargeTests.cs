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
				"Cyberware: +4R +4F 13E 13V 4",
				"Cyberware/Cyberware: +4R +4F 13E 13V 4",
				"Armor: +4R +4F 13E 13V 4",
				"Armor/ArmorMod: +4R +4F 13E 13V 4",
				"Vehicle/VehicleMod: +4R +4F 13E 13V 4",
				"Cyberware by rating: +2F",
			}, InGerman(worker => worker.Letters()));
		}

		[Fact]
		public void TheReadersOfTheLetterInGerman()
		{
			Assert.Equal(new[]
			{
				"Cyberware: no license, price 100, FormatException",
				"Cyberware/Cyberware: no license, price 100, 0 above the limit",
				"Armor: no license, price 100, FormatException",
				"Armor/ArmorMod: no license, price 100, 0 above the limit",
				"Vehicle/VehicleMod: no license, price 100, 0 above the limit",
			}, InGerman(worker => worker.Readers()));
		}

		// The only surcharge with a letter that these kinds have in the data files.
		[Fact]
		public void TheChameleonModificationInGerman()
		{
			Assert.Equal(new[] { "print +4R, English +4R", "finishing FormatException" }, InGerman(worker => worker.Shipped()));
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
					Character character = With(path, "+4R");
					character.Options.MultiplyRestrictedCost = true;
					character.Options.RestrictedCostMultiplier = 3;
					string avail = EquipmentWalk.All(character).Last().Avail;
					return path + ": " + (LicensableItems.Of(character).Any(place => place.Name == "Item") ? "license" : "no license")
						+ ", price " + NuyenPurchase.Price(character.Options, 100, avail)
						+ ", " + Outcome(() => RestrictedItems.Of(character).Count + " above the limit");
				}).ToArray();
			}

			public string[] Shipped()
			{
				Character character = Fixtures.Load(@"examples\Combat Mage.chum", new RecordingMugshotStore());
				character.Cyberware.Add(NewModification(character));
				XmlDocument print = new XmlDocument();
				print.LoadXml(Fixtures.PrintLoaded(character));
				XmlNode printed = print.SelectSingleNode("//cyberware[name_english = '" + Modification + "']");
				return new[]
				{
					"print " + printed["avail"].InnerText + ", English " + printed["avail_english"].InnerText,
					"finishing " + Outcome(() => FinishProbe.Finish(
						open => open.Cyberware.Add(NewModification(open))).Finished ? "accepted" : "refused"),
				};
			}

			private static Character With(string path, string avail)
			{
				Character character = new Character();
				FinishProbe.Put(character, path, avail);
				return character;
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

			private static string Outcome(Func<string> run)
			{
				try
				{
					return run();
				}
				catch (FormatException error)
				{
					return error.GetType().Name;
				}
			}
		}
	}
}
