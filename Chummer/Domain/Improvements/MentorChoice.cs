using System.Xml;

namespace Chummer
{
	/// <summary>
	/// A selected mentor spirit or paragon. A bonus is null if there is none.
	/// </summary>
	public class MentorChoice
	{
		public string Name { get; set; }

		public XmlNode Bonus { get; set; }

		public string Choice1 { get; set; }

		public XmlNode Choice1Bonus { get; set; }

		public string Choice2 { get; set; }

		public XmlNode Choice2Bonus { get; set; }
	}
}
