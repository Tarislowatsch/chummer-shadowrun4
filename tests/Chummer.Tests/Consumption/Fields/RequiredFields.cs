using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Chummer.Tests.Domain;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	// - a field a Create dereferences unguarded is a crash on the click that adds its entry
	public static class RequiredFields
	{
		// - per entity type, the elements its Create dereferences unguarded
		// - the empty catch is the only optionality marker the code has
		// - hand-derived, not parsed from C#: telling real guards from guard-shaped reads takes judgement
		private static readonly Lazy<IReadOnlyList<RequiredFieldRule>> DeclaredRules =
			new Lazy<IReadOnlyList<RequiredFieldRule>>(() => new[]
		{
			Rule("Quality",
				"name", "bp", "category", "source", "page"),
			Rule("Spell",
				"name", "descriptor", "category", "type", "range", "damage", "duration", "dv",
				"source", "page"),
			Rule("Metamagic",
				"name", "source", "page"),
			Rule("Echo",
				"name", "source", "page"),
			// <maxrating> may be present but empty: Create tests it for ""
			Rule("TechProgram",
				"name", "category", "source", "page", "capacity", "skill", "maxrating"),
			// same empty-but-present <maxrating> as above
			Rule("TechProgramOption",
				"name", "source", "page", "maxrating"),
			Rule("MartialArt",
				"name", "source", "page"),
			Rule("MartialArtAdvantage",
				"name"),
			Rule("MartialArtManeuver",
				"name", "source", "page"),
			Rule("CritterPower",
				"name", "category", "type", "action", "range", "duration", "source", "page"),
			Rule("ArmorMod",
				"name", "category", "armorcapacity", "b", "i", "maxrating", "avail", "cost",
				"source", "page"),
			// <cost> is read unguarded to test it for a variable price
			Rule("Armor",
				"name", "category", "b", "i", "armorcapacity", "avail", "cost", "source", "page"),
			// <cost> is read unguarded as well
			Rule("Cyberware",
				"name", "category", "ess", "capacity", "avail", "cost", "source", "page"),
			Rule("Bioware",
				"name", "category", "ess", "capacity", "avail", "cost", "source", "page"),
			Rule("Weapon",
				"name", "category", "type", "reach", "damage", "ap", "mode", "ammo", "rc",
				"avail", "cost", "source", "page"),
			Rule("WeaponAccessory",
				"name", "avail", "cost", "source", "page"),
			Rule("WeaponMod",
				"name", "slots", "avail", "cost", "source", "page"),
			Rule("Lifestyle",
				"name", "cost", "dice", "multiplier", "source", "page"),
			Rule("Gear",
				"name", "category", "avail", "rating", "source", "page"),
			// - the Gear fields plus <response>/<signal>
			// - the base class reads those two in a try, this override reads them unguarded
			Rule("Commlink",
				"name", "category", "avail", "rating", "source", "page", "response", "signal"),
			// - likewise with <firewall>/<system> as the unguarded pair
			Rule("OperatingSystem",
				"name", "category", "avail", "rating", "source", "page", "firewall", "system"),
			Rule("VehicleMod",
				"name", "category", "slots", "avail", "source", "page"),
			Rule("Vehicle",
				"name", "category", "handling", "accel", "speed", "pilot", "body", "armor",
				"sensor", "avail", "cost", "source", "page"),

			// - nested reference nodes a Create walks, held to the fields it reads off them
			// - Gear.CreateChildren resolves a child by name AND category, then recurses
			// - descendant axis: one anchored depth would leave deeper <usegear> nodes unchecked
			Reference("Gear child <usegear> reference", "gear.xml",
				"/chummer/gears/gear//gears/usegear",
				"name", "category"),
			// - Gear.Create reads a second child shape in place rather than resolving it
			Reference("Gear child <gear> reference", "gear.xml",
				"/chummer/gears/gear/gears/gear",
				"name", "category"),
			// Vehicle.Create
			Reference("Vehicle built-in weapon reference", "vehicles.xml",
				"/chummer/vehicles/vehicle/weapons/weapon",
				"name"),
			// - Vehicle.Create guards the wrapper but not the <name> inside
			// - no vehicle uses either today, so both rules match nothing
			// - declared anyway: the first entry to reach the live path must not arrive unchecked
			Reference("Vehicle built-in weapon accessory reference", "vehicles.xml",
				"/chummer/vehicles/vehicle/weapons/weapon/accessories/accessory",
				"name"),
			Reference("Vehicle built-in weapon mod reference", "vehicles.xml",
				"/chummer/vehicles/vehicle/weapons/weapon/mods/mod",
				"name"),

			// - Weapon.Create reads <mount> only while a weapon builds the accessory in
			// - required of a referenced accessory and of no other
			// - the node-set comparison is true when any weapon's reference matches the <name>
			Reference("WeaponAccessory built into a weapon", "weapons.xml",
				"/chummer/accessories/accessory[name = /chummer/weapons/weapon/accessories/accessory]",
				"mount"),
		});

		private static RequiredFieldRule Rule(string entity, params string[] requiredFields)
		{
			EntityType type = EntityTypes.Named(entity);
			return new RequiredFieldRule(type.Name, type.FileName, type.ItemXPath, requiredFields);
		}

		// - a node a Create walks, not an entity type: it has no Create of its own
		private static RequiredFieldRule Reference(string name, string fileName, string itemXPath,
			params string[] requiredFields)
		{
			EnsureNotAnEntityType(name);
			return new RequiredFieldRule(name, fileName, itemXPath, requiredFields);
		}

		// - a type declared as a reference would drift from the registry's file and XPath unseen
		// - public: no real declaration reaches the throw, only a test can
		public static void EnsureNotAnEntityType(string name)
		{
			if (EntityTypes.All.Any(type => string.Equals(type.Name, name, StringComparison.Ordinal)))
				throw new InvalidOperationException("'" + name + "' is an entity type: declare it with Rule, not Reference.");
		}

		// One entity type's required-field rule, as read off its Create method.
		public sealed class RequiredFieldRule
		{
			public RequiredFieldRule(string entity, string fileName, string itemXPath,
				IReadOnlyList<string> requiredFields)
			{
				Entity = entity;
				FileName = fileName;
				ItemXPath = itemXPath;
				RequiredFields = requiredFields;
			}

			// - the theory's case id, so a failure names the class whose Create is the reason
			// - unique on purpose: file-sharing entities would collide and xUnit would drop a case
			public string Entity { get; }

			public string FileName { get; }

			public string ItemXPath { get; }

			public IReadOnlyList<string> RequiredFields { get; }
		}

		// One entry that is missing a field its Create would dereference.
		public sealed class MissingField
		{
			public MissingField(string itemName, string field)
			{
				ItemName = itemName;
				Field = field;
			}

			public string ItemName { get; }

			public string Field { get; }
		}

		public sealed class RequiredFieldContract
		{
			public RequiredFieldContract(RequiredFieldRule rule, string filePath, int itemCount,
				IReadOnlyList<MissingField> missingFields)
			{
				Rule = rule;
				FilePath = filePath;
				ItemCount = itemCount;
				MissingFields = missingFields;
			}

			public RequiredFieldRule Rule { get; }

			public string FilePath { get; }

			// - kept so a rule that stops matching anything is visible without reparsing
			public int ItemCount { get; }

			public IReadOnlyList<MissingField> MissingFields { get; }
		}

		// - from the declarations, not the corpus: a throwing contract then fails its cases, not discovery
		public static TheoryData<string> Entities()
		{
			return new TheoryData<string>(DeclaredRules.Value.Select(rule => rule.Entity));
		}

		public static RequiredFieldContract ContractFor(string entity)
		{
			return TopLevel.For(entity);
		}

		public static TheoryData<RepoFile, string> PackEntities()
		{
			return Packs.Cases();
		}

		public static IEnumerable<RequiredFieldContract> AllPackContracts => Packs.All;

		public static RequiredFieldContract PackContractFor(string packPath, string entity)
		{
			return Packs.For(packPath, entity);
		}

		private static readonly PackChecks<RequiredFieldContract> Packs = new PackChecks<RequiredFieldContract>(
			(pack, document) => ContractsIn(pack.BaseFileName, pack.FilePath, document)
				.Where(contract => contract.ItemCount > 0),
			contract => contract.Rule.Entity);

		// - every declared rule, matched or not, for the guards that watch the table itself
		public static IReadOnlyList<RequiredFieldRule> Rules => DeclaredRules.Value;

		// - the rule table drifts permissive only: a dropped field stays green, nobody checks it
		// - so it hashes every line naming the Create parameter plus the try/catch around it
		// - a changed hash means the rule wants re-deriving against the changed method
		public static IReadOnlyDictionary<string, string> EntityCreateFingerprints()
		{
			Dictionary<string, string> fingerprints = new Dictionary<string, string>(StringComparer.Ordinal);

			foreach (SourceCorpus.SourceFile file in SourceCorpus.Files)
			{
				foreach (KeyValuePair<string, string> entry in FingerprintsIn(file.Source, BaseSource))
					AddFingerprint(fingerprints, entry.Key, entry.Value);
			}

			return fingerprints;
		}

		// - null for a framework base like Form
		private static SourceLines BaseSource(string type)
		{
			return SourceCorpus.DeclaringOrNull(type)?.Source;
		}

		// - public so the detection tests can drive it with hand-built source
		// - the real methods only show today's hashes, never that a deleted read would change one
		public static IReadOnlyDictionary<string, string> FingerprintsIn(SourceLines source)
		{
			return FingerprintsIn(source, type => null);
		}

		// - declaring: the file of a base type, where an inherited helper lives once the file is split
		public static IReadOnlyDictionary<string, string> FingerprintsIn(SourceLines source,
			Func<string, SourceLines> declaring)
		{
			Dictionary<string, string> fingerprints = new Dictionary<string, string>(StringComparer.Ordinal);

			foreach (EntityTypes.CreateMethod method in EntityTypes.CreateMethodsIn(source))
			{
				AddFingerprint(fingerprints, method.ClassName, SourceLines.Fingerprint(
					ParameterLinesIn(new Owner(source, method.ClassName), declaring, method.LineIndex, method.Parameter)));
			}

			return fingerprints;
		}

		// A class and the source that declares it.
		private sealed class Owner
		{
			public Owner(SourceLines source, string className)
			{
				Source = source;
				ClassName = className;
			}

			public SourceLines Source { get; }

			public string ClassName { get; }
		}

		// - the class name is the pinned table's key, so a second Create would silently shadow the first
		private static void AddFingerprint(Dictionary<string, string> fingerprints, string className,
			string fingerprint)
		{
			if (fingerprints.ContainsKey(className))
			{
				throw new InvalidOperationException(
					className + " declares more than one Create(XmlNode ...). The "
					+ "fingerprint is keyed by class, so one of them would go unwatched.");
			}

			fingerprints.Add(className, fingerprint);
		}

		// - any mention, not just param[: a read through a member or an alias starts there too
		// - extent by brace depth: a nested type or lambda cannot end the method early
		// - the signature names the parameter as well: lines up to its opening brace are skipped
		private static IEnumerable<string> ParameterLinesIn(Owner owner, Func<string, SourceLines> declaring,
			int signatureLine, string parameter)
		{
			return ParameterLinesIn(owner, declaring, signatureLine, parameter,
				new HashSet<(SourceLines, int, string)> { (owner.Source, signatureLine, parameter) });
		}

		// - a helper handed the node whole reads it like the Create does: its lines join the hash
		// - keyed by source, line and parameter: one helper can take the node at two positions
		private static List<string> ParameterLinesIn(Owner owner, Func<string, SourceLines> declaring,
			int signatureLine, string parameter, HashSet<(SourceLines, int, string)> followed)
		{
			SourceLines source = owner.Source;
			Regex mention = new Regex(@"\b" + Regex.Escape(parameter) + @"\b");
			SourceLines method = source.BlockFrom(signatureLine);
			int body = Array.FindIndex(method.Bare, line => line.IndexOf('{') >= 0) + 1;

			List<string> lines = method.Code.Skip(body)
				.Select(line => line.Trim())
				.Where(line => mention.IsMatch(line) || line == "try"
					|| line.StartsWith("catch", StringComparison.Ordinal))
				.Select(line => Regex.Replace(line, @"\s+", " "))
				.ToList();

			string bareBody = string.Join("\n", method.Bare.Skip(body));
			foreach (KeyValuePair<string, int> call in
				CallsHandedTheNode(bareBody, mention, parameter))
			{
				(Owner helperOwner, int line, string name) = HelperParameter(owner, declaring, call.Key, call.Value);
				if (followed.Add((helperOwner.Source, line, name)))
					lines.AddRange(ParameterLinesIn(helperOwner, declaring, line, name, followed));
			}

			return lines;
		}

		// - method name -> argument index for each mention that is a plain argument of a call
		// - any other mention but a member access throws: an alias or cast hides reads
		// - over bare code: a comma or paren inside a literal must not shift the index
		private static IEnumerable<KeyValuePair<string, int>> CallsHandedTheNode(string bareBody,
			Regex mentions, string parameter)
		{
			foreach (Match mention in mentions.Matches(bareBody))
			{
				string after = bareBody.Substring(mention.Index + mention.Length);
				if (Regex.IsMatch(after, @"^\s*\??[.\[]"))
					continue;

				int separator = mention.Index - 1;
				while (separator >= 0 && char.IsWhiteSpace(bareBody[separator]))
					separator--;
				bool argument = separator >= 0
					&& (bareBody[separator] == '(' || bareBody[separator] == ',')
					&& Regex.IsMatch(after, @"^\s*[,)]");
				KeyValuePair<string, int> call = argument
					? CallAround(bareBody, separator)
					: new KeyValuePair<string, int>(null, 0);

				if (call.Key == null)
				{
					int lineStart = bareBody.LastIndexOf('\n', mention.Index) + 1;
					int lineEnd = bareBody.IndexOf('\n', mention.Index);
					string line = bareBody.Substring(lineStart,
						(lineEnd < 0 ? bareBody.Length : lineEnd) - lineStart).Trim();
					throw new InvalidOperationException("The node '" + parameter + "' in '" + line
						+ "' is neither a member access nor an argument the fingerprint follows.");
				}

				yield return call;
			}
		}

		private static readonly Regex UnqualifiedCallName =
			new Regex(@"(?<!\.\s*)(?:\bthis\s*\.\s*)?\b(\w+)\s*$", RegexOptions.Compiled);

		// - the unqualified call whose argument list holds the given ( or , position
		// - a call on another object is no call here: its method may live in any class
		private static KeyValuePair<string, int> CallAround(string bareBody, int separator)
		{
			int depth = 0;
			int argument = 0;
			int open = -1;
			for (int i = separator; i >= 0 && open < 0; i--)
			{
				char current = bareBody[i];
				if (current == ')' || current == ']' || current == '}')
					depth++;
				else if ((current == '(' || current == '[' || current == '{') && depth > 0)
					depth--;
				else if (current == '(' || current == '[' || current == '{')
					open = i;
				else if (current == ',' && depth == 0)
					argument++;
			}

			Match name = open < 0 || bareBody[open] != '('
				? Match.Empty
				: UnqualifiedCallName.Match(bareBody.Substring(0, open));
			return name.Success
				? new KeyValuePair<string, int>(name.Groups[1].Value, argument)
				: new KeyValuePair<string, int>(null, 0);
		}

		// - the helper's owner, declaration line and the parameter name at that argument index
		// - its own file, else a base type's file: one declaration, or it fails loudly, never unwatched
		private static (Owner Owner, int Line, string Name) HelperParameter(Owner caller,
			Func<string, SourceLines> declaring, string method, int argument)
		{
			Owner owner = caller;
			int[] declarations = SourceMembers.DeclarationLinesOf(owner.Source, method);
			while (declarations.Length == 0 && BaseOf(owner) is string baseType
				&& declaring(baseType) is SourceLines baseSource)
			{
				owner = new Owner(baseSource, baseType);
				declarations = SourceMembers.DeclarationLinesOf(owner.Source, method);
			}

			SourceLines source = owner.Source;
			string[] parameters = new string[0];
			if (declarations.Length == 1)
			{
				string signature = string.Join("\n", source.Bare.Skip(declarations[0]));
				int open = signature.IndexOf('(') + 1;
				parameters = ParametersOf(signature.Substring(open, signature.IndexOf(')') - open));
			}

			if (argument >= parameters.Length)
			{
				throw new InvalidOperationException("The node is handed to " + method
					+ ", which neither this file nor a base type's declares exactly once with that many parameters. "
					+ "The fingerprint cannot follow it.");
			}

			string name = Regex.Match(parameters[argument], @"(\w+)\s*(?:=[^=]*)?$")
				.Groups[1].Value;
			return (owner, declarations[0], name);
		}

		// - the first type after the colon of the class declaration, null without one
		private static string BaseOf(Owner owner)
		{
			Regex declaration = new Regex(@"\bclass\s+" + Regex.Escape(owner.ClassName) + @"\s*:\s*(\w+)");
			return owner.Source.Code.Select(line => declaration.Match(line))
				.FirstOrDefault(match => match.Success)?.Groups[1].Value;
		}

		// - split at commas outside <>: a generic parameter type must not shift the index
		private static string[] ParametersOf(string parameterList)
		{
			List<string> parameters = new List<string>();
			int depth = 0;
			int start = 0;
			for (int i = 0; i < parameterList.Length; i++)
			{
				char current = parameterList[i];
				if (current == '<')
					depth++;
				else if (current == '>')
					depth--;
				else if (current == ',' && depth == 0)
				{
					parameters.Add(parameterList.Substring(start, i - start));
					start = i + 1;
				}
			}

			parameters.Add(parameterList.Substring(start));
			return parameters.ToArray();
		}

		public static IReadOnlyList<RequiredFieldContract> Contracts => TopLevel.All;

		private static readonly CheckIndex<RequiredFieldContract> TopLevel =
			new CheckIndex<RequiredFieldContract>(BuildContracts, contract => contract.Rule.Entity);

		private static IEnumerable<RequiredFieldContract> BuildContracts()
		{
			EnsureEntityNamesAreUnique(DeclaredRules.Value);

			RequiredFieldContract[] contracts = RuleCorpus.Files
				.SelectMany(file => file.Slice<IReadOnlyList<RequiredFieldContract>>())
				.ToArray();

			EnsureEveryRuleWasEvaluated(DeclaredRules.Value, contracts);

			return contracts;
		}

		// - a reference name must not collide with a type name either
		public static void EnsureEntityNamesAreUnique(IEnumerable<RequiredFieldRule> declared)
		{
			CaseIds.EnsureUnique(declared.Select(rule => rule.Entity),
				"These required-field rules share a name, so one of them would stop being checked");
		}

		// - a mistyped file name produces no contract, no theory case and no failure
		// - one entity type's whole contract then stops being checked while the run stays green
		// - public: no real run reaches the throw, only a test can
		public static void EnsureEveryRuleWasEvaluated(IEnumerable<RequiredFieldRule> declared,
			IEnumerable<RequiredFieldContract> evaluated)
		{
			HashSet<string> covered = new HashSet<string>(
				evaluated.Select(contract => contract.Rule.Entity), StringComparer.Ordinal);

			string[] orphaned = declared
				.Where(rule => !covered.Contains(rule.Entity))
				.Select(rule => rule.Entity + " -> " + rule.FileName)
				.OrderBy(entry => entry, StringComparer.Ordinal)
				.ToArray();

			if (orphaned.Length > 0)
			{
				throw new InvalidOperationException(
					"These required-field rules name a file that was not scanned, so their entity "
					+ "types are going unchecked:\n  " + string.Join("\n  ", orphaned));
			}
		}

		public sealed class Contract : FileContract<IReadOnlyList<RequiredFieldContract>>
		{
			public override IReadOnlyList<RequiredFieldContract> Extract(ParsedFile file)
			{
				return ContractsIn(file.FileName, file.FilePath, file.Document);
			}
		}

		// - inside the single parse: these rules would otherwise reopen a third of the corpus
		internal static IReadOnlyList<RequiredFieldContract> ContractsIn(string fileName,
			string xmlPath, XmlDocument document)
		{
			return DeclaredRules.Value
				.Where(rule => string.Equals(rule.FileName, fileName, StringComparison.Ordinal))
				.Select(rule => Evaluate(rule, xmlPath, document))
				.ToArray();
		}

		// - public so the detection tests can drive it with hand-built XML
		// - the real files show today's data is complete, never that an absence would be reported
		public static RequiredFieldContract Evaluate(RequiredFieldRule rule,
			string filePath, XmlDocument document)
		{
			List<MissingField> missing = new List<MissingField>();
			XmlNodeList items = document.SelectNodes(rule.ItemXPath);

			foreach (XmlNode item in items)
				missing.AddRange(MissingFieldsIn(item, rule.RequiredFields));

			return new RequiredFieldContract(rule, filePath, items.Count, missing);
		}

		// - presence, not content: an empty element satisfies this, as the code tolerates it
		// - TechProgram.Create tests <maxrating>'s text for "": empty is a value the data uses
		// - XmlNode's indexer, the call Create makes: direct children only, exact ordinal match
		public static IEnumerable<MissingField> MissingFieldsIn(XmlNode item,
			IReadOnlyList<string> requiredFields)
		{
			return requiredFields
				.Where(field => item[field] == null)
				.Select(field => new MissingField(RuleCorpus.ItemLabel(item), field));
		}
	}
}
