using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using static EstateAgency.Values;

namespace EstateAgency;

public sealed partial class MainViewModel : INotifyPropertyChanged
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    private const string All = "Все";
    private readonly AgencyService service;
    private readonly IAgencyDialogs dialogs;
    private AgencySnapshot data;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public List<Client> Clients { get; private set; } = [];
    public List<Property> Properties { get; private set; } = [];

    public string ClientSearch { get; set; } = "";
    public string ClientState { get; set; } = All;
    public string AddressSearch { get; set; } = "";
    public string PropertyType { get; set; } = All;
    public string Operation { get; set; } = All;
    public string PropertyState { get; set; } = All;
    public string MinPrice { get; set; } = "";
    public string MaxPrice { get; set; } = "";
    public string[] ClientStates { get; } = [All, "Активен", Archived];
    public string[] PropertyTypes { get; } = [All, .. Types];
    public string[] PropertyOperations { get; } = [All, .. Operations];
    public string[] PropertyStatusOptions { get; } = [All, .. PropertyStates];

    public ICommand AddClient { get; }
    public ICommand OpenClient { get; }
    public ICommand ChangeClient { get; }
    public ICommand ArchiveClient { get; }
    public ICommand RestoreClient { get; }
    public ICommand SearchClients { get; }
    public ICommand AddProperty { get; }
    public ICommand OpenProperty { get; }
    public ICommand ChangeProperty { get; }
    public ICommand ArchiveProperty { get; }
    public ICommand RestoreProperty { get; }
    public ICommand SearchProperties { get; }

    public MainViewModel(AgencyService service, IAgencyDialogs dialogs)
    {
        this.service = service;
        this.dialogs = dialogs;
        service.Initialize();
        data = service.Read();

        AddClient = Command(() => EditClient(null));
        OpenClient = Command<Client>(ViewClient);
        ChangeClient = Command<Client>(EditClient);
        ArchiveClient = Command<Client>(Archive, c => !c.Archived);
        RestoreClient = Command<Client>(c => Update(() => service.ToggleClientArchive(c.Id),
            "Клиент восстановлен."), c => c.Archived);
        SearchClients = Command(FilterClients);

        AddProperty = Command(() => EditProperty(null));
        OpenProperty = Command<Property>(ViewProperty);
        ChangeProperty = Command<Property>(EditProperty, p => p.Status == Available);
        ArchiveProperty = Command<Property>(Archive, p => p.Status == Available);
        RestoreProperty = Command<Property>(p => Update(() => service.TogglePropertyArchive(p.Id),
            "Объект восстановлен."), p => p.Status == Archived);
        SearchProperties = Command(FilterProperties);
        RefreshLists();
    }

    private ICommand Command(Action action) => new UiCommand(_ => Run(action), _ => true);

    private ICommand Command<T>(Action<T> action, Predicate<T>? allowed = null) =>
        new UiCommand(value =>
        {
            if (value is T item) Run(() => action(item));
        }, value => value is T item && (allowed == null || allowed(item)));

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception exception) { dialogs.Error(exception); }
    }

    private string status = "";
    public string Status
    {
        get => status;
        private set { status = value; Notify(nameof(Status)); }
    }

    private void Update(Action change, string message)
    {
        change();
        Status = message;
        try
        {
            data = service.Read();
            RefreshLists();
        }
        catch (Exception exception)
        {
            dialogs.Error(new InvalidOperationException($"Изменения сохранены. Список не обновился. {exception.Message}"));
        }
    }

    private void RefreshLists()
    {
        FilterClients();
        // Сохраняем результаты, пока пользователь вводит диапазон цен.
        if (TryPriceRange(out var min, out var max)) ShowProperties(min, max);
    }

    private void FilterClients()
    {
        var query = ClientSearch.Trim();
        var digits = Digits(query);
        Clients = data.Clients.Where(client => Includes(ClientState, ClientStatus(client))
            && (Contains(client.Name, query) || Contains(client.Phone, query)
                || (digits.Length > 0 && !query.Any(char.IsLetter) && Digits(client.Phone).Contains(digits))))
            .ToList();
        Notify(nameof(Clients));
    }

    private void FilterProperties()
    {
        if (!TryPriceRange(out var min, out var max))
            throw new InvalidOperationException("Цена: укажите допустимый диапазон.");
        ShowProperties(min, max);
    }

    private bool TryPriceRange(out decimal? min, out decimal? max)
    {
        min = Field.ParseNumber(MinPrice);
        max = Field.ParseNumber(MaxPrice);
        return (string.IsNullOrWhiteSpace(MinPrice) || min >= 0)
            && (string.IsNullOrWhiteSpace(MaxPrice) || max >= 0)
            && (!min.HasValue || !max.HasValue || min <= max);
    }

    private void ShowProperties(decimal? min, decimal? max)
    {
        Properties = data.Properties.Where(property => Contains(property.Address, AddressSearch.Trim())
            && Includes(PropertyType, property.Type) && Includes(Operation, property.Operation)
            && Includes(PropertyState, property.Status)
            && (!min.HasValue || property.Price >= min) && (!max.HasValue || property.Price <= max))
            .ToList();
        Notify(nameof(Properties));
    }

    private static bool Includes(string? filter, string value) =>
        string.IsNullOrEmpty(filter) || filter == All || filter == value;

    private static bool Contains(string value, string search) =>
        value.Contains(search, StringComparison.OrdinalIgnoreCase);

    private static string Digits(string value) => new(value.Where(char.IsDigit).ToArray());
    private static string ClientStatus(Client client) => client.ArchiveLabel;
    private static string Money(decimal value) => value.ToString("#,0.############################", Russian);
}
