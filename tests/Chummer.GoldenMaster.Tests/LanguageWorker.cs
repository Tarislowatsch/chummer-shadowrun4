using System;

namespace Chummer.GoldenMaster.Tests
{
	// A worker in its own AppDomain, started by TranslatedLoad.InLanguage.
	public abstract class LanguageWorker : MarshalByRefObject
	{
		// - the StartupPath field is per domain: redirect it before GlobalOptions reads it
		// - the mutant goes first, before any Chummer code runs
		public void Enter(string language, object activeMutant)
		{
			ActiveMutant.Write(typeof(GlobalOptions).Assembly, activeMutant);
			AppHost.RedirectStartupPath();
			if (GlobalOptions.Instance.Language != language)
				throw new InvalidOperationException("GlobalOptions read " + GlobalOptions.Instance.Language + " instead of " + language + ".");
		}
	}
}
