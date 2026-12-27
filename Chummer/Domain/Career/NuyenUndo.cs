using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// Takes back what a character bought with nuyen in career mode.
	/// </summary>
	public sealed class NuyenUndo
	{
		private readonly Character _objCharacter;
		private readonly EquipmentRemover _objRemover;
		private readonly CommonFunctions _objFunctions;

		public NuyenUndo(Character objCharacter, ImprovementManager objImprovementManager)
		{
			_objCharacter = objCharacter;
			// What was bought on its own can go on its own, even if the Delete button refuses it.
			_objRemover = new EquipmentRemover(objCharacter, objImprovementManager, false);
			_objFunctions = new CommonFunctions(objCharacter);
		}

		/// <summary>
		/// Reverse the purchase, refund its nuyen and remove the log entry. An item that is gone is refunded all the same.
		/// </summary>
		public NuyenUndoResult TakeBack(ExpenseLogEntry objEntry)
		{
			NuyenUndoResult objResult = Reverse(objEntry.Undo);
			_objCharacter.Nuyen -= objEntry.Amount;
			_objCharacter.ExpenseEntries.Remove(objEntry);
			return objResult;
		}

		private NuyenUndoResult Reverse(ExpenseUndo objUndo)
		{
			string strId = objUndo.ObjectId;
			Gear objStack = FindStack(objUndo);
			if (objStack != null)
			{
				objStack.Quantity -= objUndo.Qty;
				if (objStack.Quantity > 0)
					return new NuyenUndoResult(new string[0], null, objStack);
			}

			switch (objUndo.NuyenType)
			{
				case NuyenExpenseType.AddCyberware:
				case NuyenExpenseType.AddCyberwareGear:
					return Removed(new[] { strId }, _objRemover.RemoveCyberware(strId));
				case NuyenExpenseType.AddCyberwareSuite:
					string[] strPieces = strId.Split(',');
					return Removed(strPieces, strPieces.Select(_objRemover.RemoveCyberware).ToArray());
				case NuyenExpenseType.AddArmor:
				case NuyenExpenseType.AddArmorMod:
				case NuyenExpenseType.AddArmorGear:
					return Removed(new[] { strId }, _objRemover.RemoveArmor(strId));
				case NuyenExpenseType.AddWeapon:
				case NuyenExpenseType.AddWeaponAccessory:
				case NuyenExpenseType.AddWeaponMod:
					return Removed(new[] { strId }, _objRemover.RemoveWeapon(strId));
				case NuyenExpenseType.AddWeaponGear:
					// Booked alike for the Weapons of the character and those of Vehicles.
					return Removed(new[] { strId }, _objRemover.RemoveWeapon(strId), _objRemover.RemoveVehicle(strId));
				case NuyenExpenseType.AddGear:
					return Removed(new[] { strId }, _objRemover.RemoveGear(strId));
				case NuyenExpenseType.AddVehicle:
				case NuyenExpenseType.AddVehicleMod:
				case NuyenExpenseType.AddVehicleGear:
				case NuyenExpenseType.AddVehicleWeapon:
				case NuyenExpenseType.AddVehicleWeaponAccessory:
				case NuyenExpenseType.AddVehicleWeaponMod:
				case NuyenExpenseType.AddVehicleModCyberware:
					return Removed(new[] { strId }, _objRemover.RemoveVehicle(strId));
				case NuyenExpenseType.IncreaseLifestyle:
					Lifestyle objLifestyle = _objCharacter.Lifestyles.Find(objFind => objFind.Name == strId);
					if (objLifestyle != null)
						objLifestyle.Months--;
					break;
			}
			return new NuyenUndoResult(new string[0]);
		}

		/// <summary>
		/// The Gear of which the undo takes back a quantity. Null if it takes back the whole item.
		/// </summary>
		private Gear FindStack(ExpenseUndo objUndo)
		{
			switch (objUndo.NuyenType)
			{
				case NuyenExpenseType.AddGear:
					return _objFunctions.FindGear(objUndo.ObjectId, _objCharacter.Gear);
				case NuyenExpenseType.AddArmorGear:
					Armor objArmor;
					Gear objGear = _objFunctions.FindArmorGear(objUndo.ObjectId, _objCharacter.Armor, out objArmor);
					return objArmor == null ? null : objGear;
				case NuyenExpenseType.AddVehicleGear:
					Vehicle objVehicle;
					return _objFunctions.FindVehicleGear(objUndo.ObjectId, _objCharacter.Vehicles, out objVehicle);
				default:
					return null;
			}
		}

		private static NuyenUndoResult Removed(string[] strIds, params EquipmentRemoval[] lstRemovals)
		{
			return new NuyenUndoResult(lstRemovals.SelectMany(objRemoval => objRemoval.WeaponIds).Concat(strIds).ToList(),
				lstRemovals.Select(objRemoval => objRemoval.ChangedSensor).FirstOrDefault(objSensor => objSensor != null));
		}
	}

	/// <summary>
	/// What an undo changed, for the caller to show.
	/// </summary>
	public sealed class NuyenUndoResult
	{
		internal NuyenUndoResult(IReadOnlyList<string> lstRemovedIds, Gear objChangedSensor = null, Gear objReducedStack = null)
		{
			RemovedIds = lstRemovedIds;
			ChangedSensor = objChangedSensor;
			ReducedStack = objReducedStack;
		}

		/// <summary>
		/// InternalIds of the item and the Weapons it brought, whether or not they were still there.
		/// </summary>
		public IReadOnlyList<string> RemovedIds { get; }

		/// <summary>
		/// Sensor of the Vehicle that lost a step with the item, null if there is none.
		/// </summary>
		public Gear ChangedSensor { get; }

		/// <summary>
		/// Gear that lost some of its quantity but stays, null if there is none.
		/// </summary>
		public Gear ReducedStack { get; }
	}
}
