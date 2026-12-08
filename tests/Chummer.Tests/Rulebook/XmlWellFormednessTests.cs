using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	// - a malformed file crashes the app: XmlManager.Load throws XmlException unfiltered
	// - per-file cases keep one bad file from hiding the rest
	public class XmlWellFormednessTests
	{
		[Theory]
		[MemberData(nameof(DataPaths.RuleXmlFiles), MemberType = typeof(DataPaths))]
		public void RuleXmlIsWellFormed(RepoFile file)
		{
			AssertWellFormed(file.FullPath);
		}

		[Theory]
		[MemberData(nameof(DataPaths.LangXmlFiles), MemberType = typeof(DataPaths))]
		public void LangXmlIsWellFormed(RepoFile file)
		{
			AssertWellFormed(file.FullPath);
		}

		[Theory]
		[MemberData(nameof(DataPaths.SheetXslFiles), MemberType = typeof(DataPaths))]
		public void SheetXslIsWellFormed(RepoFile file)
		{
			AssertWellFormed(file.FullPath);
		}

		private static void AssertWellFormed(string path)
		{
			using (XmlReader reader = XmlReader.Create(path))
			{
				while (reader.Read())
				{
				}
			}
		}
	}
}
