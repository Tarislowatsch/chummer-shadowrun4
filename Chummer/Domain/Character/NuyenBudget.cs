using System;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// The Nuyen a character in creation has and how much its equipment leaves.
	/// </summary>
	public sealed class NuyenBudget
	{
		public NuyenBudget(Character objCharacter)
		{
			int intPerPoint = objCharacter.BuildMethod == CharacterBuildMethod.BP ? objCharacter.Options.NuyenPerBP : objCharacter.Options.KarmaNuyenPer;
			Total = Convert.ToInt32(objCharacter.NuyenBP) * intPerPoint
				+ new ImprovementManager(objCharacter).ValueOf(Improvement.ImprovementType.Nuyen);

			// long: a few of the dearest vehicles cost more than an int holds
			Remaining = Total
				- objCharacter.Cyberware.Sum(objCyberware => (long)objCyberware.TotalCost)
				- objCharacter.Armor.Sum(objArmor => (long)objArmor.TotalCost)
				- objCharacter.Weapons.Sum(objWeapon => (long)objWeapon.TotalCost)
				- objCharacter.Gear.Sum(objGear => (long)objGear.TotalCost)
				- objCharacter.Lifestyles.Sum(objLifestyle => (long)objLifestyle.TotalCost)
				- objCharacter.Vehicles.Sum(objVehicle => (long)objVehicle.TotalCost);
		}

		public int Total { get; }

		/// <summary>
		/// Negative when the equipment costs more than the character has.
		/// </summary>
		public long Remaining { get; }
	}
}
