using Microsoft.EntityFrameworkCore;
using System.IO;
using static EstateAgency.Values;

namespace EstateAgency;

public record AgencySnapshot(List<Client> Clients, List<Property> Properties);

public sealed partial class AgencyService(string? databasePath = null)
{
    private AgencyDb Connect() => new(databasePath);

    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath ?? AgencyDb.DefaultPath))!);
        using var db = Connect();
        db.Database.Migrate();
    }

    public AgencySnapshot Read()
    {
        using var db = Connect();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTrackingWithIdentityResolution;
        return new(
            db.Clients.OrderBy(c => c.Name).ToList(),
            db.Properties.Include(p => p.Owner).OrderByDescending(p => p.Id).ToList());
    }

    public void SaveClient(int id, string name, string phone, string role, string? note) => Write(db =>
    {
        name = Required(name, "Имя / наименование");
        phone = Required(phone, "Телефон");
        Check(Roles.Contains(role), "Роль: выберите значение.");
        var client = id == 0 ? new Client() : Find(db.Clients, id);
        if (client.Role != role && id != 0)
        {
            Check(!db.Properties.Any(p => p.OwnerId == id), "Роль: клиент указан собственником объекта.");
        }

        client.Name = name;
        client.Phone = phone;
        client.Role = role;
        client.Note = note?.Trim();
        if (id == 0) db.Clients.Add(client);
    });

    public void ToggleClientArchive(int id) => Write(db =>
    {
        var client = Find(db.Clients, id);
        client.Archived = !client.Archived;
    });

    public void SaveProperty(int id, int ownerId, string type, string operation, string district,
        string address, decimal area, decimal price) => Write(db =>
    {
        ValidateCriteria(type, operation, district, price, "Цена");
        address = Required(address, "Адрес");
        Positive(area, "Площадь");
        var property = id == 0 ? new Property() : Find(db.Properties, id);
        var owner = Find(db.Clients, ownerId);
        Check(owner.Role == Owner && (!owner.Archived || property.OwnerId == ownerId),
            "Собственник: выберите действующего собственника.");
        Check(property.Status == Available, "Редактирование доступно для объектов со статусом «Доступен».");

        property.OwnerId = ownerId;
        property.Type = type;
        property.Operation = operation;
        property.District = district.Trim();
        property.Address = address;
        property.Area = area;
        property.Price = price;
        if (id == 0) db.Properties.Add(property);
    });

    public void TogglePropertyArchive(int id) => Write(db =>
    {
        var property = Find(db.Properties, id);
        if (property.Status == Archived)
        {
            property.Status = property.StatusBeforeArchive ?? Available;
            property.StatusBeforeArchive = null;
        }
        else
        {
            property.StatusBeforeArchive = property.Status;
            property.Status = Archived;
        }
    });

    private void Write(Action<AgencyDb> change)
    {
        using var db = Connect();
        using var transaction = db.Database.BeginTransaction();
        change(db);
        db.SaveChanges();
        transaction.Commit();
    }

    private static T Find<T>(DbSet<T> set, int id) where T : class =>
        set.Find(id) ?? throw new InvalidOperationException("Связанная запись не найдена.");

    private static void ValidateCriteria(string type, string operation, string district, decimal amount, string label)
    {
        Check(Types.Contains(type), "Тип недвижимости: выберите значение.");
        Check(Operations.Contains(operation), "Вид операции: выберите значение.");
        Required(district, "Район");
        Positive(amount, label);
    }

    private static string Required(string text, string label)
    {
        Check(!string.IsNullOrWhiteSpace(text), $"{label}: заполните поле.");
        return text.Trim();
    }

    private static void Positive(decimal value, string label) =>
        Check(value > 0, $"{label}: укажите значение больше нуля.");

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
