using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - adding cyberware and bioware in both forms: what is refused, and what stays behind
	[Collection(AppHost.Collection)]
	public class ImplantAdditionTests
	{
		private const string Creation = DeleteButtonTests.MagicianInCreation;
		private const string Career = KarmaRaiseTests.Magician;
		private const string AddCyberware = "cmdAddCyberware_Click";
		private const string AddBioware = "cmdAddBioware_Click";
		private const string AddPlugin = "tsCyberwareAddAsPlugin_Click";
		private const string AddToVehicle = "tsVehicleAddCyberware_Click";

		// - the case ends with what it changes, whether the form asks for saving, and the selected node
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{
				"career | bioware",
				"Orthoskin (Basic, Standard, ESS 0.25, cost 30000), bonus Bioware BallisticArmor, bonus "
				+ "Bioware ImpactArmor, bonus EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES, "
				+ "Nuyen 970000, entries 1; dirty; on Orthoskin (Rating 1)"
			},
			{
				"career | bioware, choice cancelled, add more",
				"; clean; on Selected Bioware; 'Select a Number' [30000] [Cancel] [Select a Cost for "
				+ "Chemical Gland.] [OK] -> WM_CLOSE, 'Select a Value' [Cancel] [Enter a value for "
				+ "Chemical Gland.] [OK] -> WM_CLOSE"
			},
			{
				"career | bioware, no Nuyen",
				"; clean; on Selected Bioware; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK"
			},
			{
				"career | bioware, transgenic",
				"Orthoskin (Genetech: Transgenics, Standard, ESS 0.25, cost 30000), bonus Bioware "
				+ "BallisticArmor, bonus Bioware ImpactArmor, bonus EssenceLoss Attribute MAG, bonus "
				+ "EssenceLoss Attribute RES, Nuyen 970000, entries 1; dirty; on Orthoskin (Rating 1)"
			},
			{
				"career | implant",
				"Bone Lacing (Aluminum) (Bodyware, Alphaware, ESS 0.8, cost 30000), weapon Aluminum Bone "
				+ "Lacing, bonus Cyberware ImpactArmor, bonus Cyberware DamageResistance, bonus "
				+ "EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES, Nuyen 970000, entries 1; "
				+ "dirty; on Bone Lacing (Aluminum)"
			},
			{
				"career | implant with parts, add more",
				"Cybereyes Basic System (Eyeware, Standard, ESS 0.2, cost 500), Cybereyes Basic System "
				+ "(Eyeware, Standard, ESS 0.2, cost 500) (2), Eye Recording Unit in Cybereyes Basic "
				+ "System (Eyeware, Standard, ESS 0.1, cost 2000), Eye Recording Unit in Cybereyes Basic "
				+ "System (Eyeware, Standard, ESS 0.1, cost 2000) (2), Image Link in Cybereyes Basic "
				+ "System (Eyeware, Standard, ESS 0.1, cost 500), Image Link in Cybereyes Basic System "
				+ "(Eyeware, Standard, ESS 0.1, cost 500) (2), bonus EssenceLoss Attribute MAG, bonus "
				+ "EssenceLoss Attribute RES, Nuyen 999000, entries 2; dirty; on Cybereyes Basic System "
				+ "(Rating 1)"
			},
			{ "career | implant, dialog cancelled", "; clean; on Selected Cyberware" },
			{
				"career | implant, discount",
				"Bone Lacing (Aluminum) (Bodyware, Standard, ESS 0.9, cost 15000), weapon Aluminum Bone "
				+ "Lacing, bonus Cyberware ImpactArmor, bonus Cyberware DamageResistance, bonus "
				+ "EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES, Nuyen 985000, entries 1; "
				+ "dirty; on Bone Lacing (Aluminum)"
			},
			{
				"career | implant, free",
				"Bone Lacing (Aluminum) (Bodyware, Standard, ESS 1, cost 15000), weapon Aluminum Bone "
				+ "Lacing, bonus Cyberware ImpactArmor, bonus Cyberware DamageResistance, bonus "
				+ "EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES; dirty; on Bone Lacing "
				+ "(Aluminum)"
			},
			{
				"career | implant, no Nuyen",
				"; clean; on Selected Cyberware; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen "
				+ "for this expense.] -> OK"
			},
			{
				"career | implant, no Nuyen, add more",
				"; clean; on Selected Cyberware; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen "
				+ "for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK"
			},
			{
				"career | plugin",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.16, cost 3000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.0, cost 2000), Nuyen 998000, "
				+ "entries 1; dirty; on Eye Laser Designator"
			},
			{
				"career | plugin, add more",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.16, cost 5000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.0, cost 2000), Eye Laser "
				+ "Designator in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.0, cost 2000) (2), "
				+ "Nuyen 996000, entries 2; dirty; on Eye Laser Designator"
			},
			{
				"career | plugin, bioware selected",
				"; clean; on Orthoskin (Rating 1); 'Select Cyberware' [OK] [You must first select a "
				+ "piece of Cyberware to add a plugin to.] -> OK"
			},
			{
				"career | plugin, built-in part, no Nuyen",
				"; clean; on Cybereyes Basic System (Rating 1); 'Not Enough Nuyen' [OK] [You do not have "
				+ "enough Nuyen for this expense.] -> OK"
			},
			{
				"career | plugin, full",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.16, cost 3000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.0, cost 2000), Nuyen 998000, "
				+ "entries 1; dirty; on Eye Laser Designator"
			},
			{
				"career | plugin, gear selected",
				"; clean; on Meta Link; 'Select Cyberware' [OK] [You must first select a piece of "
				+ "Cyberware to add a plugin to.] -> OK"
			},
			{
				"career | plugin, multiplies the cost",
				"Obvious Full Arm (Cyberlimb, Standard, ESS 1, cost 16500), Modular Cyberlimb in Obvious "
				+ "Full Arm (Cyberlimb Accessory, Standard, ESS 0, cost 0), entries 1; dirty; on Modular "
				+ "Cyberlimb"
			},
			{
				"career | plugin, no Nuyen, add more",
				"; clean; on Cybereyes Basic System (Rating 1); 'Not Enough Nuyen' [OK] [You do not "
				+ "have enough Nuyen for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have "
				+ "enough Nuyen for this expense.] -> OK"
			},
			{
				"career | plugin, nothing selected",
				"; clean; on Selected Cyberware; 'Select Cyberware' [OK] [You must first select a piece "
				+ "of Cyberware to add a plugin to.] -> OK"
			},
			{
				"career | plugin, overfull",
				"; clean; on Cybereyes Basic System (Rating 1); 'Capacity Reached' [OK] [This item has "
				+ "reached its Capacity limit.] -> OK"
			},
			{
				"career | plugin, overfull, holder takes capacity",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.16, cost 3000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.0, cost 2000), Nuyen 998000, "
				+ "entries 1; dirty; on Eye Laser Designator"
			},
			{
				"career | plugin, overfull, not enforced",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.16, cost 3000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.0, cost 2000), Nuyen 998000, "
				+ "entries 1; dirty; on Eye Laser Designator"
			},
			{
				"career | vehicle",
				"Retractable Climbing Claws in Mechanical Arm (Bodyware, Standard, ESS 0.2, cost 2200), "
				+ "vehicle weapon Retractable Climbing Claws mounted, Nuyen 997800, entries 1; dirty; on "
				+ "Mechanical Arm"
			},
			{
				"career | vehicle, add more",
				"Spur in Mechanical Arm (Cyberweapon, Standard, ESS 0.3, cost 1800), Spur in Mechanical "
				+ "Arm (Cyberweapon, Standard, ESS 0.3, cost 1800) (2), vehicle weapon Spur mounted, "
				+ "vehicle weapon Spur mounted (2), Nuyen 996400, entries 2; dirty; on Mechanical Arm"
			},
			{ "career | vehicle, dialog cancelled", "; clean; on Mechanical Arm" },
			{
				"career | vehicle, free",
				"Retractable Climbing Claws in Mechanical Arm (Bodyware, Standard, ESS 0.2, cost 0), "
				+ "vehicle weapon Retractable Climbing Claws mounted; dirty; on Mechanical Arm"
			},
			{
				"career | vehicle, mod without room",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'No Cyberware' [OK] [This "
				+ "Vehicle Mod does not allow Cyberware Plugins.] -> OK"
			},
			{
				"career | vehicle, no Nuyen",
				"; clean; on Mechanical Arm; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK"
			},
			{
				"career | vehicle, no Nuyen, add more",
				"; clean; on Mechanical Arm; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | vehicle, not a mod",
				"; clean; on Ford LEBD-1 (Medium); 'No Cyberware' [OK] [This Vehicle Mod does not allow "
				+ "Cyberware Plugins.] -> OK"
			},
			{
				"creation | bioware",
				"Orthoskin (Basic, Standard, ESS 0.25, cost 30000), bonus Bioware BallisticArmor, bonus "
				+ "Bioware ImpactArmor, bonus EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES; "
				+ "dirty; on Orthoskin (Rating 1)"
			},
			{
				"creation | bioware, choice cancelled, add more",
				"; clean; on Selected Bioware; 'Select a Number' [30000] [Cancel] [Select a Cost for "
				+ "Chemical Gland.] [OK] -> WM_CLOSE, 'Select a Value' [Cancel] [Enter a value for "
				+ "Chemical Gland.] [OK] -> WM_CLOSE"
			},
			{
				"creation | bioware, no Nuyen",
				"Orthoskin (Basic, Standard, ESS 0.25, cost 30000), bonus Bioware BallisticArmor, bonus "
				+ "Bioware ImpactArmor, bonus EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES; "
				+ "dirty; on Orthoskin (Rating 1)"
			},
			{
				"creation | bioware, transgenic",
				"Orthoskin (Genetech: Transgenics, Standard, ESS 0.25, cost 30000), bonus Bioware "
				+ "BallisticArmor, bonus Bioware ImpactArmor, bonus EssenceLoss Attribute MAG, bonus "
				+ "EssenceLoss Attribute RES; dirty; on Orthoskin (Rating 1)"
			},
			{
				"creation | implant",
				"Bone Lacing (Aluminum) (Bodyware, Alphaware, ESS 1.60, cost 30000), weapon Aluminum "
				+ "Bone Lacing, bonus Cyberware ImpactArmor, bonus Cyberware DamageResistance, bonus "
				+ "EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES; dirty; on Bone Lacing "
				+ "(Aluminum)"
			},
			{
				"creation | implant with parts, add more",
				"Cybereyes Basic System (Eyeware, Standard, ESS 0.40, cost 500), Cybereyes Basic System "
				+ "(Eyeware, Standard, ESS 0.40, cost 500) (2), Eye Recording Unit in Cybereyes Basic "
				+ "System (Eyeware, Standard, ESS 0.20, cost 2000), Eye Recording Unit in Cybereyes Basic "
				+ "System (Eyeware, Standard, ESS 0.20, cost 2000) (2), Image Link in Cybereyes Basic "
				+ "System (Eyeware, Standard, ESS 0.20, cost 500), Image Link in Cybereyes Basic System "
				+ "(Eyeware, Standard, ESS 0.20, cost 500) (2), bonus EssenceLoss Attribute MAG, bonus "
				+ "EssenceLoss Attribute RES; dirty; on Cybereyes Basic System (Rating 1)"
			},
			{ "creation | implant, dialog cancelled", "; clean; on Selected Cyberware" },
			{
				"creation | implant, discount",
				"Bone Lacing (Aluminum) (Bodyware, Standard, ESS 1.80, cost 15000), weapon Aluminum Bone "
				+ "Lacing, bonus Cyberware ImpactArmor, bonus Cyberware DamageResistance, bonus "
				+ "EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES; dirty; on Bone Lacing "
				+ "(Aluminum)"
			},
			{
				"creation | implant, free",
				"Bone Lacing (Aluminum) (Bodyware, Standard, ESS 2.0, cost 0), weapon Aluminum Bone "
				+ "Lacing, bonus Cyberware ImpactArmor, bonus Cyberware DamageResistance, bonus "
				+ "EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES; dirty; on Bone Lacing "
				+ "(Aluminum)"
			},
			{
				"creation | implant, no Nuyen",
				"Bone Lacing (Aluminum) (Bodyware, Standard, ESS 2.0, cost 15000), weapon Aluminum Bone "
				+ "Lacing, bonus Cyberware ImpactArmor, bonus Cyberware DamageResistance, bonus "
				+ "EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES; dirty; on Bone Lacing "
				+ "(Aluminum)"
			},
			{
				"creation | implant, no Nuyen, add more",
				"Bone Lacing (Aluminum) (Bodyware, Standard, ESS 2.0, cost 15000), Bone Lacing "
				+ "(Aluminum) (Bodyware, Standard, ESS 2.0, cost 15000) (2), weapon Aluminum Bone Lacing, "
				+ "weapon Aluminum Bone Lacing (2), bonus Cyberware ImpactArmor, bonus Cyberware "
				+ "ImpactArmor (2), bonus Cyberware DamageResistance, bonus Cyberware DamageResistance "
				+ "(2), bonus EssenceLoss Attribute MAG, bonus EssenceLoss Attribute RES; dirty; on Bone "
				+ "Lacing (Aluminum)"
			},
			{
				"creation | plugin",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.32, cost 2000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.00, cost 2000); dirty; on Eye "
				+ "Laser Designator"
			},
			{
				"creation | plugin, add more",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.32, cost 4000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.00, cost 2000), Eye Laser "
				+ "Designator in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.00, cost 2000) (2); "
				+ "dirty; on Eye Laser Designator"
			},
			{
				"creation | plugin, bioware selected",
				"; clean; on Orthoskin (Rating 1); 'Select Cyberware' [OK] [You must first select a "
				+ "piece of Cyberware to add a plugin to.] -> OK"
			},
			{
				"creation | plugin, built-in part, no Nuyen",
				"Image Link in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.16, cost 1000) (2); "
				+ "dirty; on Image Link"
			},
			{
				"creation | plugin, full",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.32, cost 2000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.00, cost 2000); dirty; on Eye "
				+ "Laser Designator"
			},
			{
				"creation | plugin, gear selected",
				"; clean; on Meta Link; 'Select Cyberware' [OK] [You must first select a piece of "
				+ "Cyberware to add a plugin to.] -> OK"
			},
			{
				"creation | plugin, multiplies the cost",
				"Modular Cyberlimb in Obvious Full Arm (Cyberlimb Accessory, Standard, ESS 0.0, cost 0); "
				+ "dirty; on Modular Cyberlimb"
			},
			{
				"creation | plugin, no Nuyen, add more",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.32, cost 4000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.00, cost 2000), Eye Laser "
				+ "Designator in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.00, cost 2000) (2); "
				+ "dirty; on Eye Laser Designator"
			},
			{
				"creation | plugin, nothing selected",
				"; clean; on Selected Cyberware; 'Select Cyberware' [OK] [You must first select a piece "
				+ "of Cyberware to add a plugin to.] -> OK"
			},
			{
				"creation | plugin, overfull",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.32, cost 2000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.00, cost 2000); dirty; on Eye "
				+ "Laser Designator"
			},
			{
				"creation | plugin, overfull, holder takes capacity",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.32, cost 2000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.00, cost 2000); dirty; on Eye "
				+ "Laser Designator"
			},
			{
				"creation | plugin, overfull, not enforced",
				"Cybereyes Basic System (Eyeware, Alphaware, ESS 0.32, cost 2000), Eye Laser Designator "
				+ "in Cybereyes Basic System (Eyeware, Alphaware, ESS 0.00, cost 2000); dirty; on Eye "
				+ "Laser Designator"
			},
			{
				"creation | vehicle",
				"Retractable Climbing Claws in Mechanical Arm (Bodyware, Standard, ESS 0.40, cost 2200), "
				+ "vehicle weapon Retractable Climbing Claws mounted; dirty; on Mechanical Arm"
			},
			{
				"creation | vehicle, add more",
				"Spur in Mechanical Arm (Cyberweapon, Standard, ESS 0.60, cost 1800), Spur in Mechanical "
				+ "Arm (Cyberweapon, Standard, ESS 0.60, cost 1800) (2), vehicle weapon Spur mounted, "
				+ "vehicle weapon Spur mounted (2); dirty; on Mechanical Arm"
			},
			{ "creation | vehicle, dialog cancelled", "; clean; on Mechanical Arm" },
			{
				"creation | vehicle, free",
				"Retractable Climbing Claws in Mechanical Arm (Bodyware, Standard, ESS 0.40, cost 0), "
				+ "vehicle weapon Retractable Climbing Claws mounted; dirty; on Mechanical Arm"
			},
			{
				"creation | vehicle, mod without room",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'No Cyberware' [OK] [This "
				+ "Vehicle Mod does not allow Cyberware Plugins.] -> OK"
			},
			{
				"creation | vehicle, no Nuyen",
				"Retractable Climbing Claws in Mechanical Arm (Bodyware, Standard, ESS 0.40, cost 2200), "
				+ "vehicle weapon Retractable Climbing Claws mounted; dirty; on Mechanical Arm"
			},
			{
				"creation | vehicle, no Nuyen, add more",
				"Spur in Mechanical Arm (Cyberweapon, Standard, ESS 0.60, cost 1800), Spur in Mechanical "
				+ "Arm (Cyberweapon, Standard, ESS 0.60, cost 1800) (2), vehicle weapon Spur mounted, "
				+ "vehicle weapon Spur mounted (2); dirty; on Mechanical Arm"
			},
			{
				"creation | vehicle, not a mod",
				"; clean; on Ford LEBD-1 (Medium); 'No Cyberware' [OK] [This Vehicle Mod does not allow "
				+ "Cyberware Plugins.] -> OK"
			},
		};

		private sealed class Case
		{
			internal string Handler = AddCyberware;
			internal string Category;
			internal string Item;
			internal string Grade;
			internal int Nuyen = 1000000;
			internal bool Free;
			internal bool Transgenic;
			internal int Discount;
			internal bool CancelsChoice;
			// What the item goes into, bought before for free.
			internal Action<Form, Character> Holder;
			// One per dialog: a further one is left open and reported.
			internal string[] Buttons = { "cmdOK_Click" };
		}

		private static readonly string[] AddTwo = { "cmdOKAdd_Click", "cmdOK_Click" };

		private static readonly Dictionary<string, Case> Cases = new Dictionary<string, Case>
		{
			{ "implant", new Case { Category = "Bodyware", Item = "Bone Lacing (Aluminum)", Grade = "Alphaware" } },
			{ "implant, no Nuyen", new Case { Category = "Bodyware", Item = "Bone Lacing (Aluminum)", Grade = "Standard", Nuyen = 0 } },
			{ "implant, no Nuyen, add more", new Case { Category = "Bodyware", Item = "Bone Lacing (Aluminum)", Grade = "Standard", Nuyen = 0,
				Buttons = AddTwo } },
			{ "implant, free", new Case { Category = "Bodyware", Item = "Bone Lacing (Aluminum)", Grade = "Standard", Nuyen = 0, Free = true } },
			{ "implant, discount", new Case { Category = "Bodyware", Item = "Bone Lacing (Aluminum)", Grade = "Standard", Discount = 10 } },
			{ "implant, dialog cancelled", new Case { Category = "Bodyware", Item = "Bone Lacing (Aluminum)", Buttons = AdditionProbe.CancelThenAccept } },
			{ "implant with parts, add more", new Case { Category = "Eyeware", Item = "Cybereyes Basic System", Grade = "Standard", Buttons = AddTwo } },
			{ "bioware", new Case { Handler = AddBioware, Category = "Basic", Item = "Orthoskin", Grade = "Standard" } },
			{ "bioware, no Nuyen", new Case { Handler = AddBioware, Category = "Basic", Item = "Orthoskin", Grade = "Standard", Nuyen = 0 } },
			{ "bioware, transgenic", new Case { Handler = AddBioware, Category = "Basic", Item = "Orthoskin", Grade = "Standard", Transgenic = true } },
			{ "bioware, choice cancelled, add more", new Case { Handler = AddBioware, Category = "Basic", Item = "Chemical Gland", Grade = "Standard",
				CancelsChoice = true, Buttons = new[] { "cmdOKAdd_Click" } } },
			{ "plugin", new Case { Handler = AddPlugin, Category = "Eyeware", Item = "Eye Laser Designator", Holder = Eyes } },
			{ "plugin, add more", new Case { Handler = AddPlugin, Category = "Eyeware", Item = "Eye Laser Designator", Holder = Eyes,
				Buttons = AddTwo } },
			{ "plugin, no Nuyen, add more", new Case { Handler = AddPlugin, Category = "Eyeware", Item = "Eye Laser Designator", Nuyen = 0,
				Holder = Eyes, Buttons = AddTwo } },
			{ "plugin, built-in part, no Nuyen", new Case { Handler = AddPlugin, Category = "Eyeware", Item = "Image Link", Nuyen = 0, Holder = Eyes } },
			{ "plugin, full", new Case { Handler = AddPlugin, Category = "Eyeware", Item = "Eye Laser Designator", Holder = Sized("0") } },
			{ "plugin, overfull", new Case { Handler = AddPlugin, Category = "Eyeware", Item = "Eye Laser Designator", Holder = Sized("-1") } },
			{ "plugin, overfull, holder takes capacity", new Case { Handler = AddPlugin, Category = "Eyeware", Item = "Eye Laser Designator",
				Holder = Sized("[-1]") } },
			{ "plugin, overfull, not enforced", new Case { Handler = AddPlugin, Category = "Eyeware", Item = "Eye Laser Designator",
				Holder = (form, character) =>
				{
					Sized("-1")(form, character);
					character.Options.EnforceCapacity = false;
				} } },
			{ "plugin, multiplies the cost", new Case { Handler = AddPlugin, Category = "Cyberlimb Accessory", Item = "Modular Cyberlimb",
				Holder = (form, character) => Implant(form, character, "Cyberlimb", "Obvious Full Arm", null) } },
			{ "plugin, nothing selected", new Case { Handler = AddPlugin, Holder = (form, character) =>
				FormHost.ControlField<TreeView>(form, "treCyberware").SelectedNode = FormHost.ControlField<TreeView>(form, "treCyberware").Nodes[0] } },
			{ "plugin, bioware selected", new Case { Handler = AddPlugin, Holder = (form, character) =>
				Buy(form, AddBioware, dialog => EquipmentForm.PickCyberware(dialog, "Basic", "Orthoskin", true)) } },
			{ "plugin, gear selected", new Case { Handler = AddPlugin, Holder = (form, character) =>
				{
					Implant(form, character, "Headware", "Commlink", null);
					Buy(form, "tsCyberwareAddGear_Click", dialog => FormHost.Confirm<frmSelectGear>(dialog,
						() => EquipmentForm.Pick(dialog, "lstGear", "Commlink", "Meta Link", 0, true)));
					KarmaUndoTests.Pick(form, "treCyberware", character.Cyberware.Last().Gear.Single().InternalId);
				} } },
			{ "vehicle", new Case { Handler = AddToVehicle, Category = "Bodyware", Item = "Retractable Climbing Claws", Holder = DroneArm } },
			{ "vehicle, free", new Case { Handler = AddToVehicle, Category = "Bodyware", Item = "Retractable Climbing Claws", Nuyen = 0, Free = true,
				Holder = DroneArm } },
			{ "vehicle, no Nuyen", new Case { Handler = AddToVehicle, Category = "Bodyware", Item = "Retractable Climbing Claws", Nuyen = 0,
				Holder = DroneArm } },
			{ "vehicle, add more", new Case { Handler = AddToVehicle, Category = "Cyberweapon", Item = "Spur", Holder = DroneArm, Buttons = AddTwo } },
			{ "vehicle, no Nuyen, add more", new Case { Handler = AddToVehicle, Category = "Cyberweapon", Item = "Spur", Nuyen = 0,
				Holder = DroneArm, Buttons = AddTwo } },
			{ "vehicle, dialog cancelled", new Case { Handler = AddToVehicle, Category = "Cyberweapon", Item = "Spur", Holder = DroneArm,
				Buttons = AdditionProbe.CancelThenAccept } },
			{ "vehicle, not a mod", new Case { Handler = AddToVehicle, Holder = Drone } },
			{ "vehicle, mod without room", new Case { Handler = AddToVehicle, Holder = (form, character) => SelectMod(form, character, "Weapon Mount") } },
		};

		// The dialogs of the purchases before the one that is looked at.
		private static Func<Form, bool> setUp;

		public static IEnumerable<object[]> Additions()
		{
			return from fixture in new[] { Creation, Career } from part in new[] { "implant", "bioware", "plugin", "vehicle" }
				select new object[] { fixture, part };
		}

		// In parts: one form per case takes too long for one test.
		[Theory]
		[MemberData(nameof(Additions))]
		public void AnAdditionInAForm(string fixture, string part)
		{
			Dictionary<string, string> actual = Cases.Where(pair => pair.Key.StartsWith(part))
				.ToDictionary(pair => AdditionProbe.Case(fixture, pair.Key), pair => Add(fixture, pair.Value));

			PinnedLines.AssertEqual("additions", AdditionProbe.Case(fixture, part), Pinned, actual);
		}

		// The forms ask before they show the dialog: here the domain refuses on its own.
		[Theory]
		[InlineData(true, AdditionRefusal.CapacityReached)]
		[InlineData(false, AdditionRefusal.None)]
		public void AnOverfullHolderTakesNoPlugin(bool created, AdditionRefusal refusal)
		{
			Character character = new Character { Created = created, Nuyen = 1000000 };
			character.Options.EnforceCapacity = true;
			Cyberware holder = new Cyberware(character) { Capacity = "-1" };

			EquipmentAddition<Cyberware> addition = AddCyberwareTo(character, "Eye Laser Designator", holder);

			Assert.Equal(refusal, addition.Refusal);
			Assert.Equal(refusal == AdditionRefusal.None ? 1 : 0, holder.Children.Count);
			Assert.Equal(created ? 0 : 1, holder.Children.Count(part => part == addition.Item));
			Assert.Empty(character.Cyberware);
		}

		// No built-in part in the data has a bonus, a user can write one.
		[Theory]
		[InlineData(0, AdditionRefusal.NotEnoughNuyen, 0)]
		[InlineData(1000, AdditionRefusal.None, 2)]
		public void ARefusedImplantLeavesNoBonusOfItsParts(int nuyen, AdditionRefusal refusal, int bonuses)
		{
			Func<string, string, string, string> entry = (name, category, more) => "<cyberware><name>" + name + "</name><category>" + category
				+ "</category><ess>0</ess><avail>0</avail><cost>1000</cost><source>SR4</source><page>1</page>"
				+ "<bonus><damageresistance>1</damageresistance></bonus>" + more + "</cyberware>";
			Character character = new Character { Created = true, Nuyen = nuyen };

			KitForm.With(entry("Probe Part", "Probe Parts", "<capacity>[*]</capacity>"), part =>
				KitForm.With(entry("Probe Holder", "Probe", "<capacity>5</capacity><subsystems><subsystem>Probe Parts</subsystem></subsystems>"), holder =>
					Assert.Equal(refusal, AddCyberwareTo(character, "Probe Holder", null).Refusal),
					"cyberware.xml", "/chummer/cyberwares"), "cyberware.xml", "/chummer/cyberwares");

			Assert.Equal(bonuses, character.Improvements.Count(bonus => bonus.ImproveType == Improvement.ImprovementType.DamageResistance));
			Assert.Equal(refusal == AdditionRefusal.None ? new[] { "Probe Part" } : new string[0],
				character.Cyberware.SelectMany(ware => ware.Children).Select(part => part.Name));
		}

		private static EquipmentAddition<Cyberware> AddCyberwareTo(Character character, string name, Cyberware holder)
		{
			EquipmentAdder adder = new EquipmentAdder(character, new EquipmentRemover(character, new ImprovementManager(character)));
			return adder.AddCyberware(name, Improvement.ImprovementSource.Cyberware, GlobalOptions.CyberwareGrades.GetGrade("Standard"),
				0, false, false, 0, holder);
		}

		private static string Add(string fixture, Case addition)
		{
			string added = null;
			int asked = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				TreeView tree = FormHost.ControlField<TreeView>(form, addition.Handler == AddToVehicle ? "treVehicles" : "treCyberware");
				// Selecting an item refreshes the form only on an open tab.
				KarmaTooltipTests.OpenTab(tree);
				addition.Holder?.Invoke(form, character);
				setUp = null;
				character.Nuyen = addition.Nuyen;
				try
				{
					added = AdditionProbe.Click(form, character, addition.Handler) + "; on " + tree.SelectedNode.Text;
				}
				catch (TargetInvocationException e)
				{
					added = e.InnerException.GetType().Name;
				}
			}, dialog => setUp != null ? setUp(dialog) || EquipmentForm.AcceptSide(dialog)
				: asked < addition.Buttons.Length
					&& EquipmentForm.PickCyberware(dialog, addition.Category, addition.Item, addition.Free, addition.Buttons[asked], () => Refine(dialog, addition))
					&& ++asked > 0
				|| !addition.CancelsChoice && KarmaUndoTests.EnterText(dialog),
			character =>
			{
				character.Options.EnforceCapacity = true;
				character.Options.AllowCustomTransgenics = true;
				character.Options.AllowCyberwareESSDiscounts = addition.Discount > 0;
			});
			return added + AdditionProbe.Told(result);
		}

		// A null grade stays as the form set it.
		private static void Refine(Form dialog, Case addition)
		{
			if (addition.Grade != null)
				EquipmentForm.SetGrade(dialog, addition.Grade);
			if (addition.Transgenic)
				FormHost.ControlField<CheckBox>(dialog, "chkTransgenic").Checked = true;
			FormHost.ControlField<NumericUpDown>(dialog, "nudESSDiscount").Value = addition.Discount;
		}

		private static void Buy(Form form, string handler, Func<Form, bool> pick)
		{
			setUp = pick;
			FormHost.Click(form, handler);
		}

		private static void Implant(Form form, Character character, string category, string item, string grade)
		{
			Buy(form, AddCyberware, dialog => EquipmentForm.PickCyberware(dialog, category, item, true, then: () =>
				EquipmentForm.SetGrade(dialog, grade ?? "Standard")));
			Assert.Equal(item, character.Cyberware.Last().Name);
		}

		private static void Eyes(Form form, Character character)
		{
			Implant(form, character, "Eyeware", "Cybereyes Basic System", "Alphaware");
		}

		private static Action<Form, Character> Sized(string capacity)
		{
			return (form, character) =>
			{
				Eyes(form, character);
				character.Cyberware.Last().Capacity = capacity;
			};
		}

		private static void Drone(Form form, Character character)
		{
			Buy(form, "cmdAddVehicle_Click", EquipmentForm.PickDrone);
			KarmaUndoTests.Pick(form, "treVehicles", character.Vehicles.Last().InternalId);
		}

		private static void DroneArm(Form form, Character character)
		{
			SelectMod(form, character, "Mechanical Arm");
		}

		private static void SelectMod(Form form, Character character, string name)
		{
			Drone(form, character);
			KarmaUndoTests.Pick(form, "treVehicles", character.Vehicles.Last().Mods.First(mod => mod.Name.StartsWith(name)).InternalId);
		}

		// The dialog starts with the grade of the last purchase: one in between shows who really sets it.
		private static void EyesBeforeAnotherGrade(Form form, Character character, string grade, string another)
		{
			Implant(form, character, "Eyeware", "Cybereyes Basic System", grade);
			string holder = character.Cyberware.Last().InternalId;
			Implant(form, character, "Bodyware", "Bone Lacing (Aluminum)", another);
			KarmaUndoTests.Pick(form, "treCyberware", holder);
		}

		// - the grade comes from the holder, for a vehicle it is always Standard
		// - a holder that grants capacity only takes what uses some up
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void TheDialogOffersOnlyWhatTheHolderTakes(string fixture)
		{
			List<string> offers = new List<string>();
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Action<string, string, string> look = (handler, category, item) => Buy(form, handler, dialog =>
					EquipmentForm.PickCyberware(dialog, category, item, false, "cmdCancel_Click", () => offers.Add(Offer(dialog))));

				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treCyberware"));
				EyesBeforeAnotherGrade(form, character, "Alphaware", "Betaware");
				look(AddPlugin, "Eyeware", "Eye Laser Designator");
				character.Cyberware.Single(ware => ware.Name == "Cybereyes Basic System").Capacity = "[4]";
				look(AddPlugin, "Eyeware", "Eye Laser Designator");

				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treVehicles"));
				DroneArm(form, character);
				look(AddToVehicle, "Bodyware", "Retractable Climbing Claws");
			}, dialog => setUp(dialog));

			Assert.Equal(new[]
			{
				"Alphaware, Maximum Capacity allowed: 4 | Eye Laser Designator",
				"Alphaware, no limit | Cybereyes Basic System, Eye Laser Designator",
				"Standard, no limit | Retractable Climbing Claws",
			}, offers);
		}

		// Of the items only those the test knows: two that grant capacity and two that use it up.
		private static string Offer(Form dialog)
		{
			IEnumerable<string> items = FormHost.ListItems(FormHost.ControlField<ListBox>(dialog, "lstCyberware")).Select(item => item.Value);
			string limit = FormHost.ControlField<Label>(dialog, "lblMaximumCapacity").Text;
			string capacity = limit == "" ? "no limit" : limit;
			return FormHost.ControlField<ComboBox>(dialog, "cboGrade").SelectedValue + ", " + capacity + " | " + string.Join(", ",
				new[] { "Bone Lacing (Aluminum)", "Cybereyes Basic System", "Eye Laser Designator", "Retractable Climbing Claws" }.Intersect(items));
		}

		// Essence and price in the dialog, one per item below. The character in creation has a Sensitive System.
		private static readonly Dictionary<string, string> Prices = new Dictionary<string, string>
		{
			{
				"career | BasicBiowareEssCost",
				"1 for 15,000, 0.18 for 30,000, 0.2 for 10,000, 0.1 for 20,000, 0 for 250,000"
			},
			{
				"career | BiowareEssCost",
				"1 for 15,000, 0.18 for 30,000, 0.14 for 10,000, 0.1 for 20,000, 0 for 250,000"
			},
			{
				"career | CyberwareEssCost",
				"0.7 for 15,000, 0.25 for 30,000, 0.2 for 10,000, 0.1 for 20,000, 0 for 250,000"
			},
			{
				"career | GenetechCostMultiplier",
				"1 for 15,000, 0.25 for 30,000, 0.2 for 10,000, 0.1 for 14,000, 0 for 175,000"
			},
			{
				"career | TransgenicsBiowareCost",
				"1 for 15,000, 0.25 for 30,000, 0.2 for 10,000, 0.1 for 14,000, 0 for 250,000"
			},
			{ "career | none", "1 for 15,000, 0.25 for 30,000, 0.2 for 10,000, 0.1 for 20,000, 0 for 250,000" },
			{
				"creation | BasicBiowareEssCost",
				"2 for 15,000, 0.18 for 30,000, 0.2 for 10,000, 0.1 for 20,000, 0 for 250,000"
			},
			{
				"creation | BiowareEssCost",
				"2 for 15,000, 0.18 for 30,000, 0.14 for 10,000, 0.1 for 20,000, 0 for 250,000"
			},
			{
				"creation | CyberwareEssCost",
				"1.4 for 15,000, 0.25 for 30,000, 0.2 for 10,000, 0.1 for 20,000, 0 for 250,000"
			},
			{
				"creation | GenetechCostMultiplier",
				"2 for 15,000, 0.25 for 30,000, 0.2 for 10,000, 0.1 for 14,000, 0 for 175,000"
			},
			{
				"creation | TransgenicsBiowareCost",
				"2 for 15,000, 0.25 for 30,000, 0.2 for 10,000, 0.1 for 14,000, 0 for 250,000"
			},
			{
				"creation | none",
				"2 for 15,000, 0.25 for 30,000, 0.2 for 10,000, 0.1 for 20,000, 0 for 250,000"
			},
		};

		// - each bonus twice and once switched off: 80 and 90 percent add up to 70
		// - the other source must not change
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void TheDialogShowsTheReducedPrice(string fixture)
		{
			Dictionary<string, string> shown = new Dictionary<string, string>();
			string[][] items =
			{
				new[] { AddCyberware, "Bodyware", "Bone Lacing (Aluminum)" },
				new[] { AddBioware, "Basic", "Orthoskin" },
				new[] { AddBioware, "Cultured", "Cerebral Booster" },
				new[] { AddBioware, "Genetech: Transgenics", "Immunization, Basic Immunity" },
				new[] { AddBioware, "Genetech: Genetic Restoration", "Age Rejuvenation, Life-span Expansion" },
			};
			string[] item = null;
			string price = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				foreach (Improvement.ImprovementType? type in new Improvement.ImprovementType?[] { null, Improvement.ImprovementType.CyberwareEssCost,
					Improvement.ImprovementType.BiowareEssCost, Improvement.ImprovementType.BasicBiowareEssCost,
					Improvement.ImprovementType.GenetechCostMultiplier, Improvement.ImprovementType.TransgenicsBiowareCost })
				{
					Improvement[] bonuses = type == null ? new Improvement[0] : new[] { 80, 90, 50 }.Select(value =>
						new Improvement { ImproveType = type.Value, Value = value, Enabled = value != 50 }).ToArray();
					character.Improvements.AddRange(bonuses);
					List<string> prices = new List<string>();
					foreach (string[] next in items)
					{
						item = next;
						FormHost.Click(form, item[0]);
						prices.Add(price);
					}
					shown.Add(AdditionProbe.Case(fixture, type?.ToString() ?? "none"), string.Join(", ", prices));
					character.Improvements.RemoveAll(bonuses.Contains);
				}
			}, dialog => EquipmentForm.PickCyberware(dialog, item[1], item[2], false, "cmdCancel_Click", () =>
			{
				EquipmentForm.SetGrade(dialog, "Standard");
				price = FormHost.ControlField<Label>(dialog, "lblEssence").Text + " for " + FormHost.ControlField<Label>(dialog, "lblCost").Text.TrimEnd('\u00A5');
			}), character =>
			{
				if (!character.Options.Books.Contains("AU"))
					character.Options.Books.Add("AU");
			});

			PinnedLines.AssertEqual("prices", AdditionProbe.Case(fixture), Prices, shown);
		}

		// - own cost and total cost must agree without parts
		// - bonuses that add up to nothing leave the full price
		[Theory]
		[InlineData("Genetech: Transgenics", 80, 90, 7000)]
		[InlineData("Genetech: Genetic Restoration", 80, 90, 8000)]
		[InlineData("Basic", 80, 90, 10000)]
		[InlineData("Genetech: Transgenics", 50, 50, 10000)]
		public void TheBonusesLowerThePriceOfGenetech(string category, int genetech, int transgenics, int cost)
		{
			Character character = new Character();
			character.Improvements.Add(new Improvement { ImproveType = Improvement.ImprovementType.GenetechCostMultiplier, Value = genetech, Enabled = true });
			character.Improvements.Add(new Improvement { ImproveType = Improvement.ImprovementType.TransgenicsBiowareCost, Value = transgenics, Enabled = true });
			Func<Improvement.ImprovementSource, Cyberware> implant = source =>
				new Cyberware(character) { Category = category, Cost = "10000", SourceType = source };

			Cyberware bioware = implant(Improvement.ImprovementSource.Bioware);
			Assert.Equal(new[] { cost, cost }, new[] { bioware.OwnCost, bioware.TotalCost });
			bioware.Suite = true;
			Assert.Equal(new[] { cost * 9 / 10, cost * 9 / 10 }, new[] { bioware.OwnCost, bioware.TotalCost });
			Cyberware cyberware = implant(Improvement.ImprovementSource.Cyberware);
			Assert.Equal(new[] { 10000, 10000 }, new[] { cyberware.OwnCost, cyberware.TotalCost });
		}

		// In French only this grade has another name than in English.
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void APluginKeepsTheGradeInAnotherLanguage(string fixture)
		{
			Assert.Equal(new[] { "Standard (Second-Hand)" }, TranslatedLoad.InLanguage<FrenchForm>("fr", worker => worker.GradeOfAPlugin(fixture)));
		}

		public sealed class FrenchForm : LanguageWorker
		{
			public string[] GradeOfAPlugin(string fixture)
			{
				string[] grade = null;
				FormHost.Shared.OpenChecked(fixture, (form, character) =>
				{
					KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treCyberware"));
					EyesBeforeAnotherGrade(form, character, "Standard (Second-Hand)", "Standard");
					Buy(form, AddPlugin, dialog => EquipmentForm.PickCyberware(dialog, "Eyeware", "Eye Laser Designator", true));
					grade = character.Cyberware.SelectMany(ware => ware.Children)
						.Where(part => part.Name == "Eye Laser Designator").Select(part => part.Grade.Name).ToArray();
				}, dialog => setUp(dialog));
				return grade;
			}
		}
	}
}
