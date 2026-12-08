using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Schema;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	// - the application itself never validates: no XmlSchemaSet, no ValidationType anywhere
	// - per-pair cases keep one bad pair from hiding the rest
	// - proves the data matches the schema, not that the schema still rejects garbage
	public class XsdSchemaValidationTests
	{
		// Fits today's worst case (qualities.xml at 15) without an unbounded message.
		private const int MaxErrorsInMessage = 20;

		[Theory]
		[MemberData(nameof(DataPaths.TopLevelRuleXmlWithSchemaFiles), MemberType = typeof(DataPaths))]
		[MemberData(nameof(CustomContent.PackXmlWithSchemaFiles), MemberType = typeof(CustomContent))]
		public void RuleXmlMatchesItsSchema(RepoFile xmlFile, RepoFile xsdFile)
		{
			List<string> errors = new List<string>();

			XmlReaderSettings settings = new XmlReaderSettings
			{
				ValidationType = ValidationType.Schema
			};
			settings.Schemas.Add(null, xsdFile.FullPath);
			settings.ValidationEventHandler += (sender, e) => errors.Add(e.Severity + ": " + e.Message);

			using (XmlReader reader = XmlReader.Create(xmlFile.FullPath, settings))
			{
				while (reader.Read())
				{
				}
			}

			if (errors.Count > 0)
			{
				StringBuilder message = new StringBuilder();
				message.Append(xmlFile.RelativePath).Append(" does not validate against ").Append(xsdFile.RelativePath)
					.Append(" (").Append(errors.Count).Append(" error(s)):");
				foreach (string error in errors.Take(MaxErrorsInMessage))
				{
					message.Append("\n  ").Append(error);
				}
				if (errors.Count > MaxErrorsInMessage)
				{
					message.Append("\n  ... and ").Append(errors.Count - MaxErrorsInMessage).Append(" more");
				}
				Assert.Fail(message.ToString());
			}
		}
	}
}
