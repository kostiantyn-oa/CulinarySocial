using CulinarySocial.Application.Common.Options;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Api.Startup;

internal static class UploadsStaticFiles
{
    /// <summary>Типова папка — «uploads» у корені проєкту Api (вона в .gitignore).</summary>
    public static void AddFileStorageOptions(this WebApplicationBuilder builder)
        => builder.Services.AddOptions<StorageOptions>()
            .Bind(builder.Configuration.GetSection(StorageOptions.SectionName))
            .PostConfigure(o =>
            {
                if (string.IsNullOrWhiteSpace(o.LocalRootPath))
                {
                    o.LocalRootPath = Path.Combine(builder.Environment.ContentRootPath, "uploads");
                }
            });

    /// <summary>
    /// Роздача завантажених файлів за /uploads/…. Імена — унікальні Guid, файл ніколи не змінюється,
    /// тому браузер може кешувати його на рік (immutable).
    /// </summary>
    public static void UseUploadsStaticFiles(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<StorageOptions>>().Value;
        Directory.CreateDirectory(options.LocalRootPath);

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(options.LocalRootPath),
            RequestPath = options.PublicBaseUrl.TrimEnd('/'),
            OnPrepareResponse = context =>
            {
                var headers = context.Context.Response.Headers;
                headers.CacheControl = "public, max-age=31536000, immutable";
                headers.XContentTypeOptions = "nosniff";
            },
        });
    }
}
