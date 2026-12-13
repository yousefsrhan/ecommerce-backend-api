using ECommerce.Infrastructure;
using ECommerce.Application.Catalog;
using ECommerce.API.Caching;
using ECommerce.API.Identity;
using ECommerce.Application.Payments;
using ECommerce.Application.Baskets;
using ECommerce.Application.Persistence;
using ECommerce.Infrastructure.Payments;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPaymentService>(services => new PaymentService(
    services.GetRequiredService<IUnitOfWork>(), services.GetRequiredService<IBasketRepository>(),
    services.GetRequiredService<IPaymentGateway>(), services.GetRequiredService<Microsoft.Extensions.Options.IOptions<StripeSettings>>().Value.Currency));
var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
var signingKey = jwt.GetSigningKey();
builder.Services.AddSingleton(jwt);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = jwt.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = signingKey,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddAutoMapper(configuration => configuration.AddProfile<CatalogMappingProfile>());
builder.Services.AddTransient<PictureUrlResolver>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Supply a validated JWT bearer token."
    });
    options.OperationFilter<ECommerce.API.BearerSecurityOperationFilter>();
    // Surface C# nullability so required request fields are not documented as optional.
    options.SupportNonNullableReferenceTypes();
    options.SchemaFilter<ECommerce.API.RequiredRecordSchemaFilter>();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
