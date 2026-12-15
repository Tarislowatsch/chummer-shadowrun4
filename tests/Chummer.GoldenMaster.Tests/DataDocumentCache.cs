using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Chummer.GoldenMaster.Tests
{
	// - XmlManager.Load hands every caller the cached document itself
	// - a write to it lasts for the rest of the session, in the app as in this run
	internal static class DataDocumentCache
	{
		// - the given files whose cached document differs from a fresh build
		// - rebuilds each of them: a changed document is gone afterwards
		internal static string[] Changed(IEnumerable<string> fileNames)
		{
			List<string> changed = new List<string>();
			foreach (string fileName in fileNames.ToArray())
			{
				// Load first: a custom file a test has removed again must not count.
				string cached = XmlManager.Instance.Load(fileName).OuterXml;
				Forget(fileName);
				if (XmlManager.Instance.Load(fileName).OuterXml != cached)
					changed.Add(fileName);
			}
			return changed.ToArray();
		}

		// After the last test: every document the run cached must still match its files.
		internal static void AssertUnchanged()
		{
			string[] changed = Changed(FileNames());
			if (changed.Length > 0)
				throw new SharedDataDocumentWrittenException(changed);
		}

		// The console names only the type of a cleanup failure: the name has to say it.
		internal sealed class SharedDataDocumentWrittenException : Exception
		{
			public SharedDataDocumentWrittenException(string[] fileNames)
				: base("A test or the app wrote to the shared data documents of " + string.Join(", ", fileNames) + ".")
			{
			}
		}

		// A load that threw leaves an entry without a name behind.
		internal static string[] FileNames()
		{
			return Entries().Cast<object>().Select(FileName).Where(name => name != "").ToArray();
		}

		internal static void Forget(string fileName)
		{
			IList entries = Entries();
			foreach (object entry in entries.Cast<object>().Where(entry => FileName(entry) == fileName).ToArray())
				entries.Remove(entry);
		}

		private static IList Entries()
		{
			FieldInfo field = typeof(XmlManager).GetField("_lstXmlDocuments", BindingFlags.NonPublic | BindingFlags.Static);
			if (field == null)
				throw new InvalidOperationException("XmlManager has no static field '_lstXmlDocuments'.");
			return (IList)field.GetValue(null);
		}

		private static string FileName(object entry)
		{
			return (string)entry.GetType().GetProperty("FileName").GetValue(entry, null);
		}
	}
}
