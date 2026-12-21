using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace FinPulse.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class SwaggerExtension
    {
        internal static IServiceCollection AddSwaggerConfiguration(this IServiceCollection services)
        {
            services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();

            services.AddSwaggerGen(swagger =>
            {
                swagger.OperationFilter<SwaggerDefaultValues>();

                swagger.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "JWT Authorization header using the Bearer scheme.\r\n\r\n" +
                                  "Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\n" +
                                  "Example: \"Bearer 12345abcdef\""
                });

                swagger.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });

                var apiXml = Path.Combine(AppContext.BaseDirectory, "FinPulse.Api.xml");
                if (File.Exists(apiXml))
                {
                    swagger.IncludeXmlComments(apiXml, includeControllerXmlComments: true);
                }

                var appXml = Path.Combine(AppContext.BaseDirectory, "FinPulse.Application.xml");
                if (File.Exists(appXml))
                {
                    swagger.IncludeXmlComments(appXml);
                }
            });
            return services;
        }

        internal static WebApplication UseSwaggerConfiguration(this WebApplication app)
        {
            var swaggerEnabled = app.Environment.IsDevelopment()
                || app.Configuration.GetValue<bool>("Swagger:Enabled");

            if (!swaggerEnabled)
            {
                return app;
            }

            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
                foreach (var description in provider.ApiVersionDescriptions)
                {
                    options.SwaggerEndpoint(
                        $"/swagger/{description.GroupName}/swagger.json",
                        description.GroupName.ToUpperInvariant()
                    );
                }
            });
            return app;
        }
    }
}

