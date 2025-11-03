using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapPost("/run", async (HttpRequest req) =>
{
    using var reader = new StreamReader(req.Body);
    var code = await reader.ReadToEndAsync();

    var tempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    Directory.CreateDirectory(tempDir);
    var filePath = Path.Combine(tempDir, "script.py");
    await File.WriteAllTextAsync(filePath, code);

    try
    {
        var psi = new ProcessStartInfo
        {
            FileName = "docker",
            ArgumentList = {
                "run", "--rm",
                "-v", $"{tempDir}:/app",
                "-w", "/app",
                "python:3.11",
                "python", "script.py"
            },
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        var process = Process.Start(psi)!;
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        return Results.Json(new { success = process.ExitCode == 0, output, error });
    }
    finally
    {
        Directory.Delete(tempDir, true);
    }
});

app.Run();
