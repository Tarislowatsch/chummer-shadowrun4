using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Opens a fixture in frmCreate or frmCareer as frmMain.LoadCharacter does, then prints it.
	public sealed class FormHost
	{
		public static readonly FormHost Shared = new FormHost(TimeSpan.FromSeconds(60));

		private readonly TimeSpan timeout;

		// - a timed-out thread keeps running beside every later run
		// - it shares GlobalOptions and the XmlManager caches with them
		private string hungRun;

		internal FormHost(TimeSpan timeout)
		{
			this.timeout = timeout;
		}

		public sealed class Result
		{
			public string Output;
			public Exception Error;

			// The hook leaves this window alone.
			internal Form OwnForm;

			// - answers a Chummer dialog in place of Dismiss
			// - false leaves the dialog to Dismiss
			internal Func<Form, bool> Answer;

			// MessageBox buttons in the order Dismiss tries them.
			internal int[] Buttons = { IDCANCEL, IDNO, IDOK };

			// The test thread reads these while a hung run may still write them.
			private readonly object gate = new object();
			private readonly List<string> titles = new List<string>();
			private readonly List<string> texts = new List<string>();

			public string[] DialogTitles
			{
				get { lock (gate) return titles.ToArray(); }
			}

			public string[] DialogTexts
			{
				get { lock (gate) return texts.ToArray(); }
			}

			// Rethrows what the run threw.
			internal Result Checked()
			{
				if (Error != null)
					ExceptionDispatchInfo.Capture(Error).Throw();
				return this;
			}

			internal void AddDialog(string title, string text)
			{
				lock (gate)
				{
					titles.Add(title);
					texts.Add(text);
				}
			}
		}

		public Result Open(string relativePath)
		{
			return Open(relativePath, (form, character) => Fixtures.PrintLoaded(character));
		}

		// - runs on the form's thread while the form is still open
		// - loaded runs between Character.Load and the form's Load, as a settings file would
		public Result Open(string relativePath, Func<Form, Character, string> whileOpen,
			Func<Form, bool> answer = null, Action<Character> loaded = null, int[] buttons = null)
		{
			return Run(relativePath, result =>
			{
				result.Answer = answer;
				result.Buttons = buttons ?? result.Buttons;
				return OpenFixture(relativePath, whileOpen, loaded, result);
			});
		}

		// - rethrows what the form threw
		// - without an answer every dialog fails the test: it would be dismissed unseen
		internal Result OpenChecked(string relativePath, Action<Form, Character> whileOpen,
			Func<Form, bool> answer = null, Action<Character> loaded = null, int[] buttons = null)
		{
			Result result = Open(relativePath, (form, character) =>
			{
				whileOpen(form, character);
				return null;
			}, answer, loaded, buttons).Checked();
			if (answer == null)
				Assert.Empty(result.DialogTexts);
			return result;
		}

		// - STA: the forms register drag and drop
		// - a thread of its own: a hung dialog must not block the test runner
		internal Result Run(string label, Func<Result, string> body)
		{
			if (hungRun != null)
				throw new InvalidOperationException(label + " was not run: " + hungRun
					+ " timed out earlier, and its thread may still be running.");

			Result result = new Result();
			Thread thread = new Thread(() => RunOnThisThread(body, result));
			thread.SetApartmentState(ApartmentState.STA);
			thread.IsBackground = true;
			thread.CurrentCulture = Fixtures.Baseline;
			thread.Start();
			if (!thread.Join(timeout))
			{
				hungRun = label;
				throw new TimeoutException(label + " did not finish within " + timeout + "."
					+ " Dialogs: " + string.Join(" | ", result.DialogTexts));
			}
			return result;
		}

		private static void RunOnThisThread(Func<Result, string> body, Result result)
		{
			// Exceptions from event handlers end here, not in the caller of Show.
			ThreadExceptionEventHandler onThreadException = (sender, e) =>
			{
				if (result.Error == null)
					result.Error = e.Exception;
			};
			// - an OK-only MessageBox asks twice and ignores the first answer
			// - each request is answered, each window recorded once
			HashSet<IntPtr> dismissed = new HashSet<IntPtr>();
			HashSet<IntPtr> answeredWindows = new HashSet<IntPtr>();
			HookProc dismissOtherWindows = (code, wParam, lParam) =>
			{
				if (code == HCBT_DESTROYWND)
				{
					dismissed.Remove(wParam);
					answeredWindows.Remove(wParam);
				}
				Form own = result.OwnForm;
				bool isOwn = own != null && own.IsHandleCreated && wParam == own.Handle;
				if (code != HCBT_ACTIVATE || isOwn)
					return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
				uint flags = SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE;
				SetWindowPos(wParam, IntPtr.Zero, OffScreen, OffScreen, 0, 0, flags);
				// An answered dialog closes itself: a later activation must not dismiss it.
				if (answeredWindows.Contains(wParam))
					return new IntPtr(1);
				Form dialog = Control.FromHandle(wParam) as Form;
				Func<Form, bool> respond = dismissed.Contains(wParam) ? null : result.Answer;
				bool answered = dialog != null && respond != null && respond(dialog);
				if (answered)
					answeredWindows.Add(wParam);
				string answer = answered ? "answered" : Dismiss(wParam, result.Buttons);
				if (dismissed.Add(wParam))
					result.AddDialog(WindowText(wParam), Describe(wParam) + " -> " + answer);
				// Nonzero refuses the activation.
				return new IntPtr(1);
			};
			IntPtr hook = IntPtr.Zero;
			Application.ThreadException += onThreadException;
			try
			{
				uint threadId = GetCurrentThreadId();
				hook = SetWindowsHookEx(WH_CBT, dismissOtherWindows, IntPtr.Zero, threadId);
				if (hook == IntPtr.Zero)
					throw new InvalidOperationException("SetWindowsHookEx failed with "
						+ Marshal.GetLastWin32Error() + ".");
				result.Output = body(result);
			}
			catch (Exception e)
			{
				if (result.Error == null)
					result.Error = e;
			}
			finally
			{
				if (hook != IntPtr.Zero)
					UnhookWindowsHookEx(hook);
				GC.KeepAlive(dismissOtherWindows);
				Application.ThreadException -= onThreadException;
			}
		}

		// - a MessageBox without a Cancel button ignores WM_CLOSE
		// - Cancel, then No, then OK by default: the answer that changes the least
		private static string Dismiss(IntPtr hwnd, int[] buttons)
		{
			if (ClassName(hwnd) == DialogClass)
			{
				foreach (int id in buttons)
				{
					IntPtr button = GetDlgItem(hwnd, id);
					if (button == IntPtr.Zero)
						continue;
					PostMessage(hwnd, WM_COMMAND, new IntPtr(id), button);
					return WindowText(button);
				}
			}
			PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
			return "WM_CLOSE";
		}

		// Shown without activation: the user's focus stays where it was.
		internal sealed class QuietForm : Form
		{
			protected override bool ShowWithoutActivation => true;
		}

		// - invisible, off screen, without a taskbar entry
		// - the form passed in needs ShowWithoutActivation
		internal static void ShowQuietly(Form form, Result result)
		{
			result.OwnForm = form;
			form.ShowInTaskbar = false;
			form.Opacity = 0;
			form.StartPosition = FormStartPosition.Manual;
			form.Location = new Point(OffScreen, OffScreen);
			form.Show();
			// Runs Shown: the form posts it after Load.
			Application.DoEvents();
		}

		private sealed class QuietCreate : frmCreate
		{
			public QuietCreate(Character character) : base(character) { }
			protected override bool ShowWithoutActivation => true;
		}

		private sealed class QuietCareer : frmCareer
		{
			public QuietCareer(Character character) : base(character) { }
			protected override bool ShowWithoutActivation => true;
		}

		private static string OpenFixture(
			string relativePath, Func<Form, Character, string> whileOpen, Action<Character> loaded,
			Result result)
		{
			Form form = null;
			// - stands in for frmMain's toolStrip: Load merges into a strip of that name
			// - without it, Merge finds the form's own strip and throws
			ToolStrip mainToolStrip = new ToolStrip { Name = "toolStrip" };
			try
			{
				Character character = Fixtures.Load(relativePath, new RecordingMugshotStore());
				if (loaded != null)
					loaded(character);
				if (character.Created)
				{
					QuietCareer career = new QuietCareer(character);
					career.Loading = true;
					form = career;
				}
				else
				{
					QuietCreate create = new QuietCreate(character);
					create.Loading = true;
					form = create;
				}

				ShowQuietly(form, result);
				if (result.Error != null)
					return null;

				AssertLoadFinished(form, character);
				return whileOpen(form, character);
			}
			finally
			{
				// Dispose, not Close: Close asks about unsaved changes.
				if (form != null)
					form.Dispose();
				mainToolStrip.Dispose();
			}
		}

		// - UpdateCharacterInfo at the end of Load fills lblINI
		// - a Load that stopped early would otherwise print like a plain Load
		private static void AssertLoadFinished(Form form, Character character)
		{
			string shown = ControlField<Label>(form, "lblINI").Text;
			if (shown != character.Initiative)
				throw new InvalidOperationException("The form did not finish loading:"
					+ " lblINI shows '"
					+ shown + "', the character has '" + character.Initiative + "'.");
		}

		// Closing the form asks to save when this is set.
		internal static bool IsDirty(Form form)
		{
			return ControlField<bool>(form, "_blnIsDirty");
		}

		internal static void SetClean(Form form)
		{
			SetField(form, "_blnIsDirty", false);
		}

		internal static void SetField(Form form, string name, object value)
		{
			Declared(form, "field " + name, (type, flags) => type.GetField(name, flags)).SetValue(form, value);
		}

		internal static T ControlField<T>(Control control, string name)
		{
			FieldInfo field = Declared(control, "field " + name,
				(type, flags) => type.GetField(name, flags));
			return (T)field.GetValue(control);
		}

		// The entries of a ListBox or a ComboBox.
		internal static IEnumerable<ListItem> ListItems(ListControl list)
		{
			ComboBox box = list as ComboBox;
			return (box != null ? (System.Collections.IEnumerable)box.Items : ((ListBox)list).Items).Cast<ListItem>();
		}

		// Every node of a tree, at any depth.
		internal static IEnumerable<TreeNode> Nodes(TreeNodeCollection nodes)
		{
			return nodes.Cast<TreeNode>().SelectMany(node => new[] { node }.Concat(Nodes(node.Nodes)));
		}

		// The nodes below the headings of a tree.
		internal static IEnumerable<TreeNode> Entries(TreeView tree)
		{
			return tree.Nodes.Cast<TreeNode>().SelectMany(heading => heading.Nodes.Cast<TreeNode>());
		}

		// The tag of an entry is the id of its item.
		internal static string[] EntryIds(Form form, string tree)
		{
			return Entries(ControlField<TreeView>(form, tree)).Select(node => Convert.ToString(node.Tag)).ToArray();
		}

		// Every node of every tree below a parent.
		internal static IEnumerable<TreeNode> Nodes(Control parent)
		{
			return Controls(parent).OfType<TreeView>().SelectMany(tree => Nodes(tree.Nodes));
		}

		// Every control below a parent, at any depth.
		internal static IEnumerable<Control> Controls(Control parent)
		{
			return parent.Controls.Cast<Control>().SelectMany(control => new[] { control }.Concat(Controls(control)));
		}

		// A private event handler, called as its control would call it.
		internal static void Click(Control control, string handler, EventArgs e = null, object sender = null)
		{
			MethodInfo method = Declared(control, "method " + handler,
				(type, flags) => type.GetMethod(handler, flags));
			method.Invoke(control, new object[] { sender, e ?? EventArgs.Empty });
		}

		// - an Answer for one kind of dialog: choose, then OK, as a user would
		// - posted: OK closes the dialog only from its own modal loop
		// - a failure cancels the dialog: left open, it would hang until the host's timeout
		internal static bool Confirm<T>(Form dialog, Action choose, string ok = "cmdOK_Click") where T : Form
		{
			if (!(dialog is T))
				return false;
			dialog.BeginInvoke((Action)(() =>
			{
				try
				{
					choose();
					Click(dialog, ok);
				}
				catch
				{
					dialog.DialogResult = DialogResult.Cancel;
					throw;
				}
			}));
			return true;
		}

		// - a dialog with a given value accepts itself at the latest in Shown
		// - posted twice: Shown is posted too
		internal static bool CancelIfLeftOpen(Form dialog)
		{
			dialog.BeginInvoke((Action)(() => dialog.BeginInvoke((Action)(() =>
			{
				if (dialog.DialogResult == DialogResult.None)
					dialog.DialogResult = DialogResult.Cancel;
			}))));
			return true;
		}

		internal static Character CharacterOf(Form form)
		{
			return ControlField<Character>(form, "_objCharacter");
		}

		internal static void Choose(Form dialog, string list, string name)
		{
			ControlField<ListBox>(dialog, list).SelectedValue = name;
		}

		// A null category leaves the dialog's own.
		internal static void Choose(Form dialog, string list, string category, string name)
		{
			if (category != null)
				ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = category;
			Choose(dialog, list, name);
		}

		internal static bool Pick<T>(Form dialog, string list, string name) where T : Form
		{
			return Confirm<T>(dialog, () => Choose(dialog, list, name));
		}

		internal static void Pick(Form dialog, string tree, string tag)
		{
			ControlField<TreeView>(dialog, tree).SelectedNode = Node(dialog, tree, tag);
		}

		internal static TreeNode Node(Form form, string tree, string tag)
		{
			return Nodes(ControlField<TreeView>(form, tree).Nodes)
				.Single(node => Convert.ToString(node.Tag) == tag);
		}

		// A power of a quality brings its text along.
		internal static bool EnterText(Form dialog)
		{
			return Confirm<frmSelectText>(dialog, () =>
			{
				TextBox text = ControlField<TextBox>(dialog, "txtValue");
				if (text.Text == "")
					text.Text = "Test";
			});
		}

		internal static string Text(string key, params object[] values)
		{
			return string.Format(Title(key), values);
		}

		// A text of the program, as the current language has it.
		internal static string Title(string key)
		{
			return LanguageManager.Instance.GetString(key);
		}

		// Searched upwards: the Quiet subclasses declare no members of their own.
		private static T Declared<T>(Control control, string what, Func<Type, BindingFlags, T> find)
			where T : MemberInfo
		{
			BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;
			for (Type type = control.GetType(); type != null; type = type.BaseType)
			{
				T member = find(type, instance);
				if (member != null)
					return member;
			}
			throw new InvalidOperationException(control.GetType().Name + " has no " + what + ".");
		}

		private static string WindowText(IntPtr hwnd)
		{
			StringBuilder text = new StringBuilder(1024);
			GetWindowText(hwnd, text, text.Capacity);
			return text.ToString();
		}

		private static string ClassName(IntPtr hwnd)
		{
			StringBuilder name = new StringBuilder(256);
			GetClassName(hwnd, name, name.Capacity);
			return name.ToString();
		}

		private static string Describe(IntPtr hwnd)
		{
			StringBuilder description = new StringBuilder("'" + WindowText(hwnd) + "'");
			EnumChildWindows(hwnd, (child, lParam) =>
			{
				string text = WindowText(child);
				if (text.Length > 0)
					description.Append(" [" + text.Replace("\r", "").Replace("\n", " ") + "]");
				return true;
			}, IntPtr.Zero);
			return description.ToString();
		}

		private const string DialogClass = "#32770";
		private const int OffScreen = -32000;
		private const int WH_CBT = 5;
		private const int HCBT_ACTIVATE = 5;
		private const int HCBT_DESTROYWND = 4;
		private const int WM_CLOSE = 0x10;
		private const int WM_COMMAND = 0x111;
		internal const int IDOK = 1;
		internal const int IDCANCEL = 2;
		internal const int IDYES = 6;
		internal const int IDNO = 7;
		private const uint SWP_NOSIZE = 0x1;
		private const uint SWP_NOZORDER = 0x4;
		private const uint SWP_NOACTIVATE = 0x10;

		private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

		private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

		[DllImport("user32.dll", SetLastError = true)]
		private static extern IntPtr SetWindowsHookEx(
			int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

		[DllImport("user32.dll")]
		private static extern bool UnhookWindowsHookEx(IntPtr hhk);

		[DllImport("user32.dll")]
		private static extern IntPtr CallNextHookEx(
			IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

		[DllImport("kernel32.dll")]
		private static extern uint GetCurrentThreadId();

		[DllImport("user32.dll")]
		private static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		private static extern IntPtr GetDlgItem(IntPtr hDlg, int nIDDlgItem);

		[DllImport("user32.dll")]
		private static extern bool SetWindowPos(
			IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int GetClassName(
			IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

		[DllImport("user32.dll")]
		private static extern bool EnumChildWindows(
			IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);
	}
}
