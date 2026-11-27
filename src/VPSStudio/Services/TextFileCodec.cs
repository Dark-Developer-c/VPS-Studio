using System.Text;

namespace VPSStudio.Services;

public sealed record DecodedText(string Text, Encoding Encoding, string NewLine, bool HasBom);

public static class TextFileCodec
{
    public static DecodedText Decode(byte[] bytes)
    {
        Encoding encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        var offset = 0;
        var hasBom = false;

        // UTF-32 BOMs must be checked before UTF-16 because UTF-32 LE begins with FF FE.
        if (bytes.AsSpan().StartsWith(new byte[] { 0x00, 0x00, 0xFE, 0xFF }))
        {
            encoding = new UTF32Encoding(bigEndian: true, byteOrderMark: true, throwOnInvalidCharacters: true);
            offset = 4;
            hasBom = true;
        }
        else if (bytes.AsSpan().StartsWith(Encoding.UTF32.GetPreamble()))
        {
            encoding = new UTF32Encoding(bigEndian: false, byteOrderMark: true, throwOnInvalidCharacters: true);
            offset = Encoding.UTF32.GetPreamble().Length;
            hasBom = true;
        }
        else if (bytes.AsSpan().StartsWith(Encoding.UTF8.GetPreamble()))
        {
            encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true);
            offset = Encoding.UTF8.GetPreamble().Length;
            hasBom = true;
        }
        else if (bytes.AsSpan().StartsWith(Encoding.BigEndianUnicode.GetPreamble()))
        {
            encoding = new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true);
            offset = Encoding.BigEndianUnicode.GetPreamble().Length;
            hasBom = true;
        }
        else if (bytes.AsSpan().StartsWith(Encoding.Unicode.GetPreamble()))
        {
            encoding = new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true);
            offset = Encoding.Unicode.GetPreamble().Length;
            hasBom = true;
        }

        // A NUL byte without a recognized Unicode BOM is a strong signal of binary data.
        if (!hasBom && bytes.AsSpan().Contains((byte)0))
            throw new InvalidDataException("This file looks like binary data and cannot be opened in the text editor.");

        string text;
        try
        {
            text = encoding.GetString(bytes, offset, bytes.Length - offset);
        }
        catch (DecoderFallbackException)
        {
            if (hasBom)
                throw new InvalidDataException("The file contains invalid byte sequences for its detected Unicode encoding.");
            encoding = Encoding.Latin1;
            text = encoding.GetString(bytes);
        }

        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n"
            : text.Contains('\r') ? "\r" : "\n";
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return new DecodedText(text, encoding, newline, hasBom);
    }

    public static byte[] Encode(string text, Encoding encoding, string newline, bool hasBom)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        if (newline != "\n")
            normalized = normalized.Replace("\n", newline, StringComparison.Ordinal);

        var body = encoding.GetBytes(normalized);
        if (!hasBom)
            return body;

        var preamble = encoding.GetPreamble();
        if (preamble.Length == 0)
            return body;

        var result = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
        return result;
    }
}
