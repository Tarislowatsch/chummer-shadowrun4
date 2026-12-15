using System;
using System.IO;
using System.Security;

namespace Chummer
{
	internal static class ChummerRegistry
	{
		public const string Key = "Software\\Chummer";

		// What a refused registry or file access throws: Chummer starts anyway.
		public static bool IsAccessFailure(Exception ex)
		{
			return ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException;
		}
	}
}
