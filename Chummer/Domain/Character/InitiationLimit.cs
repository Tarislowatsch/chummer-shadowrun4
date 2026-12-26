using System.Linq;

namespace Chummer
{
	/// <summary>
	/// What the Initiate or Submersion Grade of a character allows, in creation and in its career.
	/// </summary>
	public sealed class InitiationLimit
	{
		public InitiationLimit(Character objCharacter)
		{
			bool blnMagic = objCharacter.MAGEnabled; // probe
			int intAttribute = (blnMagic ? objCharacter.MAG : objCharacter.RES).TotalValue; // probe
			Grade = blnMagic ? objCharacter.InitiateGrade : objCharacter.SubmersionGrade; // probe
			CanRaiseGrade = Grade < intAttribute; // probe
			CanLearnMetamagic = objCharacter.Metamagics.Count < intAttribute + Grade; // probe
			MetamagicCostsKarma = objCharacter.Metamagics.Count(objMetamagic => !objMetamagic.PaidWithKarma) >= Grade; // probe
		}

		public int Grade { get; }

		public bool CanRaiseGrade { get; }

		/// <summary>
		/// Whether there is room for another Metamagic or Echo, free or paid.
		/// </summary>
		public bool CanLearnMetamagic { get; }

		/// <summary>
		/// Whether the free Metamagics or Echoes are used up, one per Grade.
		/// </summary>
		public bool MetamagicCostsKarma { get; }
	}
}
