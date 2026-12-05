using BaseLibrary.Text;
using FileTypeChecker;
using FileTypeChecker.Abstracts;
using FileTypeChecker.Extensions;
using System.IO.Compression;
using System.Text;

namespace BaseLibrary;

public class FileServicesCheck : IFileServicesCheck
{
    public bool CheckZipFile(string path)
    {
        try
        {
            using (var stream = SharedReadStream.Open(path))
            using (var zipFile = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                var entries = zipFile.Entries;
                return true;
            }
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
    public bool CheckTextFileByChars(string filePath)
    {
        //https://stackoverflow.com/questions/4744890/c-sharp-check-if-file-is-text-based
        if (!File.Exists(filePath))
            return false;
        const int charsToCheck = 8000;
        const char nulChar = '\0';

        int nulCount = 0;

        using (var streamReader = new StreamReader(SharedReadStream.Open(filePath)))
        {
            for (var i = 0; i < charsToCheck; i++)
            {
                if (streamReader.EndOfStream)
                    return true;

#if DEBUG
                var char1 = streamReader.Read();
                var char2 = (char)char1;
                if (char2 == nulChar)
#else
                if ((char)streamReader.Read() == nulChar)
#endif

                {

                    nulCount++;

                    if (nulCount >= 1) //verificar quantos characteres diferentes consecutivos devem ser consideraods um binário
                        return false;
                }
                else
                {
                    nulCount = 0;
                }
            }
        }

        return true;
    }
    public bool CheckTextFileByEncoding(string filePath)
    {
        if (!File.Exists(filePath))
            return false;
        var result = TextFileEncodingDetector.DetectTextFileEncoding(filePath);

        return result is not null;
    }
    public Encoding? DetectTextFileEncoding(string filePath)
    {
        if (!File.Exists(filePath))
            return null;
        var result = TextFileEncodingDetector.DetectTextFileEncoding(filePath);

        return result;
    }
    public Encoding? DetectTextFileEncodingGOS(string filePath)
    {
        if (!File.Exists(filePath))
            return null;
        Encoding? result = null;
        List<EncodingInfo> encondings = [];
        foreach (var info in Encoding.GetEncodings())
        {
            string text = File.ReadAllText(filePath, info.GetEncoding());
            if (string.IsNullOrWhiteSpace(text))
            {
                result = Encoding.UTF8;
                break;
            }
            if ((text.ContainsLetter() || text.ContainsDigit()) && !text.Contains('�'))
            {
                encondings.Add(info);
            }
        }
        if (result is null && encondings.Count > 0)
        {
            long lastLetterDigit = 0;
            (long count, bool hasCaratere)[] infoTemp = new (long count, bool hasCaratere)[encondings.Count];
            for (int i = 0; i < encondings.Count; i++)
            {
                string text = File.ReadAllText(filePath, encondings[i].GetEncoding());

                long count = text.CountLetterAndDigit();

                if (count >= lastLetterDigit)
                {
                    lastLetterDigit = count;
                    infoTemp[i] = (count, text.Contains('±'));
                }
            }
            var max = infoTemp.Max(x => x.count);
            var has = infoTemp.Any(x => x.hasCaratere);
            for (int i = 0; i < infoTemp.Length; i++)
            {
                if (infoTemp[i].count == max && (!has || infoTemp[i].hasCaratere))
                {
                    result = encondings[i].GetEncoding();
                    break;
                }
            }
        }

        return result;
    }
    public bool CheckTextFile(string filePath)
    {
        return CheckTextFileByEncoding(filePath) || CheckTextFileByChars(filePath);
    }
    public bool CheckImageFile(string path)
    {
        try
        {
            using (var fileStream = SharedReadStream.Open(path))
            {
                var isRecognizableType = FileTypeValidator.IsTypeRecognizable(fileStream);
#if DEBUG
                if (Path.GetExtension(path).Equals(".svg", StringComparison.InvariantCultureIgnoreCase))
                {
                    // Do something specific for SVG files
                }
#endif

                if (!isRecognizableType)
                {
                    // Do something ...
                    return false;
                }

                IFileType fileType = FileTypeValidator.GetFileType(fileStream);
                return fileStream.IsImage();
                //Console.WriteLine("Type Name: {0}", fileType.Name);
                //Console.WriteLine("Type Extension: {0}", fileType.Extension);
                //Console.WriteLine("Is Image?: {0}", fileStream.IsImage());
                //Console.WriteLine("Is Bitmap?: {0}", fileStream.Is<Bitmap>());
            }
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
