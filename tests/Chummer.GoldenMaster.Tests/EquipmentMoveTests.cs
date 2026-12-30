using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Changing the quantity of a stack, and moving equipment between the character and a vehicle.
	[Collection(AppHost.Collection)]
	public class EquipmentMoveTests
	{
		private const string Reduce = "cmdGearReduceQty_Click";
		private const string ReduceStowed = "cmdVehicleGearReduceQty_Click";
		private const string Split = "cmdGearSplitQty_Click";
		private const string Merge = "cmdGearMergeQty_Click";
		private const string Stow = "cmdGearMoveToVehicle_Click";
		private const string Unload = "cmdVehicleMoveToInventory_Click";
		private const string Mount = "cmdWeaponMoveToVehicle_Click";

		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{ "reduce, some left", "carried: 3 kit -> carried: 2 kit; dirty" },
			{ "reduce, the last", "carried: 1 kit; weapons: gun of kit; bonus: kit -> ; dirty" },
			{ "reduce, the last with a plugin", "carried: 1 kit [1 part]; weapons: gun of part; bonus: part -> ; dirty" },
			{ "reduce, the last plugin", "carried: 2 kit [1 part]; weapons: gun of part; bonus: part -> carried: 2 kit; dirty" },
			{ "reduce, the last in a location", "carried: 1 kit on the shelf; weapons: gun of kit; bonus: kit -> ; dirty" },
			{ "reduce, bound focus", "carried: 1 kit bonded; weapons: gun of kit; bonus: kit; bound: kit -> ; dirty" },
			{ "reduce, stacked focus", "carried: 1 kit; bonus: stack; bound: kit -> ; dirty" },
			{
				"reduce, the last beside another stack",
				"carried: 1 kit, 3 kit; weapons: gun of kit; bonus: kit -> carried: 3 kit; weapons: gun of kit; bonus: "
				+ "twin 2; dirty"
			},
			{ "reduce stowed, some left", "van: 3 kit -> van: 2 kit; dirty" },
			{ "reduce stowed, the last", "van: 1 kit; van weapons: gun of kit -> ; dirty" },
			{ "reduce stowed, the last plugin", "van: 1 kit [1 part]; van weapons: gun of part -> van: 1 kit; dirty" },
			{
				"split",
				"carried: 5 kit [1 part] on the shelf; weapons: gun of kit; bonus: kit -> frmSelectNumber 'Enter the "
				+ "number of items to place in the new stack.' 1 to 4; carried: 3 kit [1 part] on the shelf, 2 kit [1 part] "
				+ "on the shelf; weapons: gun of kit; bonus: kit; dirty"
			},
			{ "split, single item", "carried: 1 kit -> carried: 1 kit; clean" },
			{
				"split, cancelled",
				"carried: 5 kit -> frmSelectNumber 'Enter the number of items to place in the new stack.' 1 to 4; "
				+ "carried: 5 kit; clean"
			},
			{
				"merge, some",
				"carried: 5 kit, 3 kit -> frmSelectNumber 'Enter the number of items to move to the stack.' 1 to 5; "
				+ "carried: 3 kit, 5 kit; dirty"
			},
			{
				"merge, all",
				"carried: 5 kit, 3 kit; weapons: gun of kit; bonus: kit -> frmSelectNumber 'Enter the number of items to "
				+ "move to the stack.' 1 to 5; carried: 8 kit; weapons: gun of kit; bonus: twin 2; dirty"
			},
			{
				"merge, all with a plugin",
				"carried: 5 kit [1 part], 3 kit [1 part]; weapons: gun of part; bonus: part -> frmSelectNumber 'Enter the "
				+ "number of items to move to the stack.' 1 to 5; carried: 8 kit [1 part]; weapons: gun of part; bonus: "
				+ "part; dirty"
			},
			{
				"merge, all into a location",
				"carried: 5 kit, 3 kit on the shelf -> frmSelectNumber 'Enter the number of items to move to the stack.' "
				+ "1 to 5; carried: 8 kit on the shelf; dirty"
			},
			{
				"merge, another note and name",
				"carried: 5 kit, 3 kit -> frmSelectNumber 'Enter the number of items to move to the stack.' 1 to 5; "
				+ "carried: 8 kit; dirty"
			},
			{
				"merge, another plugin",
				"carried: 5 kit [1 part], 3 kit [1 part (other)] -> carried: 5 kit [1 part], 3 kit [1 part (other)]; clean"
			},
			{ "merge, without the plugin", "carried: 5 kit [1 part], 3 kit -> carried: 5 kit [1 part], 3 kit; clean" },
			{ "merge, another extra", "carried: 5 kit, 3 kit (other) -> carried: 5 kit, 3 kit (other); clean" },
			{
				"merge, cancelled",
				"carried: 5 kit, 3 kit -> frmSelectNumber 'Enter the number of items to move to the stack.' 1 to 5; "
				+ "carried: 5 kit, 3 kit; clean"
			},
			{
				"merge, no stack chosen",
				"carried: 5 kit, 3 kit, 4 kit -> offers kit x3, kit x4; carried: 5 kit, 3 kit, 4 kit; clean"
			},
			{
				"merge, bound focus",
				"carried: 1 kit bonded, 1 kit; weapons: gun of kit; bonus: kit; bound: kit -> frmSelectNumber 'Enter the "
				+ "number of items to move to the stack.' 1 to 1; carried: 2 kit; weapons: gun of kit; dirty"
			},
			{
				"merge, stacked focus",
				"carried: 1 kit, 1 kit; bonus: stack; bound: kit -> frmSelectNumber 'Enter the number of items to move to "
				+ "the stack.' 1 to 1; carried: 2 kit; dirty"
			},
			{
				"stow, some",
				"carried: 5 kit [1 part] on the shelf; weapons: gun of kit; bonus: kit -> offers van; frmSelectNumber "
				+ "'Enter the number of items to move.' 1 to 5; carried: 3 kit [1 part] on the shelf; weapons: gun of kit; "
				+ "van: 2 kit [1 part]; bonus: kit; dirty"
			},
			{
				"stow, all",
				"carried: 5 kit [1 part]; weapons: gun of part, gun of kit; bonus: part, kit -> offers van; "
				+ "frmSelectNumber 'Enter the number of items to move.' 1 to 5; van: 5 kit [1 part]; "
				+ "van weapons: gun of kit (mounted), gun of part (mounted); dirty"
			},
			{ "stow, single item", "carried: 1 kit -> offers van; van: 1 kit; dirty" },
			{
				"stow, cancelled",
				"carried: 5 kit -> offers van; frmSelectNumber 'Enter the number of items to move.' 1 to 5; carried: 5 "
				+ "kit; clean"
			},
			{ "stow, no vehicle chosen", "carried: 5 kit -> offers van; carried: 5 kit; clean" },
			{
				"stow, joins",
				"carried: 5 kit [1 part]; van: 3 kit [1 part] -> offers van; frmSelectNumber 'Enter the number of items "
				+ "to move.' 1 to 5; van: 8 kit [1 part]; dirty"
			},
			{
				"stow, joins in a location",
				"carried: 5 kit; van: 3 kit on the shelf -> offers van; frmSelectNumber 'Enter the number of items to "
				+ "move.' 1 to 5; carried: 3 kit; van: 5 kit on the shelf; dirty"
			},
			{
				"stow, joins one of two",
				"carried: 5 kit; van: 3 kit, 4 kit -> offers van; frmSelectNumber 'Enter the number of items to move.' 1 "
				+ "to 5; carried: 3 kit; van: 3 kit, 6 kit; dirty"
			},
			{
				"stow, another stack behind",
				"carried: 5 kit; van: 3 kit, 4 kit [1 part] -> offers van; frmSelectNumber 'Enter the number of items to "
				+ "move.' 1 to 5; carried: 3 kit; van: 5 kit, 4 kit [1 part]; dirty"
			},
			{
				"stow, another note",
				"carried: 5 kit; van: 3 kit -> offers van; frmSelectNumber 'Enter the number of items to move.' 1 to 5; "
				+ "carried: 3 kit; van: 3 kit, 2 kit; dirty"
			},
			{
				"stow, another own name",
				"carried: 5 kit; van: 3 kit -> offers van; frmSelectNumber 'Enter the number of items to move.' 1 to 5; "
				+ "carried: 3 kit; van: 3 kit, 2 kit; dirty"
			},
			{
				"stow, bound focus",
				"carried: 1 kit bonded; weapons: gun of kit; bonus: kit; bound: kit -> offers van; van: 1 kit; "
				+ "van weapons: gun of kit (mounted); dirty"
			},
			{
				"unload, some",
				"van: 5 kit [1 part]; van weapons: gun of kit -> frmSelectNumber 'Enter the number of items to move.' 1 "
				+ "to 5; carried: 2 kit [1 part]; van: 3 kit [1 part]; van weapons: gun of kit; bonus: copy of kit; dirty"
			},
			{
				"unload, all",
				"van: 5 kit [1 part]; van weapons: gun of part, gun of kit -> frmSelectNumber 'Enter the number of items "
				+ "to move.' 1 to 5; carried: 5 kit [1 part]; weapons: gun of kit, gun of part; bonus: "
				+ "copy of kit, copy of part; dirty"
			},
			{ "unload, single item", "van: 1 kit -> carried: 1 kit; dirty" },
			{ "unload, cancelled", "van: 5 kit -> frmSelectNumber 'Enter the number of items to move.' 1 to 5; van: 5 kit; clean" },
			{
				"unload, from a location",
				"van: 5 kit on the shelf -> frmSelectNumber 'Enter the number of items to move.' 1 to 5; carried: 2 kit; "
				+ "van: 3 kit on the shelf; dirty"
			},
			{
				"unload, joins",
				"carried: 3 kit [1 part]; van: 5 kit [1 part] -> frmSelectNumber 'Enter the number of items to move.' 1 "
				+ "to 5; carried: 8 kit [1 part]; dirty"
			},
			{
				"unload, joins in a location",
				"carried: 3 kit on the shelf; van: 5 kit -> frmSelectNumber 'Enter the number of items to move.' 1 to 5; "
				+ "carried: 5 kit on the shelf; van: 3 kit; dirty"
			},
			{
				"unload, another stack behind",
				"carried: 3 kit, 4 kit [1 part]; van: 5 kit -> frmSelectNumber 'Enter the number of items to move.' 1 to "
				+ "5; carried: 5 kit, 4 kit [1 part]; van: 3 kit; dirty"
			},
			{ "unload, plugin", "van: 1 kit [1 part] -> carried: 1 part; van: 1 kit; dirty" },
			{ "unload, focus", "van: 1 kit; van weapons: gun of kit -> carried: 1 kit; weapons: gun of kit; dirty" },
			{
				"mount weapon",
				"weapons: rifle, gun of chip of rifle, gun of chip of under; bonus: chip of rifle, chip of under -> "
				+ "offers van; offers Weapon Mount , Mechanical Arm ; van weapons: gun of chip of rifle (mounted), gun of "
				+ "chip of under (mounted); mounted: rifle (mounted); dirty"
			},
			{
				"mount weapon, no vehicle chosen",
				"weapons: rifle, gun of chip of rifle, gun of chip of under; bonus: chip of rifle, chip of under -> "
				+ "offers van; weapons: rifle, gun of chip of rifle, gun of chip of under; bonus: chip of rifle, chip of "
				+ "under; clean"
			},
			{
				"mount weapon, no mount chosen",
				"weapons: rifle, gun of chip of rifle, gun of chip of under; bonus: chip of rifle, chip of under -> "
				+ "offers van; offers Weapon Mount , Mechanical Arm ; weapons: rifle, gun of chip of rifle, gun of chip of "
				+ "under; bonus: chip of rifle, chip of under; clean"
			},
			{
				"unload weapon from a mount",
				"mounted: rifle (mounted) -> weapons: rifle; bonus: chip of rifle, chip of under; dirty"
			},
			{
				"unload weapon with those of its gear",
				"van weapons: gun of chip of rifle, gun of chip of under; mounted: rifle (mounted) -> weapons: rifle, "
				+ "gun of chip of rifle, gun of chip of under; bonus: chip of rifle, chip of under; dirty"
			},
			{
				"unload weapon beside another",
				"mounted: rifle (mounted), other (mounted) -> weapons: rifle; mounted: other (mounted); bonus: chip of rifle, "
				+ "chip of under; dirty"
			},
			{ "unload weapon from the vehicle", "van weapons: rifle (mounted) -> van weapons: rifle (mounted); clean" },
			{ "unload underbarrel weapon", "mounted: rifle (mounted) -> mounted: rifle (mounted); clean" },
			{ "messages | cmdGearSplitQty_Click", "; 'Cannot Split Gear' [OK] [You cannot split a single item.] -> OK" },
			{
				"messages | cmdGearMergeQty_Click",
				"; 'Cannot Merge Gear' [OK] [No exact matches for this item were found.] -> OK, 'Cannot Merge Gear' [OK] "
				+ "[No exact matches for this item were found.] -> OK, 'Cannot Merge Gear' [OK] [No exact matches for this "
				+ "item were found.] -> OK"
			},
			{
				"messages | cmdVehicleMoveToInventory_Click",
				"; 'Cannot Remove Gear Weapon' [OK] [You cannot remove a Weapon created by Gear from here. You must "
				+ "remove the Gear from the Vehicle instead.] -> OK"
			},
		};

		// - a case sets up its own equipment and returns the item to select
		// - the number answers the dialog for the quantity, 0 cancels it
		// - a negative one cancels the first or second choice of an item instead
		private static readonly Dictionary<string, Tuple<string, int, Func<Scene, CatalogEntity>>> Cases =
			new Dictionary<string, Tuple<string, int, Func<Scene, CatalogEntity>>>
		{
			{ "reduce, some left", Case(Reduce, 0, scene => scene.Carried("kit", 3)) },
			{ "reduce, the last", Case(Reduce, 0, scene => scene.Giving(scene.Carried("kit", 1))) },
			{ "reduce, the last with a plugin", Case(Reduce, 0, scene => scene.WithPlugin(scene.Carried("kit", 1), true)) },
			{ "reduce, the last plugin", Case(Reduce, 0, scene => scene.WithPlugin(scene.Carried("kit", 2), true).Children[0]) },
			{ "reduce, the last in a location", Case(Reduce, 0, scene => scene.At(scene.Giving(scene.Carried("kit", 1)))) },
			{ "reduce, bound focus", Case(Reduce, 0, scene => scene.Bound(scene.Carried("kit", 1))) },
			{ "reduce, stacked focus", Case(Reduce, 0, scene => scene.BoundStack(scene.Carried("kit", 1))) },
			{ "reduce, the last beside another stack", Case(Reduce, 0, scene => scene.Twin(scene.Giving(scene.Carried("kit", 1)), 3)) },

			{ "reduce stowed, some left", Case(ReduceStowed, 0, scene => scene.Stowed("kit", 3)) },
			{ "reduce stowed, the last", Case(ReduceStowed, 0, scene => scene.Giving(scene.Stowed("kit", 1))) },
			{ "reduce stowed, the last plugin", Case(ReduceStowed, 0, scene => scene.WithPlugin(scene.Stowed("kit", 1), true).Children[0]) },

			{ "split", Case(Split, 2, scene => scene.At(scene.Giving(scene.WithPlugin(scene.Carried("kit", 5))))) },
			{ "split, single item", Case(Split, 1, scene => scene.Carried("kit", 1)) },
			{ "split, cancelled", Case(Split, 0, scene => scene.Carried("kit", 5)) },

			{ "merge, some", Case(Merge, 2, scene => scene.Twin(scene.Carried("kit", 5), 3)) },
			{ "merge, all", Case(Merge, 5, scene => scene.Twin(scene.Giving(scene.Carried("kit", 5)), 3)) },
			{ "merge, all with a plugin", Case(Merge, 5, scene => scene.Twin(scene.WithPlugin(scene.Carried("kit", 5), true), 3)) },
			{ "merge, all into a location", Case(Merge, 5, scene => scene.Twin(scene.Carried("kit", 5), 3, twin => scene.At(twin))) },
			{ "merge, another note and name", Case(Merge, 5, scene => scene.Twin(scene.Carried("kit", 5), 3, twin => { twin.Notes = "note"; twin.GearName = "own"; })) },
			{ "merge, another plugin", Case(Merge, 5, scene => scene.Twin(scene.WithPlugin(scene.Carried("kit", 5)), 3, twin => twin.Children[0].Extra = "other")) },
			{ "merge, without the plugin", Case(Merge, 5, scene => scene.Twin(scene.WithPlugin(scene.Carried("kit", 5)), 3, twin => twin.Children.Clear())) },
			{ "merge, another extra", Case(Merge, 5, scene => scene.Twin(scene.Carried("kit", 5), 3, twin => twin.Extra = "other")) },
			{ "merge, cancelled", Case(Merge, 0, scene => scene.Twin(scene.Carried("kit", 5), 3)) },
			{ "merge, no stack chosen", Case(Merge, -1, scene => scene.Twin(scene.Twin(scene.Carried("kit", 5), 3), 4)) },
			{ "merge, bound focus", Case(Merge, 1, scene => scene.Bound(scene.Twin(scene.Carried("kit", 1), 1))) },
			{ "merge, stacked focus", Case(Merge, 1, scene => scene.BoundStack(scene.Twin(scene.Carried("kit", 1), 1))) },

			{ "stow, some", Case(Stow, 2, scene => scene.At(scene.Giving(scene.WithPlugin(scene.Carried("kit", 5))))) },
			{ "stow, all", Case(Stow, 5, scene => scene.Giving(scene.WithPlugin(scene.Carried("kit", 5), true))) },
			{ "stow, single item", Case(Stow, 0, scene => scene.Carried("kit", 1)) },
			{ "stow, cancelled", Case(Stow, 0, scene => scene.Carried("kit", 5)) },
			{ "stow, no vehicle chosen", Case(Stow, -1, scene => scene.Carried("kit", 5)) },
			{ "stow, joins", Case(Stow, 5, scene => scene.Twin(scene.WithPlugin(scene.Carried("kit", 5)), 3, null, scene.Van.Gear)) },
			{ "stow, joins in a location", Case(Stow, 2, scene => scene.Twin(scene.Carried("kit", 5), 3, twin => scene.At(twin), scene.Van.Gear)) },
			{ "stow, joins one of two", Case(Stow, 2, scene => scene.Twin(scene.Twin(scene.Carried("kit", 5), 3, null, scene.Van.Gear), 4, null, scene.Van.Gear)) },
			{ "stow, another stack behind", Case(Stow, 2, scene => scene.Twin(scene.Twin(scene.Carried("kit", 5), 3, null, scene.Van.Gear), 4,
				twin => scene.WithPlugin(twin), scene.Van.Gear)) },
			{ "stow, another note", Case(Stow, 2, scene => scene.Twin(scene.Carried("kit", 5), 3, twin => twin.Notes = "note", scene.Van.Gear)) },
			{ "stow, another own name", Case(Stow, 2, scene => scene.Twin(scene.Carried("kit", 5), 3, twin => twin.GearName = "own", scene.Van.Gear)) },
			{ "stow, bound focus", Case(Stow, 0, scene => scene.Bound(scene.Carried("kit", 1))) },

			{ "unload, some", Case(Unload, 2, scene => scene.Giving(scene.WithPlugin(scene.Stowed("kit", 5)))) },
			{ "unload, all", Case(Unload, 5, scene => scene.Giving(scene.WithPlugin(scene.Stowed("kit", 5), true))) },
			{ "unload, single item", Case(Unload, 0, scene => scene.Stowed("kit", 1)) },
			{ "unload, cancelled", Case(Unload, 0, scene => scene.Stowed("kit", 5)) },
			{ "unload, from a location", Case(Unload, 2, scene => scene.At(scene.Stowed("kit", 5))) },
			{ "unload, joins", Case(Unload, 5, scene => scene.Twin(scene.WithPlugin(scene.Stowed("kit", 5)), 3, null, scene.Character.Gear)) },
			{ "unload, joins in a location", Case(Unload, 2, scene => scene.Twin(scene.Stowed("kit", 5), 3, twin => scene.At(twin), scene.Character.Gear)) },
			{ "unload, another stack behind", Case(Unload, 2, scene => scene.Twin(scene.Twin(scene.Stowed("kit", 5), 3, null, scene.Character.Gear), 4,
				twin => scene.WithPlugin(twin), scene.Character.Gear)) },
			{ "unload, plugin", Case(Unload, 0, scene => scene.WithPlugin(scene.Stowed("kit", 1)).Children[0]) },
			{ "unload, focus", Case(Unload, 0, scene => scene.Focus(scene.Stowed("kit", 1))) },

			{ "mount weapon", Case(Mount, 0, scene => scene.Armed(scene.Character.Weapons)) },
			{ "mount weapon, no vehicle chosen", Case(Mount, -1, scene => scene.Armed(scene.Character.Weapons)) },
			{ "mount weapon, no mount chosen", Case(Mount, -2, scene => scene.Armed(scene.Character.Weapons)) },
			{ "unload weapon from a mount", Case(Unload, 0, scene => scene.Armed(scene.Van.Mods[1].Weapons)) },
			{ "unload weapon with those of its gear", Case(Unload, 0, scene => scene.Supplied(scene.Armed(scene.Van.Mods[1].Weapons))) },
			{ "unload weapon beside another", Case(Unload, 0, scene => scene.Beside(scene.Armed(scene.Van.Mods[1].Weapons), scene.Van.Mods[1].Weapons)) },
			{ "unload weapon from the vehicle", Case(Unload, 0, scene => scene.Armed(scene.Van.Weapons)) },
			{ "unload underbarrel weapon", Case(Unload, 0, scene => scene.Armed(scene.Van.Mods[1].Weapons).UnderbarrelWeapons[0]) },
		};

		private static Tuple<string, int, Func<Scene, CatalogEntity>> Case(string handler, int number, Func<Scene, CatalogEntity> prepare)
		{
			return Tuple.Create(handler, number, prepare);
		}

		// - one form for the cases of a handler, because opening it is slow
		// - names start with the case, so no case finds the stacks of another one
		[Theory]
		[InlineData(Reduce)]
		[InlineData(ReduceStowed)]
		[InlineData(Split)]
		[InlineData(Merge)]
		[InlineData(Stow)]
		[InlineData(Unload)]
		[InlineData(Mount)]
		public void WhatAClickChanges(string handler)
		{
			string[] names = Cases.Keys.Where(name => Cases[name].Item1 == handler).ToArray();
			Dictionary<string, string> actual = new Dictionary<string, string>();
			Dictionary<string, Scene> scenes = null;
			Scene current = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				foreach (string name in names)
				{
					current = scenes[name];
					string before = current.Describe(form);
					string tree = EquipmentOutfit.Trees.Select(EquipmentOutfit.TreeName).First(candidate =>
						FormHost.Nodes(FormHost.ControlField<TreeView>(form, candidate).Nodes).Any(node => Convert.ToString(node.Tag) == current.SelectedId));
					KarmaUndoTests.Pick(form, tree, current.SelectedId);
					FormHost.SetClean(form);
					FormHost.Click(form, handler);
					actual.Add(name, before + " -> " + current.Asked + current.Describe(form) + current.FoldedAway(form) + (FormHost.IsDirty(form) ? "; dirty" : "; clean"));
				}
			}, dialog => current.Answer(dialog), character =>
			{
				character.Gear.Clear();
				character.Weapons.Clear();
				character.Vehicles.Clear();
				scenes = names.ToDictionary(name => name, name => new Scene(character, name, Cases[name].Item2, Cases[name].Item3));
			}, new[] { FormHost.IDYES, FormHost.IDOK });

			string messages = "messages | " + handler;
			string told = AdditionProbe.Told(result);
			if (told != "")
				actual.Add(messages, told);
			PinnedLines.AssertEqual("moves", Pinned.Where(pair => names.Contains(pair.Key) || pair.Key == messages)
				.ToDictionary(pair => pair.Key, pair => pair.Value), actual);
		}

		[Fact]
		public void AWeaponNeedsAMount()
		{
			Scene scene = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				KarmaUndoTests.Pick(form, "treWeapons", scene.SelectedId);

				FormHost.Click(form, Mount);

				Assert.Contains(character.Weapons, weapon => weapon.InternalId == scene.SelectedId);
			}, dialog => false, character =>
			{
				character.Vehicles.Clear();
				scene = new Scene(character, "no mount", 0, own => own.Armed(character.Weapons));
				scene.Van.Mods.RemoveAll(mod => mod.AllowWeapons);
			});

			Assert.Equal(LanguageManager.Instance.GetString("MessageTitle_CannotMoveWeapons"), Assert.Single(result.DialogTitles));
		}

		// The bonds are there only after opening: the form checks the limit then as well.
		[Fact]
		public void ReducingGearWithTwoFociAboveTheLimit()
		{
			Scene scene = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				Gear[] foci = { KarmaUndoTests.AddFocus(character, 100), KarmaUndoTests.AddFocus(character, 100) };
				foreach (Gear focus in foci)
				{
					focus.Bonded = true;
					character.Foci.Add(new Focus { GearId = focus.InternalId, Rating = 100 });
					character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.Memory, "", "", 1,
						Improvement.ImprovementSource.Gear, focus.InternalId, false));
				}
				KarmaUndoTests.Pick(form, "treGear", scene.SelectedId);
				FormHost.SetClean(form);

				FormHost.Click(form, Reduce);

				Assert.Equal("carried: 2 kit", scene.Describe(form));
				Assert.True(FormHost.IsDirty(form));
				Assert.Empty(character.Foci);
				Assert.All(foci, focus => Assert.False(focus.Bonded));
				Assert.All(FormHost.ControlField<TreeView>(form, "treFoci").Nodes.Cast<TreeNode>(), node => Assert.False(node.Checked));
				Assert.DoesNotContain(character.Improvements, entry => foci.Any(focus => focus.InternalId == entry.SourceName));
			}, dialog => false, character =>
			{
				character.IgnoreRules = false;
				character.Foci.Clear();
				character.Gear.Clear();
				scene = new Scene(character, "limit", 0, own => own.Carried("kit", 3));
			}, new[] { FormHost.IDYES, FormHost.IDOK });

			Assert.Single(result.DialogTitles, LanguageManager.Instance.GetString("MessageTitle_FocusMaximum"));
		}

		// The equipment of one case.
		private sealed class Scene
		{
			internal readonly Character Character;
			internal readonly Vehicle Van;
			internal readonly string SelectedId;
			internal string Asked = "";
			private readonly string prefix;
			private readonly int number;
			private int choices;
			private readonly Dictionary<string, string> labels = new Dictionary<string, string>();

			internal Scene(Character character, string name, int number, Func<Scene, CatalogEntity> prepare)
			{
				Character = character;
				prefix = name + ": ";
				this.number = number;
				Van = new Vehicle(character) { Name = prefix + "van", Avail = "0", Cost = "0", Accel = "0/0" };
				foreach (string mod in new[] { "Ammo Bins ", "Weapon Mount ", "Mechanical Arm " })
					Van.Mods.Add(new VehicleMod(character) { Name = mod + prefix, Avail = "0", Cost = "0" });
				character.Vehicles.Add(Van);
				SelectedId = IdOf(prepare(this));
			}

			private static string IdOf(CatalogEntity item)
			{
				return item is Weapon weapon ? weapon.InternalId : ((Gear)item).InternalId;
			}

			internal Gear Carried(string name, int quantity)
			{
				return Add(name, quantity, Character.Gear);
			}

			internal Gear Stowed(string name, int quantity)
			{
				return Add(name, quantity, Van.Gear);
			}

			private Gear Add(string name, int quantity, List<Gear> holder)
			{
				Gear gear = new Gear(Character) { Name = prefix + name, Category = "Tools", Avail = "0", Cost = "0", Capacity = "0", Quantity = quantity };
				labels.Add(gear.InternalId, name);
				holder.Add(gear);
				return gear;
			}

			internal Gear WithPlugin(Gear gear, bool giving = false)
			{
				Gear plugin = Add("part", 1, gear.Children);
				plugin.Parent = gear;
				if (giving)
					Giving(plugin);
				return gear;
			}

			// It brings a weapon and gives a bonus, in a vehicle only the weapon.
			internal Gear Giving(Gear gear)
			{
				bool stowed = NuyenUndoTests.WithPlugins(Van.Gear).Contains(gear);
				gear.WeaponID = AddWeapon("gun of " + labels[gear.InternalId], stowed ? Van.Weapons : Character.Weapons).InternalId;
				gear.Bonus = MemoryBonus();
				if (!stowed)
					Character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.Memory, "", "", 1,
						Improvement.ImprovementSource.Gear, gear.InternalId, false));
				return gear;
			}

			private static XmlNode MemoryBonus()
			{
				return ProbeObjects.Bonus("<memory>1</memory>");
			}

			private Weapon AddWeapon(string name, List<Weapon> holder)
			{
				Weapon weapon = new Weapon(Character)
					{ Name = prefix + name, Category = "Gear", Avail = "0", RC = "0", AP = "0", Damage = "1P", Ammo = "1", Mode = "SS" };
				labels.Add(weapon.InternalId, name);
				holder.Add(weapon);
				return weapon;
			}

			internal Gear At(Gear gear)
			{
				gear.Location = prefix + "shelf";
				(Van.Gear.Contains(gear) ? Van.Locations : Character.Locations).Add(gear.Location);
				return gear;
			}

			internal Gear Focus(Gear gear)
			{
				gear.Category = "Foci";
				return Giving(gear);
			}

			internal Gear Bound(Gear gear)
			{
				Focus(gear).Bonded = true;
				Character.Foci.Add(new Focus { GearId = gear.InternalId, Rating = 1 });
				return SameCategory(gear, gear.Category);
			}

			private Gear SameCategory(Gear gear, string category)
			{
				foreach (Gear twin in Character.Gear.Where(other => other.Name == gear.Name))
					twin.Category = category;
				return gear;
			}

			internal Gear BoundStack(Gear gear)
			{
				StackedFocus stack = new StackedFocus(Character) { GearId = gear.InternalId, Bonded = true };
				// The form gives the bonus anew when it lists the foci.
				stack.Gear.Add(new Gear(Character) { Name = prefix + "inside", Category = "Foci", Bonus = MemoryBonus() });
				Character.StackedFoci.Add(stack);
				labels.Add(stack.InternalId, "stack");
				return SameCategory(gear, "Stacked Focus");
			}

			// - another stack of the same, beside it or in the given list
			// - returns the first one
			internal Gear Twin(Gear gear, int quantity, Action<Gear> change = null, List<Gear> holder = null)
			{
				Gear twin = Add("twin " + labels.Count, quantity, holder ?? Character.Gear);
				twin.Name = gear.Name;
				foreach (Gear part in gear.Children)
					WithPlugin(twin);
				change?.Invoke(twin);
				return gear;
			}

			// With gear in an accessory of its own and of its underbarrel weapon.
			internal Weapon Armed(List<Weapon> holder)
			{
				Weapon rifle = AddWeapon("rifle", holder);
				rifle.VehicleMounted = holder != Character.Weapons;
				Weapon under = AddWeapon("under", rifle.UnderbarrelWeapons);
				under.IsUnderbarrelWeapon = true;
				foreach (Weapon weapon in new[] { rifle, under })
				{
					WeaponAccessory scope = new WeaponAccessory(Character) { Name = prefix + "scope", Avail = "0", Cost = "0", RC = "0", Parent = weapon };
					weapon.WeaponAccessories.Add(scope);
					Gear chip = Add("chip of " + labels[weapon.InternalId], 1, scope.Gear);
					if (rifle.VehicleMounted)
						chip.Bonus = MemoryBonus();
					else
						Giving(chip);
				}
				return rifle;
			}

			// The gear in the mounted weapon brought weapons into the vehicle.
			internal Weapon Supplied(Weapon rifle)
			{
				foreach (WeaponAccessory scope in rifle.WeaponAccessories.Concat(rifle.UnderbarrelWeapons[0].WeaponAccessories))
					scope.Gear[0].WeaponID = AddWeapon("gun of " + labels[scope.Gear[0].InternalId], Van.Weapons).InternalId;
				return rifle;
			}

			// The form selects the other one next, with the same boxes checked.
			internal Weapon Beside(Weapon weapon, List<Weapon> holder)
			{
				AddWeapon("other", holder).VehicleMounted = true;
				return weapon;
			}

			internal bool Answer(Form dialog)
			{
				if (dialog is frmSelectNumber)
				{
					NumericUpDown range = FormHost.ControlField<NumericUpDown>(dialog, "nudNumber");
					Asked += PromptHost.Question(dialog) + " " + range.Minimum + " to " + range.Maximum
						+ (PromptHost.CanCancel(dialog) ? "" : ", cannot be cancelled") + "; ";
					return EquipmentForm.EnterNumber(dialog, Math.Max(number, 1), number == 0 ? "cmdCancel_Click" : "cmdOK_Click");
				}
				if (!(dialog is frmSelectItem))
				{
					Asked += dialog == null ? "" : PromptHost.Question(dialog) + "; ";
					return false;
				}
				return FormHost.Confirm<frmSelectItem>(dialog, () =>
				{
					ComboBox list = FormHost.ControlField<ComboBox>(dialog, "cboAmmo");
					ListItem[] own = FormHost.ListItems(list).Where(item => item.Name.Contains(prefix)).ToArray();
					Asked += "offers " + Short(string.Join(", ", own.Select(item => item.Name))) + "; ";
					list.SelectedValue = own[0].Value;
				}, ++choices == -number ? "cmdCancel_Click" : "cmdOK_Click");
			}

			// What the character has, what of it gives a bonus, and where the trees show something else.
			internal string Describe(Form form)
			{
				string[] parts =
				{
					Part("carried", Character.Gear.Where(IsOwn).Select(Describe)),
					Part("weapons", Character.Weapons.Where(IsOwn).Select(Describe)),
					Part("van", Van.Gear.Select(Describe)),
					Part("van weapons", Van.Weapons.Select(Describe)),
					Part("mounted", Van.Mods.SelectMany(mod => mod.Weapons).Select(Describe)),
					Part("bonus", Character.Improvements.Where(entry => entry.ImproveType == Improvement.ImprovementType.Memory)
						.Select(entry => Label(entry.SourceName)).Where(label => label != null)),
					Part("bound", Character.Foci.Select(focus => focus.GearId).Concat(Character.StackedFoci.Select(stack => stack.GearId))
						.Select(Label).Where(label => label != null)),
					Part("shown wrong", ShownWrong(form)),
				};
				return string.Join("; ", parts.Where(part => part != ""));
			}

			private static string Part(string title, IEnumerable<string> items)
			{
				string list = string.Join(", ", items);
				return list == "" ? "" : title + ": " + list;
			}

			private bool IsOwn(CatalogEntity item)
			{
				return item.Name.StartsWith(prefix);
			}

			private string Short(string text)
			{
				return text.Replace(prefix, "");
			}

			private static string Describe(Gear gear)
			{
				return gear.Quantity + " " + gear.Name.Substring(gear.Name.IndexOf(": ") + 2) + (gear.Extra == "" ? "" : " (" + gear.Extra + ")")
					+ (gear.Children.Count == 0 ? "" : " [" + string.Join(", ", gear.Children.Select(Describe)) + "]")
					+ (gear.Bonded ? " bonded" : "") + (string.IsNullOrEmpty(gear.Location) ? "" : " on the shelf");
			}

			private string Describe(Weapon weapon)
			{
				return Short(weapon.Name) + (weapon.VehicleMounted ? " (mounted)" : "");
			}

			private IEnumerable<Gear> Everything()
			{
				return NuyenUndoTests.WithPlugins(Character.Gear.Where(IsOwn).Concat(Van.Gear));
			}

			// Null for the equipment of another case.
			private string Label(string id)
			{
				if (labels.ContainsKey(id))
					return labels[id] + (Everything().Any(gear => gear.InternalId == id) || labels[id].StartsWith("chip") || labels[id] == "stack" ? "" : " (gone)");
				Gear copy = Everything().FirstOrDefault(gear => gear.InternalId == id);
				return copy == null ? null : "copy of " + Short(copy.Name);
			}

			private IEnumerable<string> ShownWrong(Form form)
			{
				Dictionary<string, string> shown = Shown(form, "treGear").Concat(Shown(form, "treVehicles"))
					.ToDictionary(node => Convert.ToString(node.Tag), node => node.Text);
				foreach (Gear gear in Everything())
				{
					string text;
					if (!shown.TryGetValue(gear.InternalId, out text))
						yield return "no " + Describe(gear);
					else if (text != gear.DisplayName)
						yield return Short(text) + " instead of " + Describe(gear);
				}
				HashSet<string> there = new HashSet<string>(Everything().Select(gear => gear.InternalId));
				there.UnionWith(Character.StackedFoci.Where(stack => there.Contains(stack.GearId)).Select(stack => stack.InternalId).ToArray());
				foreach (KeyValuePair<string, string> node in shown.Where(node => !there.Contains(node.Key) && node.Value.Contains(prefix + "kit")))
					yield return Short(node.Value) + " is gone";
				foreach (TreeNode focus in Shown(form, "treFoci").Where(node => node.Text.Contains(prefix)
					&& !there.Contains(Convert.ToString(node.Tag))))
					yield return "focus " + Short(focus.Text);
				foreach (string tree in new[] { "treWeapons", "treVehicles" })
				{
					string[] nodes = Shown(form, tree).Select(node => Convert.ToString(node.Tag)).ToArray();
					IEnumerable<Weapon> weapons = tree == "treWeapons" ? Character.Weapons : Van.Weapons.Concat(Van.Mods.SelectMany(mod => mod.Weapons));
					foreach (string id in labels.Keys.Where(id => labels[id].StartsWith("gun") || labels[id] == "rifle"))
						if (nodes.Contains(id) != weapons.Any(weapon => weapon.InternalId == id))
							yield return labels[id] + " in " + tree;
				}
				foreach (string kind in new[] { "Gear", "Vehicle" })
				{
					string selected = Convert.ToString(FormHost.ControlField<TreeView>(form, EquipmentOutfit.TreeName(kind)).SelectedNode?.Tag);
					string quantity = FormHost.ControlField<Label>(form, kind == "Gear" ? "lblGearQty" : "lblVehicleGearQty").Text;
					foreach (Gear gear in Everything().Where(gear => gear.InternalId == selected && gear.Quantity.ToString() != quantity))
						yield return "quantity " + quantity + " of " + Describe(gear);
				}
				foreach (TreeNode node in Shown(form, "treWeapons").Concat(Shown(form, "treVehicles"))
					.Where(node => node.Text == prefix + "rifle" || node.Text.StartsWith(prefix + "gun")))
					if (node.ContextMenuStrip != FormHost.ControlField<ContextMenuStrip>(form, node.TreeView.Name == "treWeapons" ? "cmsWeapon" : "cmsVehicleWeapon"))
						yield return Short(node.Text) + " with the menu of another tree";
			}

			// Only after the click: at first the vehicles are closed.
			internal string FoldedAway(Form form)
			{
				return Shown(form, "treVehicles").Any(node => node.Text == prefix + "rifle" && !node.Parent.IsExpanded) ? "; rifle folded away" : "";
			}

			private static IEnumerable<TreeNode> Shown(Form form, string tree)
			{
				return FormHost.Nodes(FormHost.ControlField<TreeView>(form, tree).Nodes);
			}
		}
	}
}
