using System;
using System.Windows.Forms;

namespace Assistant.UI
{
    static class Ext
    {
        private const int MaxLogLines = 300;

        public static void AppendLog<TControl>(this TControl window, Func<TControl, ListBox> logBox, string line) where TControl : Control
        {
            try
            {
                window.SafeAction(w =>
                {
                    ListBox box = logBox(w);
                    if (box.Items.Count >= MaxLogLines)
                        box.Items.Clear();
                    box.Items.Add(line);
                    // Not SelectedIndex: Mono throws there when the box is shorter than one row.
                    box.TopIndex = box.Items.Count - 1;
                });
            }
            catch (Exception e)
            {
                // The on-screen log must never interrupt the agent that writes to it.
                Console.Error.WriteLine("Cannot write agent log line '{0}': {1}", line, e);
            }
        }

        public static void SafeAction<TControl>(this TControl control, Action<TControl> action) where TControl : Control
        {
            if (control.InvokeRequired)
            {
                control.Invoke(action, control);
            }
            else
                action(control);
        }
    }
}
