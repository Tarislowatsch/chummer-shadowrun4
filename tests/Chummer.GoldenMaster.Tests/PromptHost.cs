using System;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	// Runs code that asks the user, and answers.
	internal static class PromptHost
	{
		// An exception of the run is thrown here.
		internal static string Run(string label, Func<FormHost.Result, string> body)
		{
			FormHost.Result result = FormHost.Shared.Run(label, body);
			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();
			return result.Output;
		}

		internal static string Run(string label, Func<Form, bool> answer, Func<string> body)
		{
			return Run(label, run =>
			{
				run.Answer = answer;
				return body();
			});
		}

		// - "question -> output", for one question at most
		// - no choice cancels it
		internal static string Asked(string label, Func<Form, string> describe, Action<Form> choose, Func<string> body)
		{
			string asked = "nothing asked";
			string output = Run(label, dialog =>
			{
				asked = describe(dialog);
				return choose == null ? FormHost.CancelIfLeftOpen(dialog) : FormHost.Confirm<Form>(dialog, () => choose(dialog));
			}, body);
			return asked + " -> " + output;
		}

		internal static string Window(Form dialog)
		{
			return (dialog.Opacity == 0 ? "hidden " : "") + dialog.GetType().Name;
		}

		internal static bool CanCancel(Form dialog)
		{
			return FormHost.ControlField<Button>(dialog, "cmdCancel").Enabled || dialog.ControlBox;
		}

		internal static string Question(Form dialog)
		{
			Control description = dialog.Controls.Find("lblDescription", true).SingleOrDefault();
			return Window(dialog) + (description == null ? "" : " '" + description.Text + "'");
		}
	}
}
