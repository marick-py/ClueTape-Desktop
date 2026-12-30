using System.Windows.Input;

namespace ClueTape.Desktop;

// One keyboard and pointer behavior for source, library, marker and report search.
public sealed class SearchField : TextBox
{
    private Button? clear;
    public override void OnApplyTemplate()
    {
        if (clear != null) clear.Click -= ClearClick;
        base.OnApplyTemplate();
        clear = GetTemplateChild("PART_Clear") as Button;
        if (clear != null) clear.Click += ClearClick;
    }

    private void ClearClick(object sender, RoutedEventArgs e)
    {
        Clear();
        Focus();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Text.Length != 0)
        {
            Clear();
            e.Handled = true;
        }
        else base.OnPreviewKeyDown(e);
    }
}
