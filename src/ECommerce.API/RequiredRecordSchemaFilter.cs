using System.Reflection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ECommerce.API;

/// <summary>
/// Marks non-nullable properties of request and response contracts as required so the
/// OpenAPI contract matches the runtime validation and serialization behavior.
/// </summary>
public sealed class RequiredRecordSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema.Properties is null || schema.Properties.Count == 0) return;

        var nullability = new NullabilityInfoContext();
        schema.Required ??= new HashSet<string>();
        foreach (var property in context.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.PropertyType.IsValueType) continue;
            if (nullability.Create(property).ReadState != NullabilityState.NotNull) continue;
            var propertyName = schema.Properties.Keys.FirstOrDefault(name =>
                string.Equals(name, property.Name, StringComparison.OrdinalIgnoreCase));
            if (propertyName is not null) schema.Required.Add(propertyName);
        }
    }
}
