using NJsonSchema;
using NJsonSchema.Generation;

namespace ShopLite.Api.Common;

/// <summary>
/// Marks every non-nullable property as "required" in the OpenAPI document.
/// </summary>
/// <remarks>
/// By default NSwag leaves all properties optional, so the TypeScript client generated from the document
/// would have <c>name?: string</c> and need a null check everywhere. The C# types already say what can be
/// null (<c>string</c> or <c>string?</c>); this copies that into the document.
/// </remarks>
public sealed class RequiredPropertiesSchemaProcessor : ISchemaProcessor
{
    public void Process(SchemaProcessorContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var property in context.Schema.Properties.Values)
        {
            if (!property.IsNullable(SchemaType.OpenApi3))
            {
                property.IsRequired = true;
            }
        }
    }
}
