using System.Windows.Forms;

namespace perfCheck.Common.Graphical
{
    internal sealed class TaskDataGridView : DataGridView
    {
        internal TaskDataGridView()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
    }
}
