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
				// - Load first: a custom file a test has removed again must not count
				// - a write followed by such a file change goes unseen
				try
				{
					string cached = XmlManager.Instance.Load(fileName).OuterXml;
					Forget(fileName);
					if (XmlManager.Instance.Load(fileName).OuterXml != cached)
						changed.Add(fileName);
				}
				catch (Exception e)
				{
					// A broken leftover file must not stop the check of the files after it.
					changed.Add(fileName + " (rebuild threw " + e.GetType().Name + ": " + e.Message + ")");
				}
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
				: base("Shared data documents differ from a fresh build (a write or a broken file): "
					+ string.Join(", ", fileNames) + ".")
			{
			}
		}

		internal static string[] FileNames()
		{
			return Entries().Cast<object>().Select(FileName).ToArray();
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
