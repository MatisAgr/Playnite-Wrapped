using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace PlayniteWrapped
{
    public partial class WrappedSettingsView : UserControl
    {
        public WrappedSettingsView() { InitializeComponent(); }

        // Saved with the rest on OK; Cancel puts the list back.
        private void ResetSeen_Click(object sender, RoutedEventArgs e)
        {
            ((WrappedSettings)DataContext).SeenPeriods = new List<string>();
            ResetSeen.IsEnabled = false;
        }
    }
}
