namespace SecHex_GUI
{
    public partial class logs : Form
    {
        private bool isDragging;
        private Point offset;

        public logs()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                isDragging = true;
                offset = new Point(e.X, e.Y);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (isDragging)
            {
                Point newLocation = PointToScreen(new Point(e.X, e.Y));
                newLocation.Offset(-offset.X, -offset.Y);
                Location = newLocation;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                isDragging = false;
            }
        }

        public void AddLogEntry(string logEntryBefore, string logEntryAfter)
        {
            richTextBoxLogs.SelectionColor = Color.Gray;
            richTextBoxLogs.AppendText(logEntryBefore + Environment.NewLine);

            richTextBoxLogs.SelectionColor = Color.White;
            richTextBoxLogs.AppendText(logEntryAfter + Environment.NewLine);

            richTextBoxLogs.SelectionStart = richTextBoxLogs.TextLength;
            richTextBoxLogs.ScrollToCaret();
        }

        private void richTextBoxLogs_TextChanged(object sender, EventArgs e)
        {

        }

        private void hexhex_Load(object sender, EventArgs e)
        {

        }

        private void sechex_Click(object sender, EventArgs e)
        {

        }
    }
}
