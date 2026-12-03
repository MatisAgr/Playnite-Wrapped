using System.Windows;
using System.Windows.Input;

namespace PlayniteWrapped.UI
{
    public partial class WrappedWindow : Window
    {
        public WrappedWindow()
        {
            InitializeComponent();
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { Close(); e.Handled = true; return; }
            base.OnPreviewKeyDown(e);
        }
    }
}
