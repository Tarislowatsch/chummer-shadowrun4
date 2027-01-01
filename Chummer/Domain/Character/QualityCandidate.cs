using System.Collections.Generic;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// A Quality the user picked. Its bonus counts already, but the character does not have it yet.
	/// </summary>
	public sealed class QualityCandidate
	{
		internal QualityCandidate(Quality objQuality, XmlNode objXmlQuality, List<Weapon> lstWeapons)
		{
			Quality = objQuality;
			Entry = objXmlQuality;
			Weapons = lstWeapons;
		}

		public Quality Quality { get; }

		/// <summary>
		/// Its entry in qualities.xml.
		/// </summary>
		internal XmlNode Entry { get; }

		/// <summary>
		/// The Weapons it brings along.
		/// </summary>
		internal List<Weapon> Weapons { get; }
	}
}
