using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.AdditionProbe;

namespace Chummer.GoldenMaster.Tests
{
	// - adding vehicles and their mods in both forms, and the retrofit of an obsolete one
	// - what is refused, and what stays behind
	[Collection(AppHost.Collection)]
	public class VehicleAdditionTests
	{
		private const string Creation = DeleteButtonTests.MagicianInCreation;
		private const string Career = KarmaRaiseTests.Magician;
		private const string AddMod = "tsVehicleAddMod_Click";
		private const string FordDrone = "Ford LEBD-1 (Medium)";
		private const int Percent = 30;

		// - the case ends with what it changes, whether the form asks for saving, and the selected node
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{
				"career | mod",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200, Nuyen 999800, entries 1; "
				+ "dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | mod, add more",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200, vehicle mod Ammo Bins 0 "
				+ "on Ford LEBD-1 (Medium), cost 200 (2), Nuyen 999600, entries 2; dirty; on Ford "
				+ "LEBD-1 (Medium)"
			},
			{
				"career | mod, another mod selected",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200, Nuyen 999800, entries 1; "
				+ "dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | mod, armor above the maximum",
				"vehicle mod Armor, Normal 20 on Ford LEBD-1 (Medium), cost Rating * 200, Nuyen "
				+ "996000, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | mod, armor up to the maximum",
				"vehicle mod Armor, Normal 9 on Ford LEBD-1 (Medium), cost Rating * 200, Nuyen "
				+ "998200, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{ "career | mod, dialog cancelled", "; clean; on Ford LEBD-1 (Medium)" },
			{
				"career | mod, fills the vehicle",
				"vehicle mod Improved Sensor Array 0 on Ford LEBD-1 (Medium), cost 1000, vehicle "
				+ "gear Large Drone Sensor, Nuyen 999000, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | mod, group selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a "
				+ "Vehicle to add a modification to.] -> OK"
			},
			{
				"career | mod, no Nuyen, add more",
				"; clean; on Ford LEBD-1 (Medium); 'Not Enough Nuyen' [OK] [You do not have enough "
				+ "Nuyen for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough "
				+ "Nuyen for this expense.] -> OK"
			},
			{
				"career | mod, no room, add more",
				"; clean; on Ford LEBD-1 (Medium); 'Capacity Reached' [OK] [This item has reached "
				+ "its Capacity limit.] -> OK, 'Capacity Reached' [OK] [This item has reached its "
				+ "Capacity limit.] -> OK"
			},
			{
				"career | mod, no room, not enforced",
				"vehicle mod Improved Sensor Array 0 on Ford LEBD-1 (Medium), cost 1000, vehicle "
				+ "gear Large Drone Sensor, Nuyen 999000, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | mod, nothing selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a "
				+ "Vehicle to add a modification to.] -> OK"
			},
			{
				"career | mod, part of a weapon selected",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200, Nuyen 999800, entries 1; "
				+ "dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | mod, text cancelled",
				"; clean; on Ford LEBD-1 (Medium); 'Select a Value' [Cancel] [Enter a value for "
				+ "Extreme Environment Mod.] [OK] -> WM_CLOSE"
			},
			{
				"career | mod, weapon selected",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200, Nuyen 999800, entries 1; "
				+ "dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | mod, with a text",
				"vehicle mod Extreme Environment Mod 0 (Test) on Ford LEBD-1 (Medium), cost 2000, "
				+ "Nuyen 998000, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | retrofit",
				"vehicle mod Retrofit 0 on Ford LEBD-1 (Medium), cost 1350, Nuyen 998650, entries 1, "
				+ "lost vehicle mod Obsolete 0 on Ford LEBD-1 (Medium), cost 2000; dirty; on Improved "
				+ "Takeoff and Landing Level 2"
			},
			{
				"career | retrofit, another mod",
				"lost vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 2000; dirty; on Improved "
				+ "Takeoff and Landing Level 2"
			},
			{
				"career | retrofit, dialog cancelled",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote)"
			},
			{
				"career | retrofit, no Nuyen",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Not Enough Nuyen' [OK] "
				+ "[You do not have enough Nuyen for this expense.] -> OK"
			},
			{
				"career | retrofit, obsolescent",
				"lost vehicle mod Obsolescent 0 on Ford LEBD-1 (Medium), cost 2000; dirty; on "
				+ "Improved Takeoff and Landing Level 2"
			},
			{
				"career | retrofit, obsolescent, allowed",
				"vehicle mod Retrofit 0 on Ford LEBD-1 (Medium), cost 1350, Nuyen 998650, entries 1, "
				+ "lost vehicle mod Obsolescent 0 on Ford LEBD-1 (Medium), cost 2000; dirty; on "
				+ "Improved Takeoff and Landing Level 2"
			},
			{
				"career | used vehicle",
				"vehicle Dodge Scoot (Scooter) (4, cost 2250), vehicle mod Improved Economy 0 on "
				+ "Dodge Scoot (Scooter), cost Accel(Running) * Speed * 5, vehicle gear Vehicle "
				+ "Sensor, Nuyen 997750, entries 1; dirty; on Dodge Scoot (Scooter)"
			},
			{
				"career | vehicle",
				"vehicle Dodge Scoot (Scooter) (0, cost 3000), vehicle mod Improved Economy 0 on "
				+ "Dodge Scoot (Scooter), cost Accel(Running) * Speed * 5, vehicle gear Vehicle "
				+ "Sensor, Nuyen 997000, entries 1; dirty; on Dodge Scoot (Scooter)"
			},
			{
				"career | vehicle, add more",
				"vehicle Dodge Scoot (Scooter) (0, cost 3000), vehicle Dodge Scoot (Scooter) (0, "
				+ "cost 3000) (2), vehicle mod Improved Economy 0 on Dodge Scoot (Scooter), cost "
				+ "Accel(Running) * Speed * 5, vehicle mod Improved Economy 0 on Dodge Scoot "
				+ "(Scooter), cost Accel(Running) * Speed * 5 (2), vehicle gear Vehicle Sensor, "
				+ "vehicle gear Vehicle Sensor (2), Nuyen 994000, entries 2; dirty; on Dodge Scoot "
				+ "(Scooter)"
			},
			{ "career | vehicle, dialog cancelled", "; clean; on Selected Vehicles" },
			{
				"career | vehicle, no Nuyen, add more",
				"; clean; on Selected Vehicles; 'Not Enough Nuyen' [OK] [You do not have enough "
				+ "Nuyen for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough "
				+ "Nuyen for this expense.] -> OK"
			},
			{
				"creation | mod",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200; dirty; on Ford LEBD-1 "
				+ "(Medium)"
			},
			{
				"creation | mod, add more",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200, vehicle mod Ammo Bins 0 "
				+ "on Ford LEBD-1 (Medium), cost 200 (2); dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | mod, another mod selected",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200; dirty; on Ford LEBD-1 "
				+ "(Medium)"
			},
			{
				"creation | mod, armor above the maximum",
				"vehicle mod Armor, Normal 9 on Ford LEBD-1 (Medium), cost Rating * 200; dirty; on "
				+ "Ford LEBD-1 (Medium)"
			},
			{
				"creation | mod, armor up to the maximum",
				"vehicle mod Armor, Normal 9 on Ford LEBD-1 (Medium), cost Rating * 200; dirty; on "
				+ "Ford LEBD-1 (Medium)"
			},
			{ "creation | mod, dialog cancelled", "; clean; on Ford LEBD-1 (Medium)" },
			{
				"creation | mod, fills the vehicle",
				"vehicle mod Improved Sensor Array 0 on Ford LEBD-1 (Medium), cost 1000, vehicle "
				+ "gear Large Drone Sensor; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | mod, group selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a "
				+ "Vehicle to add a modification to.] -> OK"
			},
			{
				"creation | mod, no Nuyen, add more",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200, vehicle mod Ammo Bins 0 "
				+ "on Ford LEBD-1 (Medium), cost 200 (2); dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | mod, no room, add more",
				"vehicle mod Improved Sensor Array 0 on Ford LEBD-1 (Medium), cost 1000, vehicle mod "
				+ "Improved Sensor Array 0 on Ford LEBD-1 (Medium), cost 1000 (2), vehicle gear "
				+ "Vehicle Sensor; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | mod, no room, not enforced",
				"vehicle mod Improved Sensor Array 0 on Ford LEBD-1 (Medium), cost 1000, vehicle "
				+ "gear Large Drone Sensor; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | mod, nothing selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a "
				+ "Vehicle to add a modification to.] -> OK"
			},
			{
				"creation | mod, part of a weapon selected",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200; dirty; on Ford LEBD-1 "
				+ "(Medium)"
			},
			{
				"creation | mod, text cancelled",
				"; clean; on Ford LEBD-1 (Medium); 'Select a Value' [Cancel] [Enter a value for "
				+ "Extreme Environment Mod.] [OK] -> WM_CLOSE"
			},
			{
				"creation | mod, weapon selected",
				"vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 200; dirty; on Ford LEBD-1 "
				+ "(Medium)"
			},
			{
				"creation | mod, with a text",
				"vehicle mod Extreme Environment Mod 0 (Test) on Ford LEBD-1 (Medium), cost 2000; "
				+ "dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | retrofit",
				"vehicle mod Retrofit 0 on Ford LEBD-1 (Medium), cost 1350, lost vehicle mod "
				+ "Obsolete 0 on Ford LEBD-1 (Medium), cost 2000; dirty; on Improved Takeoff and "
				+ "Landing Level 2"
			},
			{
				"creation | retrofit, another mod",
				"lost vehicle mod Ammo Bins 0 on Ford LEBD-1 (Medium), cost 2000; dirty; on Improved "
				+ "Takeoff and Landing Level 2"
			},
			{
				"creation | retrofit, dialog cancelled",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote)"
			},
			{
				"creation | retrofit, no Nuyen",
				"vehicle mod Retrofit 0 on Ford LEBD-1 (Medium), cost 1350, lost vehicle mod "
				+ "Obsolete 0 on Ford LEBD-1 (Medium), cost 2000; dirty; on Improved Takeoff and "
				+ "Landing Level 2"
			},
			{
				"creation | retrofit, obsolescent",
				"lost vehicle mod Obsolescent 0 on Ford LEBD-1 (Medium), cost 2000; dirty; on "
				+ "Improved Takeoff and Landing Level 2"
			},
			{
				"creation | retrofit, obsolescent, allowed",
				"vehicle mod Retrofit 0 on Ford LEBD-1 (Medium), cost 1350, lost vehicle mod "
				+ "Obsolescent 0 on Ford LEBD-1 (Medium), cost 2000; dirty; on Improved Takeoff and "
				+ "Landing Level 2"
			},
			{
				"creation | used vehicle",
				"vehicle Dodge Scoot (Scooter) (4, cost 2250), vehicle mod Improved Economy 0 on "
				+ "Dodge Scoot (Scooter), cost Accel(Running) * Speed * 5, vehicle gear Vehicle "
				+ "Sensor; dirty; on Dodge Scoot (Scooter)"
			},
			{
				"creation | vehicle",
				"vehicle Dodge Scoot (Scooter) (0, cost 3000), vehicle mod Improved Economy 0 on "
				+ "Dodge Scoot (Scooter), cost Accel(Running) * Speed * 5, vehicle gear Vehicle "
				+ "Sensor; dirty; on Dodge Scoot (Scooter)"
			},
			{
				"creation | vehicle, add more",
				"vehicle Dodge Scoot (Scooter) (0, cost 3000), vehicle Dodge Scoot (Scooter) (0, "
				+ "cost 3000) (2), vehicle mod Improved Economy 0 on Dodge Scoot (Scooter), cost "
				+ "Accel(Running) * Speed * 5, vehicle mod Improved Economy 0 on Dodge Scoot "
				+ "(Scooter), cost Accel(Running) * Speed * 5 (2), vehicle gear Vehicle Sensor, "
				+ "vehicle gear Vehicle Sensor (2); dirty; on Dodge Scoot (Scooter)"
			},
			{ "creation | vehicle, dialog cancelled", "; clean; on Selected Vehicles" },
			{
				"creation | vehicle, no Nuyen, add more",
				"vehicle Dodge Scoot (Scooter) (0, cost 3000), vehicle Dodge Scoot (Scooter) (0, "
				+ "cost 3000) (2), vehicle mod Improved Economy 0 on Dodge Scoot (Scooter), cost "
				+ "Accel(Running) * Speed * 5, vehicle mod Improved Economy 0 on Dodge Scoot "
				+ "(Scooter), cost Accel(Running) * Speed * 5 (2), vehicle gear Vehicle Sensor, "
				+ "vehicle gear Vehicle Sensor (2); dirty; on Dodge Scoot (Scooter)"
			},
		};

		private static Addition Car()
		{
			return With(Part("cmdAddVehicle_Click", "Dodge Scoot (Scooter)", null), addition => addition.Category = "Bikes");
		}

		private static Addition Retrofit(string mod, Action<Form, Character> change = null)
		{
			return With(Part("cmdDeleteVehicle_Click", null, (form, character) =>
			{
				SelectMod(form, character, "Weapon Mount");
				character.Vehicles.Last().Mods.First(part => part.Name.StartsWith("Weapon Mount")).Name = mod;
				change?.Invoke(form, character);
			}), addition => addition.MessageButtons = new[] { FormHost.IDYES, FormHost.IDOK });
		}

		private static readonly Dictionary<string, Func<Addition>> Cases = new Dictionary<string, Func<Addition>>
		{
			{ "vehicle", Car },
			{ "vehicle, add more", () => With(Car(), Twice) },
			{ "vehicle, no Nuyen, add more", () => With(Car(), Poor + Twice) },
			{ "vehicle, dialog cancelled", () => With(Car(), Cancelled) },
			{ "used vehicle", Car },
			{ "mod", () => Part(AddMod, "Ammo Bins", Drone) },
			{ "mod, add more", () => With(Part(AddMod, "Ammo Bins", Drone), Twice) },
			{ "mod, no Nuyen, add more", () => With(Part(AddMod, "Ammo Bins", Drone), Poor + Twice) },
			{ "mod, dialog cancelled", () => With(Part(AddMod, "Ammo Bins", Drone), Cancelled) },
			{ "mod, fills the vehicle", () => Part(AddMod, "Improved Sensor Array", Used(3)) },
			{ "mod, no room, add more", () => With(Part(AddMod, "Improved Sensor Array", Used(4)), Twice) },
			{ "mod, no room, not enforced", () => With(Part(AddMod, "Improved Sensor Array", Used(4)), addition => addition.Enforced = false) },
			{ "mod, armor up to the maximum", () => With(Part(AddMod, "Armor, Normal", Drone), addition => addition.Rating = 9) },
			{ "mod, armor above the maximum", () => With(Part(AddMod, "Armor, Normal", Drone), addition => addition.Rating = 20) },
			{ "mod, with a text", () => Part(AddMod, "Extreme Environment Mod", Drone) },
			{ "mod, text cancelled", () => With(Part(AddMod, "Extreme Environment Mod", Drone), addition => addition.CancelsChoice = true) },
			{ "mod, group selected", () => Part(AddMod, "Ammo Bins", Group("treVehicles")) },
			{ "mod, nothing selected", () => Part(AddMod, "Ammo Bins", Nothing("treVehicles")) },
			{ "mod, another mod selected", () => Part(AddMod, "Ammo Bins", (form, character) => SelectMod(form, character, "Weapon Mount")) },
			{ "mod, weapon selected", () => Part(AddMod, "Ammo Bins", WeaponAdditionTests.MountedPistol()) },
			{ "mod, part of a weapon selected", () => Part(AddMod, "Ammo Bins", WeaponAdditionTests.MountedPartSelected) },
			{ "retrofit", () => Retrofit("Obsolete") },
			{ "retrofit, no Nuyen", () => With(Retrofit("Obsolete"), Poor) },
			{ "retrofit, dialog cancelled", () => With(Retrofit("Obsolete"), Cancelled) },
			{ "retrofit, obsolescent", () => Retrofit("Obsolescent") },
			{ "retrofit, obsolescent, allowed", () => Retrofit("Obsolescent", (form, character) => character.Options.AllowObsolescentUpgrade = true) },
			{ "retrofit, another mod", () => Retrofit("Ammo Bins") },
		};

		public static IEnumerable<object[]> Additions()
		{
			return from fixture in new[] { Creation, Career }
				from part in new[] { "vehicle", "used vehicle", "mod", "retrofit" }
				select new object[] { fixture, part };
		}

		[Theory]
		[MemberData(nameof(Additions))]
		public void AnAdditionInAForm(string fixture, string part)
		{
			AssertPart(fixture, part, Pinned, Cases, addition => Add(fixture, addition, part == "used vehicle"));
		}

		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnImprovedSensorIsShownAtOnce(string fixture)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treVehicles"));
				Drone(form, character);
				// The next step has a better Signal.
				character.Vehicles.Last().Gear[0].Name = "Large Drone Sensor";
				Label sensor = FormHost.ControlField<Label>(form, "lblVehicleSensor");
				Assert.Equal("3 (Signal: 4)", sensor.Text);

				Buy(form, AddMod, dialog => EquipmentForm.PickMod(dialog, "Improved Sensor Array", true));

				Assert.Equal("3 (Signal: 5)", sensor.Text);
				Vehicle drone = character.Vehicles.Last();
				Assert.Equal("Vehicle Sensor", KarmaUndoTests.Node(form, "treVehicles", drone.Gear[0].InternalId).Text);
				Assert.Equal(drone.InternalId, KarmaUndoTests.Node(form, "treVehicles", drone.Mods.Last().InternalId).Parent.Tag);
			}, AnswerPurchase);
		}

		// - each price needs another value of the vehicle
		// - the upgrades on offer depend on its device rating
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void TheDialogKnowsTheVehicle(string fixture)
		{
			List<string> prices = new List<string>();
			List<string> signals = new List<string>();
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Action<Action<Form>> look = then => Buy(form, AddMod, dialog => EquipmentForm.PickMod(dialog, "Ammo Bins", false, "cmdCancel_Click", () =>
				{
					signals.Add(string.Join(", ", FormHost.ListItems(FormHost.ControlField<ListBox>(dialog, "lstMod")).Select(item => item.Value)
						.Where(name => name.StartsWith("Signal ") && name.Length < 10)));
					then(dialog);
				}));
				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treVehicles"));
				Drone(form, character);
				look(dialog =>
				{
					foreach (string name in new[] { "Off-Road Suspension", "Lighter Than Air", "Engine Customization, Speed", "Improved Economy",
						"Engine Customization, Acceleration" })
					{
						FormHost.ControlField<ListBox>(dialog, "lstMod").SelectedValue = name;
						prices.Add(name + " " + new string(FormHost.ControlField<Label>(dialog, "lblCost").Text.Where(char.IsDigit).ToArray()));
					}
				});
				character.Vehicles.Last().Mods.Add(new VehicleMod(character) { Name = "Modular Electronics" });
				look(dialog => { });
			}, AnswerPurchase);

			Assert.Equal(new[]
			{
				"Off-Road Suspension 1125", "Lighter Than Air 1200", "Engine Customization, Speed 1200", "Improved Economy 8000",
				"Engine Customization, Acceleration 375",
			}, prices);
			Assert.Equal(new[] { "Signal 4, Signal 5", "Signal 10, Signal 4, Signal 5, Signal 6, Signal 7, Signal 8, Signal 9" }, signals);
		}

		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void ARetrofitCostsUpToTenTimesTheVehicle(string fixture)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treVehicles"));
				Retrofit("Obsolete").Holder(form, character);
				character.Nuyen = 45000;

				string asked = null;
				Buy(form, "cmdDeleteVehicle_Click", dialog =>
				{
					NumericUpDown number = FormHost.ControlField<NumericUpDown>(dialog, "nudNumber");
					asked = FormHost.ControlField<Label>(dialog, "lblDescription").Text + " " + number.Minimum + " to " + number.Maximum;
					return EquipmentForm.EnterNumber(dialog, 1000);
				});

				Assert.Equal(KarmaRaiseTests.Title("String_Retrofit") + " 0 to 1000", asked);
				Vehicle drone = character.Vehicles.Last();
				VehicleMod retrofit = drone.Mods.Single(mod => mod.Name == "Retrofit");
				Assert.Equal("45000", retrofit.Cost);
				Assert.Equal(drone.InternalId, KarmaUndoTests.Node(form, "treVehicles", retrofit.InternalId).Parent.Tag);
			}, AnswerPurchase, buttons: new[] { FormHost.IDYES, FormHost.IDOK });
		}

		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void ADeletionThatDoesNotHappenChangesNothing(string fixture)
		{
			EquipmentOutfit outfit = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				TreeView tree = FormHost.ControlField<TreeView>(form, "treVehicles");
				KarmaTooltipTests.OpenTab(tree);
				TreeNode location = KarmaUndoTests.Node(form, "treVehicles", outfit.Ids["van/stored"]).Parent;
				string before = EquipmentOutfit.Saved(character);
				foreach (TreeNode selected in new[]
				{
					null, tree.Nodes[0], location, location.Parent, KarmaUndoTests.Node(form, "treVehicles", outfit.Ids["van/gear/gun"]),
				})
				{
					tree.SelectedNode = selected;
					Assert.Equal("; clean", Click(form, character, "cmdDeleteVehicle_Click"));
				}
				Assert.Equal(before, EquipmentOutfit.Saved(character));
			}, dialog => false, character =>
			{
				outfit = new EquipmentOutfit(character, "Vehicle");
				outfit.Store("Vehicle");
			}, new[] { FormHost.IDNO, FormHost.IDOK });

			Assert.Equal(3, result.DialogTexts.Length);
			Assert.Contains("[" + KarmaRaiseTests.Title("Message_DeleteVehicleLocation") + "]", result.DialogTexts[0]);
			Assert.Contains("[" + KarmaRaiseTests.Title("Message_DeleteVehicle") + "]", result.DialogTexts[1]);
			Assert.StartsWith("'" + KarmaRaiseTests.Title("MessageTitle_CannotRemoveGearWeapon") + "'", result.DialogTexts[2]);
		}

		// Only an empty location leaves the selection on the vehicle, where nothing else asks for saving.
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void ADeletedEmptyLocationIsAChange(string fixture)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				TreeView tree = FormHost.ControlField<TreeView>(form, "treVehicles");
				KarmaTooltipTests.OpenTab(tree);
				TreeNode vehicle = tree.Nodes[0].LastNode;
				tree.SelectedNode = vehicle.Nodes.Cast<TreeNode>().Single();

				Assert.Equal("; dirty", Click(form, character, "cmdDeleteVehicle_Click"));

				Assert.Same(vehicle, tree.SelectedNode);
				Assert.Empty(vehicle.Nodes);
				Assert.Empty(character.Vehicles.Last().Locations);
			}, dialog => false, character =>
			{
				Vehicle vehicle = new Vehicle(character) { Avail = "0", Accel = "0/0", Cost = "0" };
				vehicle.Locations.Add("Shelf");
				character.Vehicles.Add(vehicle);
			}, new[] { FormHost.IDYES });
		}

		[Fact]
		public void APurchaseIsBookedWithItsUndo()
		{
			Character character = new Character { Created = true, Nuyen = 1000000 };
			EquipmentAdder adder = AdderFor(character);

			Vehicle drone = adder.AddVehicle(FordDrone, 10, false).Item;
			adder.AddUsedVehicle(FordDrone, "10R", 3000, 10, false);
			VehicleMod bins = adder.AddVehicleMod("Ammo Bins", 0, 10, false, drone).Item;
			adder.Retrofit(bins, drone, 10);

			Assert.Equal(new[]
			{
				"-4950 Purchased Vehicle Ford LEBD-1 (Medium) AddVehicle",
				"-3300 Purchased Vehicle Ford LEBD-1 (Medium) AddVehicle",
				"-220 Purchased Vehicle Mod Ammo Bins AddVehicleMod",
				"-450 Retrofitted Ford LEBD-1 (Medium) ",
			}, character.ExpenseEntries.Select(entry => entry.Amount + " " + entry.Reason + " " + entry.Undo?.NuyenType));
		}

		// The last Nuyen is enough, a missing one is not.
		[Theory]
		[InlineData(1350, AdditionRefusal.None, 0, "Retrofit")]
		[InlineData(1349, AdditionRefusal.NotEnoughNuyen, 1349, "Obsolete")]
		public void ARefusedRetrofitLeavesTheVehicleAsItIs(int nuyen, AdditionRefusal refusal, int left, string mod)
		{
			Character character = new Character { Created = true, Nuyen = nuyen };
			Vehicle drone = Owned(character, FordDrone);
			drone.Mods.Clear();
			drone.Mods.Add(new VehicleMod(character) { Name = "Obsolete" });

			Assert.Equal(refusal, AdderFor(character).Retrofit(drone.Mods.Single(), drone, Percent).Refusal);

			Assert.Equal(left, character.Nuyen);
			Assert.Equal(mod, drone.Mods.Single().Name);
		}

		[Theory]
		[InlineData("Armor, Normal", 20, 9)]
		[InlineData("Armor, Normal", 3, 3)]
		[InlineData("Turbocharger", 20, 20)]
		public void OnlyArmorStopsAtTheMaximumOfTheVehicle(string name, int wanted, int rating)
		{
			Character character = new Character();
			Vehicle drone = Owned(character, FordDrone);

			Assert.Equal(rating, AdderFor(character).AddVehicleMod(name, wanted, 0, true, drone).Item.Rating);
		}

		// The sidecar takes the last slot and adds Body, which adds slots.
		[Theory]
		[InlineData(true, "Sidecar", AdditionRefusal.None)]
		[InlineData(true, "Ammo Bins", AdditionRefusal.CapacityReached)]
		[InlineData(false, "Ammo Bins", AdditionRefusal.None)]
		public void AModCanBringTheRoomItTakes(bool created, string name, AdditionRefusal refusal)
		{
			Character character = new Character { Created = created, Nuyen = 1000000 };
			character.Options.EnforceCapacity = true;
			Vehicle scooter = Owned(character, "Dodge Scoot (Scooter)");
			Fill(scooter, character, scooter.Slots);

			Assert.Equal(refusal, AdderFor(character).AddVehicleMod(name, 0, 0, false, scooter).Refusal);

			Assert.Equal(refusal == AdditionRefusal.None ? name : "Probe", scooter.Mods.Last().Name);
			Assert.Equal(created && refusal == AdditionRefusal.None ? 1 : 0, character.ExpenseEntries.Count);
		}

		private static string Add(string fixture, Addition addition, bool used)
		{
			addition.Tree = "treVehicles";
			return AdditionProbe.Add(fixture, addition,
				(dialog, button) => EquipmentForm.PickVehicle(dialog, addition.Category, addition.Item, false, button, () =>
					{
						FormHost.ControlField<CheckBox>(dialog, "chkUsedVehicle").Checked = used;
						FormHost.ControlField<NumericUpDown>(dialog, "nudUsedVehicleDiscount").Value = 25;
					})
					|| PickMod(dialog, addition, button)
					|| EquipmentForm.EnterNumber(dialog, Percent, button),
				dialog => !addition.CancelsChoice && KarmaUndoTests.EnterText(dialog));
		}

		private static Action<Form, Character> Used(int slots)
		{
			return (form, character) =>
			{
				Drone(form, character);
				Fill(character.Vehicles.Last(), character, slots);
			};
		}

		private static void Fill(Vehicle vehicle, Character character, int slots)
		{
			vehicle.Mods.Add(new VehicleMod(character) { Name = "Probe", Slots = slots.ToString(), Cost = "0" });
		}

		private static Vehicle Owned(Character character, string name)
		{
			return AdderFor(character).AddVehicle(name, 0, true).Item;
		}
	}
}
