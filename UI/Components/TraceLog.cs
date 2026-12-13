using LiveSplit.Options;
using System;
using System.IO;
using System.Text;

namespace LiveSplit.UI.Components.SplitSpammer
{
	/// <summary>
	/// The trace: one timestamped line per marker text change, split, skip or held-back split, timer action and error,
	/// appended to SplitSpammer.log beside the component's DLL (%TEMP% when that folder can't be written). Errors also go to
	/// LiveSplit's Log.Error, which reaches the event log.
	/// </summary>
	public static class TraceLog
	{
		const string FileName = "SplitSpammer.log";
		const string OldFileName = "SplitSpammer.old.log";
		// Checked only at the first line, so one LiveSplit session never rolls over mid-run
		const long RollOverBytes = 5 * 1024 * 1024;

		static readonly object gate = new object();
		static bool started;
		static bool failed;

		/// <summary>
		/// When set, gets each line in place of the file: for tests, which check the trace and so leave no log behind.
		/// </summary>
		public static Action<string> Sink;

		/// <summary>The file the trace goes to once a line has been written; before that, where it will go if it can.</summary>
		public static string Path { get; private set; } = System.IO.Path.Combine(DllFolder(), FileName);

		public static void Write(string message)
		{
			try
			{
				Action<string> sink = Sink;
				if (sink != null)
				{
					sink(message);
					return;
				}
				lock (gate)
				{
					if (!started && !Start())
						return;
					Append(Path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff ") + message);
				}
			}
			catch
			{
				// Tracing must never break a tick
			}
		}

		/// <summary>Logs the exception in the trace and with LiveSplit's Log.Error.</summary>
		public static void Error(Exception ex)
		{
			Write("error: " + ex);
			try
			{
				Log.Error(ex);
			}
			catch
			{
				// As above
			}
		}

		// Under the lock, at the first line: picks the folder (beside the DLL, else %TEMP%), rolls a big log over and writes
		// the session's header. When neither folder can be written, the trace is dropped for the session.
		static bool Start()
		{
			if (failed)
				return false;
			foreach (string folder in new[] { DllFolder(), System.IO.Path.GetTempPath() })
			{
				try
				{
					string path = System.IO.Path.Combine(folder, FileName);
					RollOver(path, System.IO.Path.Combine(folder, OldFileName));
					Append(path, $"--- SplitSpammer {typeof(TraceLog).Assembly.GetName().Version} started {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} ---");
					Path = path;
					started = true;
					return true;
				}
				catch
				{
					// Try the next folder
				}
			}
			failed = true;
			return false;
		}

		// Opened and closed for every line: while a handle stays open, Windows doesn't report the appends (reproduced
		// 2026-12-12: no change notifications for 5 lines, one per line when closed each time), so an editor such as VS Code
		// showing the log never reloads it. Sharing lets a line be written while the log is open elsewhere.
		static void Append(string path, string line)
		{
			using (var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
			using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
				writer.WriteLine(line);
		}

		static void RollOver(string path, string oldPath)
		{
			var file = new FileInfo(path);
			if (!file.Exists || file.Length <= RollOverBytes)
				return;
			File.Delete(oldPath);
			file.MoveTo(oldPath);
		}

		static string DllFolder()
		{
			try
			{
				string folder = System.IO.Path.GetDirectoryName(typeof(TraceLog).Assembly.Location);
				return string.IsNullOrEmpty(folder) ? System.IO.Path.GetTempPath() : folder;
			}
			catch
			{
				return System.IO.Path.GetTempPath();
			}
		}
	}
}
