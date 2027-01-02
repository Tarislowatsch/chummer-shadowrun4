using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The Metatype or Critter a character is to become, with everything the user decides about it.
	/// </summary>
	public sealed class MetatypeChoice
	{
		/// <param name="strFileName">metatypes.xml or critters.xml.</param>
		/// <param name="strName">English name of the Metatype.</param>
		public MetatypeChoice(string strFileName, string strName)
		{
			IsCritter = strFileName == "critters.xml";
			Entry = CatalogLookup.Find(strFileName, "metatypes/metatype", strName);
		}

		/// <summary>
		/// The entry of the Metatype in the data.
		/// </summary>
		public XmlNode Entry { get; }

		/// <summary>
		/// Whether the Metatype is a Critter: its Attributes are given, not bought.
		/// </summary>
		public bool IsCritter { get; }

		/// <summary>
		/// English name of the Metavariant, empty for none.
		/// </summary>
		public string Metavariant { get; set; } = "";

		/// <summary>
		/// Force of the Critter, 0 for one without Force.
		/// </summary>
		public int Force { get; set; }

		/// <summary>
		/// Whether the Spirit is a Blood Spirit.
		/// </summary>
		public bool BloodSpirit { get; set; }

		/// <summary>
		/// Possession or Inhabitation for a Spirit that does not materialize, empty for one that does.
		/// </summary>
		public string PossessionPower { get; set; } = "";
	}
}
