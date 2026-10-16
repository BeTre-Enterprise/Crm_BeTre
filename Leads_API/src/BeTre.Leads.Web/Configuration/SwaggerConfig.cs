using System.Reflection;
using System.Net.Mime;
using BeTre.Leads.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace BeTre.Leads.Web.Configuration;

public static class SwaggerConfig
{
    public static IServiceCollection AddLeadsSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Crm_BeTre API",
                Version = "v1",
                Description = "API do Crm_BeTre — CRM comercial da BeTre (leads, pipeline, propostas e operação).",
                Contact = new OpenApiContact
                {
                    Name = "BeTre Tech",
                    Email = "contato@betre.com.br",
                    Url = new Uri("https://betre.com.br")
                }
            });

            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "Informe: Bearer {token}",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });

            options.OperationFilter<BearerSecurityOperationFilter>();
            options.OperationFilter<LeadsCreateRequestBodyOperationFilter>();
        });

        return services;
    }
}

internal sealed class LeadsCreateRequestBodyOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType?.Name != "LeadsController"
            || context.MethodInfo.Name != "Create")
        {
            return;
        }

        var schema = context.SchemaGenerator.GenerateSchema(typeof(LeadCreateRequest), context.SchemaRepository);
        operation.RequestBody = new OpenApiRequestBody
        {
            Required = true,
            Content =
            {
                [MediaTypeNames.Application.Json] = new OpenApiMediaType
                {
                    Schema = schema
                }
            }
        };
    }
}

internal sealed class BearerSecurityOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (IsAnonymous(context))
            return;

        operation.Security ??= new List<OpenApiSecurityRequirement>();
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            }] = Array.Empty<string>()
        });
    }

    private static bool IsAnonymous(OperationFilterContext context)
    {
        var path = context.ApiDescription.RelativePath;
        if (path is "health/live" or "health/ready")
            return true;

        var methodInfo = context.MethodInfo;
        return methodInfo.GetCustomAttributes(true).OfType<AllowAnonymousAttribute>().Any()
            || methodInfo.DeclaringType?.GetCustomAttributes(true).OfType<AllowAnonymousAttribute>().Any() == true;
    }
}
