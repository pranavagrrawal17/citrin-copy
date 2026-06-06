using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace Citrine.API.Controllers;

/// <summary>
/// Serves profile images stored in the company server's wwwroot/profileuploads folder.
/// 
/// Strategy:
/// 1. First try to serve the file from the local wwwroot/profileuploads folder
///    (works when this API is deployed on the same server as the company ERP).
/// 2. If not found locally, proxy the request to the company server's HTTP endpoint.
/// </summary>
[Route("profileuploads")]
[ApiController]
public class ProfileImageController : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;
    private static readonly HttpClient _httpClient = new HttpClient(new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    })
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    public ProfileImageController(IWebHostEnvironment env, IConfiguration config)
    {
        _env = env;
        _config = config;
    }

    [HttpGet("{fileName}")]
    public async Task<IActionResult> GetProfileImage(string fileName)
    {
        // Security: only allow image file extensions, no path traversal
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains("..") || fileName.Contains("/") || fileName.Contains("\\"))
            return BadRequest("Invalid file name.");

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif" && ext != ".webp")
            return BadRequest("Unsupported file type.");

        var contentType = ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

        // --- Strategy 1: Serve from local filesystem ---
        // Try multiple paths to handle different deployment configurations
        var pathsToTry = new List<string>
        {
            // Standard ASP.NET Core wwwroot
            Path.Combine(_env.WebRootPath, "profileuploads", fileName),
            // One level up (common IIS deployment pattern)
            Path.Combine(Path.GetDirectoryName(_env.WebRootPath) ?? "", "wwwroot", "profileuploads", fileName),
        };

        // On Windows, also try common IIS drive paths
        if (OperatingSystem.IsWindows())
        {
            foreach (var drive in new[] { "C", "D", "E" })
            {
                pathsToTry.Add($@"{drive}:\inetpub\wwwroot\profileuploads\{fileName}");
                pathsToTry.Add($@"{drive}:\wwwroot\profileuploads\{fileName}");
            }
        }

        foreach (var tryPath in pathsToTry)
        {
            if (!string.IsNullOrEmpty(tryPath) && System.IO.File.Exists(tryPath))
            {
                var fileBytes = await System.IO.File.ReadAllBytesAsync(tryPath);
                Response.Headers["Cache-Control"] = "public, max-age=86400";
                return File(fileBytes, contentType);
            }
        }

        // --- Strategy 2: Proxy from company server HTTP (fast timeout) ---
        var baseUrl = _config["CompanyServer:ProfileImageBaseUrl"];
        if (!string.IsNullOrEmpty(baseUrl))
        {
            var remoteUrl = $"{baseUrl.TrimEnd('/')}/profileuploads/{fileName}";
            try
            {
                using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(3));
                var response = await _httpClient.GetAsync(remoteUrl, cts.Token);
                if (response.IsSuccessStatusCode)
                {
                    var bytes = await response.Content.ReadAsByteArrayAsync(cts.Token);
                    if (bytes.Length > 100) // Real image, not an error page
                    {
                        Response.Headers["X-Image-Source"] = "proxy";
                        Response.Headers["Cache-Control"] = "public, max-age=86400";
                        return File(bytes, contentType);
                    }
                }
            }
            catch
            {
                // Proxy unavailable - fall through to placeholder
            }
        }

        // --- Fallback: SVG avatar placeholder ---
        var svgPlaceholder = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 100 100"" width=""100"" height=""100"">
  <circle cx=""50"" cy=""50"" r=""50"" fill=""#4f46e5""/>
  <circle cx=""50"" cy=""38"" r=""18"" fill=""rgba(255,255,255,0.85)""/>
  <ellipse cx=""50"" cy=""85"" rx=""28"" ry=""22"" fill=""rgba(255,255,255,0.85)""/>
</svg>";
        Response.Headers["Cache-Control"] = "public, max-age=3600";
        return Content(svgPlaceholder, "image/svg+xml");
    }
}
