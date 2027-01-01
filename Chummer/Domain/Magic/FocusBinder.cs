using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// Binds Foci to the character and combines them into Stacked Foci.
	/// </summary>
	public sealed class FocusBinder
	{
		private const int StackedForceLimit = 6;

		private readonly Character _objCharacter;
		private readonly EquipmentBonuses _objBonuses;
		private readonly CommonFunctions _objFunctions;

		public FocusBinder(Character objCharacter, EquipmentBonuses objBonuses)
		{
			_objCharacter = objCharacter;
			_objBonuses = objBonuses;
			_objFunctions = new CommonFunctions(objCharacter);
		}

		/// <summary>
		/// The Foci that can go into a stack.
		/// </summary>
		public List<Gear> FreeFoci
		{
			get
			{
				return _objCharacter.Gear.Where(objGear => objGear.IsFocus && !objGear.Bonded).ToList();
			}
		}

		/// <summary>
		/// Bind a Focus or Stacked Focus and give its bonuses while it is in use.
		/// </summary>
		/// <param name="strId">InternalId of the Focus's Gear or of the Stacked Focus.</param>
		/// <param name="strName">Name to list the bond under.</param>
		public void Bind(string strId, string strName)
		{
			Gear objFocus = _objFunctions.FindGear(strId, _objCharacter.Gear);
			if (objFocus != null)
			{
				_objCharacter.Foci.Add(new Focus { Name = strName, Rating = objFocus.Rating, GearId = strId });
				objFocus.Bonded = true;
				_objBonuses.Renew(objFocus, objFocus.Bonus);
				return;
			}

			StackedFocus objStack = _objCharacter.StackedFoci.Single(objCharacterStack => objCharacterStack.InternalId == strId);
			objStack.Bonded = true;
			_objBonuses.Renew(objStack);
		}

		/// <summary>
		/// Whether the rules allow a stack of this combined Force.
		/// </summary>
		public bool CanStack(IEnumerable<Gear> lstFoci)
		{
			return _objCharacter.Options.AllowHigherStackedFoci || lstFoci.Sum(objFocus => objFocus.Rating) <= StackedForceLimit;
		}

		/// <summary>
		/// Replace the Foci with a Stacked Focus that is not bound yet.
		/// </summary>
		/// <returns>The Gear that stands for the stack.</returns>
		public Gear Stack(List<Gear> lstFoci)
		{
			StackedFocus objStack = new StackedFocus(_objCharacter) { Gear = lstFoci };
			Gear objStackItem = new Gear(_objCharacter)
			{
				Category = "Stacked Focus",
				Name = "Stacked Focus: " + objStack.Name,
				MinRating = 0,
				MaxRating = 0,
				Source = "SM",
				Page = "84",
				Cost = lstFoci.Sum(objFocus => objFocus.TotalCost).ToString(),
				Avail = "0",
			};
			objStack.GearId = objStackItem.InternalId;

			// Foci in a stack count as taken: only the stack itself can be bound.
			foreach (Gear objFocus in lstFoci)
			{
				objFocus.Bonded = true;
				_objCharacter.Gear.Remove(objFocus);
			}
			_objCharacter.StackedFoci.Add(objStack);
			_objCharacter.Gear.Add(objStackItem);
			return objStackItem;
		}
	}
}
