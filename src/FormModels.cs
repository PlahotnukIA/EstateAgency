using System.Globalization;

namespace EstateAgency;

public record Option(int Id, string Label)
{
    public override string ToString() => Label;
}

public enum FieldKind { Text, Choice, Date }

public sealed class Field(string label, object? value = null, FieldKind kind = FieldKind.Text,
    IEnumerable<object>? options = null, Action? openLink = null)
{
    public string Label { get; } = label;
    public object? Value { get; private set; } = value;
    public FieldKind Kind { get; } = kind;
    public IEnumerable<object>? Options { get; } = options;
    public Action? OpenLink { get; } = openLink;
    public Func<object?>? Read { get; set; }
    public void Capture() => Value = Read?.Invoke();
    public string Text => Value as string ?? "";
    public int Id => (Value as Option)?.Id
        ?? throw new InvalidOperationException($"{Label}: выберите запись.");
    public DateTime Date => Value as DateTime?
        ?? throw new InvalidOperationException($"{Label}: укажите дату.");

    public decimal Number() => ParseNumber(Text)
        ?? throw new InvalidOperationException($"{Label}: введите число, например 1250,50.");

    public static decimal? ParseNumber(string text)
    {
        var normalized = text.Trim().Replace(" ", "").Replace("\u00A0", "").Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var number) ? number : null;
    }
}

public interface IAgencyDialogs
{
    void Show(string title, string submitLabel, Action? submit, params Field[] fields);
    bool Confirm(string message);
    void Error(Exception exception);
}

