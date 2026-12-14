using System.Windows;

namespace EstateAgency;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += Start;
    }

    private void Start(object sender, RoutedEventArgs e)
    {
        try
        {
            DataContext = new MainViewModel(new AgencyService(), new DialogService(this));
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, $"Не удалось открыть базу данных.\n{exception.Message}",
                "Агентство недвижимости", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }
}
