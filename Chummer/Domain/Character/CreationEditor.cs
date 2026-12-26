using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// Changes a character in creation as its user may: the rules decide, and all dependent values follow.
	/// </summary>
	public sealed class CreationEditor
	{
		private readonly Character _objCharacter;

		public CreationEditor(Character objCharacter)
		{
			_objCharacter = objCharacter;
		}

		/// <summary>
		/// Give an Attribute the wanted value, or the nearest one the rules allow.
		/// </summary>
		/// <returns>Every limit the change met, each one once.</returns>
		public IReadOnlyList<CreationLimit> ChangeAttribute(string strAttribute, int intWanted)
		{
			Attribute objAttribute = _objCharacter.GetAttribute(strAttribute);
			// Lowering stays possible: an Attribute that is switched off goes back to its minimum.
			if (intWanted > objAttribute.Value && IsLocked(strAttribute))
				return new[] { CreationLimit.AttributeLocked };

			int intValue = objAttribute.WithinBounds(intWanted);
			List<CreationLimit> lstLimits = new List<CreationLimit>
			{
				intValue == intWanted ? CreationLimit.None : CreationLimit.AttributeBounds,
				new CreationLimits(_objCharacter).AssignAttribute(strAttribute, intValue),
			};
			DependentValues objDependentValues = new DependentValues(_objCharacter);
			objDependentValues.Update();
			return lstLimits.Concat(objDependentValues.MetLimits)
				.Where(enmLimit => enmLimit != CreationLimit.None).Distinct().ToList();
		}

		private bool IsLocked(string strAttribute)
		{
			return _objCharacter.IsAttributeLocked(strAttribute)
				|| strAttribute == "MAG" && !_objCharacter.MAGEnabled
				|| strAttribute == "RES" && !_objCharacter.RESEnabled;
		}
	}
}
