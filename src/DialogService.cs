using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace EstateAgency;

public sealed class DialogService(Window owner) : IAgencyDialogs
{
    private Window ActiveOwner => Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? owner;

    public void Show(string title, string submitLabel, Action? submit, params Field[] fields)
    {
        var active = ActiveOwner;
        var dialog = new Window
        {
            Owner = active, Title = title, Width = 525, MinWidth = 420, MinHeight = 365,
            MaxHeight = SystemParameters.WorkArea.Height - 20,
            SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };
        var layout = new DockPanel { Margin = new Thickness(22) };
        dialog.Content = layout;
        var footer = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(footer, Dock.Bottom);
        layout.Children.Add(footer);
        var error = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.DarkRed,
            Margin = new Thickness(0, 0, 0, 9), Visibility = Visibility.Collapsed
        };
        footer.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(buttons);
        if (submit != null)
        {
            var save = new Button { Content = submitLabel, IsDefault = true };
            save.Click += (_, _) =>
            {
                save.Focus();
                try
                {
                    foreach (var field in fields) field.Capture();
                    submit();
                    dialog.DialogResult = true;
                }
                catch (Exception exception)
                {
                    error.Text = ErrorText(exception);
                    error.Visibility = Visibility.Visible;
                }
            };
            buttons.Children.Add(save);
        }
        buttons.Children.Add(new Button { Content = submit == null ? "Закрыть" : "Отмена", IsCancel = true });

        var form = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
        layout.Children.Add(new ScrollViewer { Content = form, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        foreach (var field in fields)
        {
            form.Children.Add(new TextBlock { Text = field.Label, Margin = new Thickness(0, 0, 0, 4) });
            var control = MakeControl(field, submit != null);
            control.Margin = new Thickness(0, 0, 0, 10);
            System.Windows.Automation.AutomationProperties.SetName(control, field.Label);
            form.Children.Add(control);
        }
        dialog.ShowDialog();
    }

    private static FrameworkElement MakeControl(Field field, bool editable)
    {
        if (field.OpenLink != null)
        {
            var link = new Button { Content = field.Value, HorizontalAlignment = HorizontalAlignment.Left };
            link.Click += (_, _) => field.OpenLink();
            return link;
        }
        if (field.Kind == FieldKind.Choice)
        {
            var choice = new ComboBox { ItemsSource = field.Options, SelectedItem = field.Value };
            field.Read = () => choice.SelectedItem;
            return choice;
        }
        if (field.Kind == FieldKind.Date)
        {
            var date = new DatePicker { SelectedDate = field.Value as DateTime?, SelectedDateFormat = DatePickerFormat.Short };
            date.DateValidationError += (_, args) => args.ThrowException = false;
            field.Read = () => DateTime.TryParse(date.Text, CultureInfo.GetCultureInfo("ru-RU"),
                DateTimeStyles.None, out var parsed) ? parsed.Date : null;
            return date;
        }
        var input = new TextBox
        {
            Text = field.Value?.ToString() ?? "", IsReadOnly = !editable,
            TextWrapping = TextWrapping.Wrap, AcceptsReturn = editable && field.Label == "Заметка"
        };
        if (input.AcceptsReturn)
        {
            input.MinHeight = 68;
            input.MaxHeight = 130;
            input.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        }
        field.Read = () => input.Text;
        return input;
    }

    public bool Confirm(string message) => MessageBox.Show(ActiveOwner, message, "Подтверждение",
        MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    public void Error(Exception exception) => MessageBox.Show(ActiveOwner, ErrorText(exception),
        "Агентство недвижимости", MessageBoxButton.OK, MessageBoxImage.Error);

    private static string ErrorText(Exception exception) => exception switch
    {
        Microsoft.EntityFrameworkCore.DbUpdateException => "Не удалось записать изменения. Данные не изменены.",
        Microsoft.Data.Sqlite.SqliteException => "Не удалось выполнить операцию с базой данных. Проверьте доступ к файлу базы и повторите попытку.",
        _ => exception.Message
    };
}
