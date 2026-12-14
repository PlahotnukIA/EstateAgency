using System.Globalization;
using static EstateAgency.Values;

namespace EstateAgency;

public sealed partial class MainViewModel
{
    private static Field Choice(string label, string[] options, string? selected = null) =>
        new(label, selected, FieldKind.Choice, options);
    private static Field Lookup(string label, IEnumerable<Option> source, int? selected = null)
    {
        var options = source.ToArray();
        return new(label, options.SingleOrDefault(o => o.Id == selected), FieldKind.Choice, options);
    }
    private static Field Link(string label, string text, Action open) => new(label, text, openLink: open);
    private static string ClientLabel(Client c) => $"№{c.Id} · {c.Name} · {c.Phone}{(c.Archived ? " · В архиве" : "")}";
    private void EditClient(Client? client)
    {
        var name = new Field("Имя / наименование", client?.Name);
        var phone = new Field("Телефон", client?.Phone);
        var role = Choice("Роль", Roles, client?.Role);
        var note = new Field("Заметка", client?.Note);
        dialogs.Show(client == null ? "Новый клиент" : $"Редактирование клиента №{client.Id}", "Сохранить",
            () => Update(() => service.SaveClient(client?.Id ?? 0, name.Text, phone.Text, role.Text, note.Text),
                "Карточка клиента сохранена."), name, phone, role, note);
    }

    private void ViewClient(Client c) => dialogs.Show($"Клиент №{c.Id}", "", null,
        new("Имя / наименование", c.Name), new("Телефон", c.Phone), new("Роль", c.Role),
        new("Статус", ClientStatus(c)), new("Заметка", c.Note));

    private void Archive(Client client)
    {
        if (dialogs.Confirm($"Архивировать клиента «{client.Name}»?"))
            Update(() => service.ToggleClientArchive(client.Id), "Клиент перемещён в архив.");
    }

    private void EditProperty(Property? property)
    {
        var owners = data.Clients.Where(c => c.Role == Owner && (!c.Archived || c.Id == property?.OwnerId))
            .Select(c => new Option(c.Id, ClientLabel(c))).ToArray();
        if (owners.Length == 0) throw new InvalidOperationException("Собственник: добавьте клиента с ролью «Собственник» в разделе «Клиенты».");
        var owner = Lookup("Собственник", owners, property?.OwnerId);
        var type = Choice("Тип недвижимости", Types, property?.Type);
        var operation = Choice("Вид операции", Operations, property?.Operation);
        var district = new Field("Район", property?.District);
        var address = new Field("Адрес", property?.Address);
        var area = new Field("Площадь, м²", property is null ? "" : Money(property.Area));
        var price = new Field("Цена, ₽", property is null ? "" : Money(property.Price));
        dialogs.Show(property == null ? "Новый объект" : $"Редактирование объекта №{property.Id}", "Сохранить",
            () => Update(() => service.SaveProperty(property?.Id ?? 0, owner.Id, type.Text, operation.Text,
                district.Text, address.Text, area.Number(), price.Number()), "Карточка объекта сохранена."),
            type, operation, district, address, area, price, owner);
    }

    private void ViewProperty(Property p) => dialogs.Show($"Объект №{p.Id}", "", null,
        new("Тип недвижимости", p.Type), new("Вид операции", p.Operation), new("Район", p.District),
        new("Адрес", p.Address), new("Площадь, м²", Money(p.Area)), new("Цена, ₽", Money(p.Price)),
        new("Статус", p.Status), Link("Собственник", ClientLabel(p.Owner), () => ViewClient(p.Owner)));

    private void Archive(Property property)
    {
        if (dialogs.Confirm($"Архивировать объект «{property.Address}»?"))
            Update(() => service.TogglePropertyArchive(property.Id), "Объект перемещён в архив.");
    }
}
