using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Chummer.GoldenMaster.Tests
{
	// - a crashed test host leaves the event log one line, without a stack
	// - an unhandled .NET exception does not reach WER: there is no dump to collect
	// - only the process's default domain hears of a thread killed by an unloading domain
	internal static class CrashLog
	{
		public const string FileName = "unhandled-exceptions.log";

		private static int registered;

		// - xUnit runs the tests in a domain of their own, not in the default one
		// - the listener is created in the default domain from this assembly's file
		public static void Register()
		{
			if (Interlocked.Exchange(ref registered, 1) == 1)
				return;

			string path = Path.Combine(AppHost.AppDirectory, FileName);
			AppDomain defaultDomain = DefaultDomain();
			defaultDomain.CreateInstanceFrom(typeof(Listener).Assembly.Location, typeof(Listener).FullName,
				false, 0, null, new object[] { path }, CultureInfo.InvariantCulture, null);
		}

		internal static void Append(string path, object exception, bool terminating)
		{
			Thread thread = Thread.CurrentThread;
			File.AppendAllText(path, DateTime.Now.ToString("s", CultureInfo.InvariantCulture)
				+ " thread " + thread.ManagedThreadId + " '" + thread.Name + "'"
				+ (terminating ? ", terminating" : "") + Environment.NewLine
				+ exception + Environment.NewLine + Environment.NewLine);
		}

		// Lives in the default domain: may use nothing but mscorlib.
		public sealed class Listener : MarshalByRefObject
		{
			public Listener(string path)
			{
				AppDomain.CurrentDomain.UnhandledException += (sender, e) => Append(path, e.ExceptionObject, e.IsTerminating);
			}
		}

		private static AppDomain DefaultDomain()
		{
			ICorRuntimeHost host = (ICorRuntimeHost)new CorRuntimeHost();
			return (AppDomain)host.GetDefaultDomain();
		}

		[ComImport, Guid("CB2F6723-AB3A-11D2-9C40-00C04FA30A3E")]
		private class CorRuntimeHost
		{
		}

		// - mscoree.idl order: only the slots up to GetDefaultDomain matter
		[ComImport, Guid("CB2F6722-AB3A-11D2-9C40-00C04FA30A3E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface ICorRuntimeHost
		{
			void CreateLogicalThreadState();
			void DeleteLogicalThreadState();
			void SwitchInLogicalThreadState();
			void SwitchOutLogicalThreadState();
			void LocksHeldByLogicalThread();
			void MapFile();
			void GetConfiguration();
			void Start();
			void Stop();
			void CreateDomain();

			[return: MarshalAs(UnmanagedType.IUnknown)]
			object GetDefaultDomain();
		}
	}
}
