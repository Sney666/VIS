using System.Xml.Linq;
using System.Xml.Schema;

namespace RezervaceDAL.Xml;

/// <summary>
/// Správa XML úložiště včetně validace proti XSD schématu.
/// </summary>
public class XmlStorageContext
{
    private static readonly object FileLock = new();
    private readonly string _filePath;
    private readonly string _xsdSchemaPath;

    public XmlStorageContext(string filePath, string xsdSchemaPath)
    {
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        _xsdSchemaPath = xsdSchemaPath ?? throw new ArgumentNullException(nameof(xsdSchemaPath));
    }

    public XDocument LoadDocument()
    {
        lock (FileLock)
        {
            if (!File.Exists(_filePath))
                throw new FileNotFoundException($"XML úložiště nebylo nalezeno: {_filePath}");

            var doc = XDocument.Load(_filePath);
            if (!ValidateSchema(doc, out string error))
                throw new InvalidOperationException($"XML soubor neprošel XSD validací: {error}");

            return doc;
        }
    }

    public void SaveDocument(XDocument doc)
    {
        lock (FileLock)
        {
            if (!ValidateSchema(doc, out string error))
                throw new InvalidOperationException($"Zapisovaný XML dokument neprošel XSD validací: {error}");

            doc.Save(_filePath);
        }
    }

    public bool ValidateSchema(XDocument doc, out string errorMessage)
    {
        errorMessage = string.Empty;
        if (!File.Exists(_xsdSchemaPath))
            return true;

        var schemas = new XmlSchemaSet();
        schemas.Add("", _xsdSchemaPath);

        string? validationError = null;
        doc.Validate(schemas, (_, e) =>
        {
            validationError ??= e.Message;
        });

        if (validationError != null)
        {
            errorMessage = validationError;
            return false;
        }
        return true;
    }
}
