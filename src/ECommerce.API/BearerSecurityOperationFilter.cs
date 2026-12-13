using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ECommerce.API;

public sealed class BearerSecurityOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (!metadata.OfType<IAllowAnonymous>().Any() && metadata.OfType<IAuthorizeData>().Any())
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>()
            });
        }

        if (context.MethodInfo.Name == "Webhook")
        {
            operation.Summary = "Receive a verified Stripe payment event";
            operation.Description = "Accepts succeeded, payment-failed, and canceled events. Unknown PaymentIntent IDs are acknowledged; repeated deliveries are safe.";
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "Stripe-Signature",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Stripe signature used to verify the raw event body.",
                Schema = new OpenApiSchema
                {
                    Type = "string",
                    Example = new OpenApiString("t=1492774577,v1=5257a869e7ecebeda32affa62cdca3fa51cad7e77a0e56ff536d0ce8e108d8bd")
                }
            });
            operation.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Description = "Raw Stripe event JSON. The Stripe-Signature header is verified against the configured webhook secret.",
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/json"] = new()
                    {
                        Schema = new OpenApiSchema
                        {
                            Type = "object",
                            Required = new HashSet<string> { "type", "data" },
                            Properties = new Dictionary<string, OpenApiSchema>
                            {
                                ["id"] = new() { Type = "string", Description = "Stripe event identifier." },
                                ["type"] = new() { Type = "string", Example = new OpenApiString("payment_intent.succeeded") },
                                ["data"] = new() { Type = "object", Properties = new Dictionary<string, OpenApiSchema>
                                {
                                    ["object"] = new() { Type = "object", Properties = new Dictionary<string, OpenApiSchema>
                                    {
                                        ["id"] = new() { Type = "string", Example = new OpenApiString("pi_test") }
                                    } }
                                } }
                            }
                        }
                    }
                }
            };
        }
        else if (context.MethodInfo.Name == "CreateOrUpdate")
        {
            operation.Summary = "Create or update the authenticated caller's PaymentIntent";
            operation.Description = "Uses the caller's current basket and current catalog and delivery prices. The basket ID is derived from the bearer token.";
        }
        else if (context.MethodInfo.Name == "Create")
        {
            operation.Summary = "Create an order without payment (legacy checkout)";
            operation.Description = "Legacy path kept for compatibility: creates a pending order from the caller's basket and stores no PaymentIntent. Card checkout must use POST /api/payments, which reprices the basket, creates the payment-linked order, and clears the basket.";
        }
    }
}
