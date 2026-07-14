using System.Globalization;
using System.Text;

namespace SystemWMS.Services
{
    public static class PartLabelPdfGenerator
    {
        private const double PageWidth = 283.46;  // 100 mm
        private const double PageHeight = 170.08; // 60 mm

        private static readonly string[] Code128Patterns =
        {
            "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312",
            "132212", "221213", "221312", "231212", "112232", "122132", "122231", "113222",
            "123122", "123221", "223211", "221132", "221231", "213212", "223112", "312131",
            "311222", "321122", "321221", "312212", "322112", "322211", "212123", "212321",
            "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313",
            "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121",
            "313121", "211331", "231131", "213113", "213311", "213131", "311123", "311321",
            "331121", "312113", "312311", "332111", "314111", "221411", "431111", "111224",
            "111422", "121124", "121421", "141122", "141221", "112214", "112412", "122114",
            "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111",
            "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112",
            "421211", "212141", "214121", "412121", "111143", "111341", "131141", "114113",
            "114311", "411113", "411311", "113141", "114131", "311141", "411131", "211412",
            "211214", "211232", "2331112"
        };

        public static byte[] Generate(string partName, string sku, string? warehouseName, string? location)
        {
            var normalizedSku = sku.Trim();
            if (normalizedSku.Length == 0 || normalizedSku.Any(character => character is < ' ' or > '~'))
            {
                throw new ArgumentException("SKU musi zawierać znaki ASCII obsługiwane przez Code 128.", nameof(sku));
            }

            var displayName = ToPrintableAscii(partName);
            var displayWarehouse = ToPrintableAscii(warehouseName ?? "Magazyn nieprzypisany");
            var displayLocation = ToPrintableAscii(location ?? "Brak lokalizacji");

            var content = new StringBuilder();
            AddText(content, displayName, 16, 16, 145);
            AddText(content, $"SKU: {normalizedSku}", 10, 16, 126);
            AddText(content, $"{displayWarehouse} - {displayLocation}", 10, 16, 111);
            AddCode128(content, normalizedSku, 16, 42, PageWidth - 32, 55);

            var skuTextX = Math.Max(16, (PageWidth - normalizedSku.Length * 5.5) / 2);
            AddText(content, normalizedSku, 10, skuTextX, 25);

            return BuildPdf(content.ToString());
        }

        private static void AddText(StringBuilder content, string text, int fontSize, double x, double y)
        {
            content.Append("BT /F1 ")
                .Append(fontSize)
                .Append(" Tf ")
                .Append(Number(x))
                .Append(' ')
                .Append(Number(y))
                .Append(" Td (")
                .Append(EscapePdfText(text))
                .Append(") Tj ET\n");
        }

        private static void AddCode128(
            StringBuilder content,
            string value,
            double x,
            double y,
            double availableWidth,
            double height)
        {
            var codes = new List<int> { 104 };
            codes.AddRange(value.Select(character => character - 32));

            var checksum = 104;
            for (var index = 1; index < codes.Count; index++)
            {
                checksum += codes[index] * index;
            }

            codes.Add(checksum % 103);
            codes.Add(106);

            var moduleCount = codes.Sum(code => Code128Patterns[code].Sum(width => width - '0')) + 20;
            var moduleWidth = Math.Min(1.6, availableWidth / moduleCount);
            var currentX = x + 10 * moduleWidth;

            content.Append("q 0 0 0 rg\n");
            foreach (var code in codes)
            {
                var pattern = Code128Patterns[code];
                for (var index = 0; index < pattern.Length; index++)
                {
                    var width = (pattern[index] - '0') * moduleWidth;
                    if (index % 2 == 0)
                    {
                        content.Append(Number(currentX))
                            .Append(' ')
                            .Append(Number(y))
                            .Append(' ')
                            .Append(Number(width))
                            .Append(' ')
                            .Append(Number(height))
                            .Append(" re f\n");
                    }

                    currentX += width;
                }
            }

            content.Append("Q\n");
        }

        private static byte[] BuildPdf(string pageContent)
        {
            using var stream = new MemoryStream();
            var offsets = new List<long> { 0 };

            Write(stream, "%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");
            WriteObject(stream, offsets, 1, "<< /Type /Catalog /Pages 2 0 R >>");
            WriteObject(stream, offsets, 2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
            WriteObject(
                stream,
                offsets,
                3,
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Number(PageWidth)} {Number(PageHeight)}] " +
                "/Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>");
            WriteObject(stream, offsets, 4, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>");

            var contentBytes = Encoding.ASCII.GetBytes(pageContent);
            offsets.Add(stream.Position);
            Write(stream, $"5 0 obj\n<< /Length {contentBytes.Length} >>\nstream\n");
            stream.Write(contentBytes);
            Write(stream, "\nendstream\nendobj\n");

            var xrefOffset = stream.Position;
            Write(stream, "xref\n0 6\n0000000000 65535 f \n");
            for (var index = 1; index <= 5; index++)
            {
                Write(stream, $"{offsets[index]:D10} 00000 n \n");
            }

            Write(stream, $"trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF");
            return stream.ToArray();
        }

        private static void WriteObject(Stream stream, List<long> offsets, int objectNumber, string body)
        {
            offsets.Add(stream.Position);
            Write(stream, $"{objectNumber} 0 obj\n{body}\nendobj\n");
        }

        private static void Write(Stream stream, string value)
        {
            var bytes = Encoding.Latin1.GetBytes(value);
            stream.Write(bytes);
        }

        private static string EscapePdfText(string value) =>
            value.Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("(", "\\(", StringComparison.Ordinal)
                .Replace(")", "\\)", StringComparison.Ordinal);

        private static string ToPrintableAscii(string value)
        {
            var replacements = new Dictionary<char, char>
            {
                ['ą'] = 'a', ['ć'] = 'c', ['ę'] = 'e', ['ł'] = 'l', ['ń'] = 'n',
                ['ó'] = 'o', ['ś'] = 's', ['ź'] = 'z', ['ż'] = 'z',
                ['Ą'] = 'A', ['Ć'] = 'C', ['Ę'] = 'E', ['Ł'] = 'L', ['Ń'] = 'N',
                ['Ó'] = 'O', ['Ś'] = 'S', ['Ź'] = 'Z', ['Ż'] = 'Z'
            };

            var normalized = value.Normalize(NormalizationForm.FormD);
            var result = new StringBuilder(normalized.Length);
            foreach (var character in normalized)
            {
                if (replacements.TryGetValue(character, out var replacement))
                {
                    result.Append(replacement);
                }
                else if (character <= 127
                    && CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                {
                    result.Append(character);
                }
            }

            return result.ToString().Normalize(NormalizationForm.FormC);
        }

        private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
