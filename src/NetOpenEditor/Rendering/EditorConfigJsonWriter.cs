using System.Text.Json;
using NetOpenEditor.Columns;
using NetOpenEditor.Options;
using NetOpenEditor.Runtime;

namespace NetOpenEditor.Rendering;

public static class EditorConfigJsonWriter
{
    public static void Write<TLine>(
        Utf8JsonWriter writer,
        EditorOptions<TLine> options,
        EditorRenderContext context,
        IReadOnlyDictionary<string, string> locale)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(locale);

        writer.WriteStartObject();
        writer.WriteString("id", options.Id);
        writer.WriteString("prefix", context.NamePrefix);
        writer.WriteNumber("minRows", options.MinRows);
        writer.WriteBoolean("allowAdd", options.AllowAdd);
        writer.WriteBoolean("allowDelete", options.AllowDelete);
        writer.WriteBoolean("allowDuplicate", options.AllowDuplicate);

        writer.WritePropertyName("locale");
        writer.WriteStartObject();
        foreach (var (key, value) in locale) writer.WriteString(key, value);
        writer.WriteEndObject();

        writer.WritePropertyName("columns");
        writer.WriteStartArray();
        foreach (var column in options.Columns)
        {
            if (IsDropped(column, context)) continue;
            var kind = EffectiveKind(column, context);
            writer.WriteStartObject();
            writer.WriteString("field", column.Field);
            writer.WriteString("kind", KindName(kind));
            writer.WriteString("header", column.Header);
            writer.WriteBoolean("required", column.Required);
            writer.WriteNumber("decimals", column.Decimals);
            if (column.Min is { } min) writer.WriteNumber("min", min);
            if (column.Max is { } max) writer.WriteNumber("max", max);
            writer.WriteBoolean("total", column.Total);
            if (column.Adornment) writer.WriteBoolean("adornment", true);
            if (column.Editable) writer.WriteBoolean("editable", true);
            if (column.ReadOnly) writer.WriteBoolean("readOnly", true);
            writer.WriteString("align", column.Align switch { CellAlign.End => "end", CellAlign.Center => "center", _ => "start" });
            if (column.WidthCss is null) writer.WriteNull("width"); else writer.WriteString("width", column.WidthCss);
            if (column.Placeholder is null) writer.WriteNull("placeholder"); else writer.WriteString("placeholder", column.Placeholder);

            // The client maps a pasted label or value onto an option; without them the raw text stays in the row.
            if (kind == EditorKind.Select)
            {
                var selectOptions = column.OptionsFactory is { } factory && context.Services is { } services ? factory(services) : column.Options;
                writer.WritePropertyName("options");
                writer.WriteStartArray();
                foreach (var option in selectOptions)
                {
                    writer.WriteStartObject();
                    writer.WriteString("value", option.Value);
                    writer.WriteString("label", option.Label);
                    writer.WriteEndObject();
                }
                writer.WriteEndArray();
            }

            if (column.Lookup is { } lookup)
            {
                writer.WritePropertyName("lookup");
                writer.WriteStartObject();
                writer.WriteString("url", lookup.Url);
                writer.WriteString("term", lookup.TermParameter);
                writer.WriteString("value", lookup.ValueField);
                writer.WriteString("label", lookup.LabelField);
                writer.WritePropertyName("display");
                writer.WriteStartArray();
                foreach (var field in lookup.DisplayFields) writer.WriteStringValue(field);
                writer.WriteEndArray();
                writer.WriteNumber("minLength", lookup.MinLength);
                writer.WriteNumber("debounce", lookup.DebounceMs);
                writer.WritePropertyName("companions");
                writer.WriteStartObject();
                foreach (var (posted, json) in lookup.Companions) writer.WriteString(posted, json);
                writer.WriteEndObject();
                writer.WritePropertyName("params");
                writer.WriteStartObject();
                foreach (var (name, selector) in lookup.Params) writer.WriteString(name, selector);
                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            if (column.Suggest is { } suggest)
            {
                writer.WritePropertyName("suggest");
                writer.WriteStartObject();
                writer.WriteString("url", suggest.Url);
                writer.WriteString("term", suggest.TermParameter);
                writer.WriteString("label", suggest.LabelField);
                writer.WritePropertyName("display");
                writer.WriteStartArray();
                foreach (var field in suggest.DisplayFields) writer.WriteStringValue(field);
                writer.WriteEndArray();
                writer.WriteNumber("minLength", suggest.MinLength);
                writer.WriteNumber("debounce", suggest.DebounceMs);
                writer.WritePropertyName("params");
                writer.WriteStartObject();
                foreach (var (name, selector) in suggest.Params) writer.WriteString(name, selector);
                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    public static void WriteErrors(Utf8JsonWriter writer, IReadOnlyDictionary<string, string[]> errors)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(errors);

        writer.WriteStartObject();
        foreach (var (key, messages) in errors)
        {
            writer.WritePropertyName(key);
            writer.WriteStartArray();
            foreach (var message in messages) writer.WriteStringValue(message);
            writer.WriteEndArray();
        }

        writer.WriteEndObject();
    }

    /// <summary>A column listed in <see cref="EditorRenderContext.HiddenColumns"/> renders as Hidden; computed columns cannot be hidden that way.</summary>
    public static EditorKind EffectiveKind<TLine>(EditorColumn<TLine> column, EditorRenderContext context) =>
        context.HiddenColumns.Contains(column.Field) && column.Kind != EditorKind.Computed ? EditorKind.Hidden : column.Kind;

    /// <summary>
    /// A computed column named in hide-columns leaves the view altogether. "Hidden" elsewhere means
    /// "posted without a cell", and a computed column is never posted, so there is nothing to keep.
    /// </summary>
    public static bool IsDropped<TLine>(EditorColumn<TLine> column, EditorRenderContext context) =>
        column.Kind == EditorKind.Computed && context.HiddenColumns.Contains(column.Field);

    public static string KindName(EditorKind kind) => kind switch
    {
        EditorKind.Text => "text",
        EditorKind.Integer => "integer",
        EditorKind.Decimal => "decimal",
        EditorKind.Date => "date",
        EditorKind.Select => "select",
        EditorKind.Lookup => "lookup",
        EditorKind.Suggest => "suggest",
        EditorKind.Toggle => "toggle",
        EditorKind.ReadOnly => "readonly",
        EditorKind.Computed => "computed",
        EditorKind.Hidden => "hidden",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
