using System.ComponentModel;

namespace COMToEthernet.Controls
{
    public class SidebarButton : Button
    {
        private bool _isActive;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsActive
        {
            get => _isActive;
            set
            {
                _isActive = value;
                BackColor = _isActive ? AppTheme.SidebarActive : AppTheme.Sidebar;
            }
        }

        public SidebarButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseOverBackColor = AppTheme.SidebarHover;
            BackColor = AppTheme.Sidebar;
            ForeColor = AppTheme.SidebarText;
            TextAlign = ContentAlignment.MiddleLeft;
            Padding = new Padding(14, 0, 0, 0);
            Height = 44;
            Cursor = Cursors.Hand;
            Dock = DockStyle.Top;
        }
    }
}
