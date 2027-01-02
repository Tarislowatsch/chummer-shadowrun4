using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Rulebook
{
	// - small spell files for the detection tests
	public static class SpellSamples
	{
		public static string Spell(string fields, string name = "Bolt")
		{
			return "<spell><name>" + name + "</name>" + fields + "</spell>";
		}

		public static XmlDocument FileOf(params string[] spells)
		{
			return Xml.Parse("<chummer><spells>" + string.Concat(spells) + "</spells></chummer>");
		}
	}
}
