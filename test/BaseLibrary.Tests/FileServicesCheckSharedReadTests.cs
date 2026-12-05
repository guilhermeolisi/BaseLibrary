using FluentAssertions;
using System.IO.Compression;
using System.Text;

namespace BaseLibrary.Tests;

/// <summary>
/// As conferencias de tipo de arquivo leem um arquivo que outro programa tem aberto para escrita (a planilha do work
/// aberta no Excel, E345) e continuam lancando com trava exclusiva.
/// </summary>
public class FileServicesCheckSharedReadTests : IDisposable
{
    // PNG 1x1 transparente.
    private const string PngBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=";

    private readonly string _tmpDir;
    private readonly FileServicesCheck _check = new();

    public FileServicesCheckSharedReadTests()
    {
        _tmpDir = Path.Combine(Path.GetTempPath(), "FileServicesCheckSharedReadTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tmpDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tmpDir))
            Directory.Delete(_tmpDir, true);
    }

    public static TheoryData<string, FileShare> SharedModes()
    {
        var data = new TheoryData<string, FileShare>();
        foreach (string kind in new[] { "Encoding", "Chars", "Image", "Zip" })
        {
            data.Add(kind, FileShare.ReadWrite);
            data.Add(kind, FileShare.Read);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(SharedModes))]
    public void Check_ShouldReadAFileThatAnotherProgramHasOpenForWriting(string kind, FileShare holderShare)
    {
        string path = CreateFile(kind);
        object? free = Run(kind, path);

        using var holder = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, holderShare);
        object? whileOpen = Run(kind, path);

        whileOpen.Should().Be(free);
        free.Should().NotBe(false).And.NotBeNull();
    }

    [Theory]
    [InlineData("Encoding")]
    [InlineData("Chars")]
    [InlineData("Image")]
    [InlineData("Zip")]
    public void Check_ShouldStillThrow_WhenAnotherProgramLocksTheFileExclusively(string kind)
    {
        string path = CreateFile(kind);

        using var holder = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Action act = () => Run(kind, path);

        act.Should().Throw<IOException>();
    }

    private object? Run(string kind, string path) => kind switch
    {
        "Encoding" => TextFileEncodingDetector.DetectTextFileEncoding(path),
        "Chars" => _check.CheckTextFileByChars(path),
        "Image" => _check.CheckImageFile(path),
        "Zip" => _check.CheckZipFile(path),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private string CreateFile(string kind)
    {
        string path;
        switch (kind)
        {
            case "Encoding":
            case "Chars":
                path = Path.Combine(_tmpDir, kind + ".xy");
                File.WriteAllText(path, "10 100\r\n11 120\r\n12 90\r\n", new UTF8Encoding(true));
                break;
            case "Image":
                path = Path.Combine(_tmpDir, "image.png");
                File.WriteAllBytes(path, Convert.FromBase64String(PngBase64));
                break;
            case "Zip":
                path = Path.Combine(_tmpDir, "Results.xlsx");
                using (ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create))
                {
                    ZipArchiveEntry entry = zip.CreateEntry("xl/workbook.xml");
                    using var writer = new StreamWriter(entry.Open());
                    writer.Write("<workbook/>");
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
        return path;
    }
}
