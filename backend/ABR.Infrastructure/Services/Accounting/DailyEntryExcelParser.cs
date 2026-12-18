using System.Globalization;
using ABR.Infrastructure.Formatting;
using ClosedXML.Excel;

namespace ABR.Infrastructure.Services.Accounting;

internal sealed class ParsedDailyEntryImportRow
{
    public int RowNumber { get; set; }
    public DateOnly EntryDate { get; set; }
    public string EntryType { get; set; } = string.Empty;
    public string MainLedgerName { get; set; } = string.Empty;
    public string SubLedgerName { get; set; } = string.Empty;
    public string Sub2LedgerName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Amount { get; set; }
}

internal static class DailyEntryExcelParser
{
    private static readonly string[] RequiredHeaders =
    [
        "DATE", "MAIN", "SUB", "SUB-2", "REMARK", "CREDIT", "DEBIT"
    ];

    public static (IReadOnlyList<ParsedDailyEntryImportRow> ValidRows, IReadOnlyList<(int RowNumber, string Message)> RowErrors)
        ParseImport(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var ws = workbook.Worksheets.First();
        var headerRow = FindHeaderRow(ws);
        if (headerRow is null)
            throw new InvalidOperationException("Header row not found. Expected a row starting with DATE.");

        var headerMap = BuildHeaderMap(ws, headerRow.Value);
        ValidateHeaders(headerMap);

        var validRows = new List<ParsedDailyEntryImportRow>();
        var errors = new List<(int RowNumber, string Message)>();
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? headerRow.Value;

        for (var row = headerRow.Value + 1; row <= lastRow; row++)
        {
            if (IsEmptyRow(ws, row, headerMap))
                continue;

            // Skip label/spacer rows with no CREDIT or DEBIT amount
            var creditPreview = ParseAmount(ws.Cell(row, headerMap["CREDIT"]));
            var debitPreview = ParseAmount(ws.Cell(row, headerMap["DEBIT"]));
            if (creditPreview <= 0 && debitPreview <= 0)
                continue;

            var rowResult = ParseDataRow(ws, row, headerMap);
            if (rowResult.Error is not null)
                errors.Add((row, rowResult.Error));
            else if (rowResult.Row is not null)
                validRows.Add(rowResult.Row);
        }

        if (validRows.Count == 0 && errors.Count == 0)
            throw new InvalidOperationException("No data rows found below the header row.");

        return (validRows, errors);
    }

    public static byte[] BuildSampleWorkbook()
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Import");
        ws.Cell(1, 1).Value = "Daily Entry Import Template";
        ws.Range(1, 1, 1, 8).Merge().Style.Font.SetBold();

        var headers = new[] { "DATE", "MAIN", "SUB", "SUB-2", "REMARK", "CREDIT", "DEBIT", "BALANCE" };
        for (var i = 0; i < headers.Length; i++)
            ws.Cell(2, i + 1).Value = headers[i];

        StyleHeaderRow(ws, 2);

        // CREDIT = Aavak (receipt)
        ws.Cell(3, 1).Value = "01-Feb-26";
        ws.Cell(3, 2).Value = "UNN";
        ws.Cell(3, 3).Value = "PARTH";
        ws.Cell(3, 4).Value = "General";
        ws.Cell(3, 5).Value = "1 ST INS PETE";
        ws.Cell(3, 6).Value = 100.000m;
        ws.Cell(3, 7).Value = string.Empty;

        // DEBIT = Javak (payment)
        ws.Cell(4, 1).Value = "01-Feb-26";
        ws.Cell(4, 2).Value = "INT";
        ws.Cell(4, 3).Value = "PARTH";
        ws.Cell(4, 4).Value = "General";
        ws.Cell(4, 5).Value = "1% 6 MONTH MATE";
        ws.Cell(4, 6).Value = string.Empty;
        ws.Cell(4, 7).Value = 100.000m;

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public static byte[] BuildExportWorkbook(IReadOnlyList<LedgerExportRow> rows)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Ledger");
        var headers = new[] { "DATE", "MAIN", "SUB", "SUB-2", "REMARK", "CREDIT", "DEBIT", "BALANCE" };
        for (var i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];
        StyleHeaderRow(ws, 1);

        var rowNum = 2;
        decimal balance = 0;
        foreach (var row in rows)
        {
            // CREDIT = aavak (receipt), DEBIT = javak (payment)
            var credit = row.EntryType == "aavak" ? row.Amount : 0m;
            var debit = row.EntryType == "javak" ? row.Amount : 0m;
            balance += credit - debit;

            ws.Cell(rowNum, 1).Value = row.EntryDate.ToString("dd-MMM-yy", CultureInfo.InvariantCulture);
            ws.Cell(rowNum, 2).Value = row.MainLedgerName;
            ws.Cell(rowNum, 3).Value = row.SubLedgerName;
            ws.Cell(rowNum, 4).Value = row.Sub2LedgerName;
            ws.Cell(rowNum, 5).Value = row.Description ?? string.Empty;
            ws.Cell(rowNum, 6).Value = credit > 0 ? DisplayAmountFormatter.Scale(credit) : string.Empty;
            ws.Cell(rowNum, 7).Value = debit > 0 ? DisplayAmountFormatter.Scale(debit) : string.Empty;
            ws.Cell(rowNum, 8).Value = DisplayAmountFormatter.Scale(balance);
            ws.Cell(rowNum, 6).Style.NumberFormat.Format = "0.#####";
            ws.Cell(rowNum, 7).Style.NumberFormat.Format = "0.#####";
            ws.Cell(rowNum, 8).Style.NumberFormat.Format = "0.#####";
            rowNum++;
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static int? FindHeaderRow(IXLWorksheet ws)
    {
        var lastRow = Math.Min(ws.LastRowUsed()?.RowNumber() ?? 20, 20);
        for (var row = 1; row <= lastRow; row++)
        {
            var first = ws.Cell(row, 1).GetString().Trim();
            if (string.Equals(first, "DATE", StringComparison.OrdinalIgnoreCase))
                return row;
        }

        return null;
    }

    private static Dictionary<string, int> BuildHeaderMap(IXLWorksheet ws, int headerRow)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 12;
        for (var col = 1; col <= lastCol; col++)
        {
            var header = NormalizeHeader(ws.Cell(headerRow, col).GetString());
            if (string.IsNullOrWhiteSpace(header))
                continue;
            map[header] = col;
        }

        return map;
    }

    private static string NormalizeHeader(string header)
    {
        var h = header.Trim();
        if (string.Equals(h, "SUB2", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(h, "SUB 2", StringComparison.OrdinalIgnoreCase))
            return "SUB-2";
        if (string.Equals(h, "CR", StringComparison.OrdinalIgnoreCase))
            return "CREDIT";
        if (string.Equals(h, "DR", StringComparison.OrdinalIgnoreCase))
            return "DEBIT";
        return h;
    }

    private static void ValidateHeaders(Dictionary<string, int> headerMap)
    {
        if (headerMap.ContainsKey("CLOSE"))
            throw new InvalidOperationException("CLOSE column is no longer supported. Use: DATE, MAIN, SUB, SUB-2, REMARK, CREDIT, DEBIT.");

        foreach (var required in RequiredHeaders)
        {
            if (!headerMap.ContainsKey(required))
                throw new InvalidOperationException($"Missing required column: {required}.");
        }

        if (!headerMap.TryGetValue("DATE", out var dateCol) || dateCol != 1)
            throw new InvalidOperationException("DATE must be the first column.");
    }

    private static bool IsEmptyRow(IXLWorksheet ws, int row, Dictionary<string, int> headerMap)
    {
        foreach (var key in RequiredHeaders)
        {
            if (!headerMap.TryGetValue(key, out var col))
                continue;
            if (!string.IsNullOrWhiteSpace(ws.Cell(row, col).GetString()))
                return false;
            if (ws.Cell(row, col).TryGetValue<decimal>(out var num) && num != 0)
                return false;
        }

        return true;
    }

    private static (ParsedDailyEntryImportRow? Row, string? Error) ParseDataRow(IXLWorksheet ws, int row, Dictionary<string, int> headerMap)
    {
        if (!TryParseDate(ws.Cell(row, headerMap["DATE"]), out var entryDate))
            return (null, "Invalid DATE.");

        var main = ws.Cell(row, headerMap["MAIN"]).GetString().Trim();
        if (string.IsNullOrWhiteSpace(main))
            return (null, "MAIN is required.");

        var sub = ws.Cell(row, headerMap["SUB"]).GetString().Trim();
        if (string.IsNullOrWhiteSpace(sub))
            sub = "General";

        // Blank SUB-2 is allowed (optional); do not default to General
        var sub2 = ws.Cell(row, headerMap["SUB-2"]).GetString().Trim();

        var remark = ws.Cell(row, headerMap["REMARK"]).GetString().Trim();
        if (remark.Length > 200)
            remark = remark[..200];

        var credit = ParseAmount(ws.Cell(row, headerMap["CREDIT"]));
        var debit = ParseAmount(ws.Cell(row, headerMap["DEBIT"]));

        if (credit > 0 && debit > 0)
            return (null, "Only one of CREDIT or DEBIT may have a value.");
        if (credit <= 0 && debit <= 0)
            return (null, "Either CREDIT or DEBIT must be greater than zero.");

        // CREDIT = aavak (receipt), DEBIT = javak (payment)
        // Sheet amounts are display-scaled (÷1000); store full rupees.
        string entryType;
        decimal scaledAmount;
        if (credit > 0)
        {
            entryType = "aavak";
            scaledAmount = credit;
        }
        else
        {
            entryType = "javak";
            scaledAmount = debit;
        }

        return (new ParsedDailyEntryImportRow
        {
            RowNumber = row,
            EntryDate = entryDate,
            EntryType = entryType,
            MainLedgerName = main,
            SubLedgerName = sub,
            Sub2LedgerName = sub2,
            Description = string.IsNullOrWhiteSpace(remark) ? null : remark,
            Amount = Math.Round(DisplayAmountFormatter.Unscale(scaledAmount), 2, MidpointRounding.AwayFromZero)
        }, null);
    }

    private static bool TryParseDate(IXLCell cell, out DateOnly date)
    {
        if (cell.DataType == XLDataType.DateTime)
        {
            date = DateOnly.FromDateTime(cell.GetDateTime());
            return true;
        }

        if (cell.TryGetValue<DateTime>(out var dt))
        {
            date = DateOnly.FromDateTime(dt);
            return true;
        }

        if (cell.TryGetValue<double>(out var serial) && serial > 0)
        {
            try
            {
                date = DateOnly.FromDateTime(DateTime.FromOADate(serial));
                return true;
            }
            catch
            {
                // fall through
            }
        }

        var candidates = new[]
        {
            cell.GetString().Trim(),
            cell.GetFormattedString().Trim()
        };

        string[] formats =
        [
            "dd-MMM-yy", "d-MMM-yy", "dd-MMM-yyyy", "d-MMM-yyyy",
            "dd-MM-yyyy", "d-M-yyyy", "dd/MM/yyyy", "d/M/yyyy",
            "dd/MM/yy", "d/M/yy", "dd-MM-yy", "d-M-yy",
            "dd.MM.yyyy", "d.M.yyyy", "dd.MM.yy", "d.M.yy",
            "yyyy-MM-dd", "yyyy/MM/dd",
            "MM/dd/yyyy", "M/d/yyyy", "MM/dd/yy", "M/d/yy"
        ];

        var cultures = new[]
        {
            CultureInfo.InvariantCulture,
            CultureInfo.GetCultureInfo("en-IN"),
            CultureInfo.GetCultureInfo("en-GB")
        };

        foreach (var text in candidates)
        {
            if (string.IsNullOrWhiteSpace(text))
                continue;

            foreach (var culture in cultures)
            {
                if (DateOnly.TryParseExact(text, formats, culture, DateTimeStyles.AllowWhiteSpaces, out date))
                    return true;
                if (DateOnly.TryParse(text, culture, DateTimeStyles.AllowWhiteSpaces, out date))
                    return true;
                if (DateTime.TryParse(text, culture, DateTimeStyles.AllowWhiteSpaces, out var parsedDt))
                {
                    date = DateOnly.FromDateTime(parsedDt);
                    return true;
                }
            }
        }

        date = default;
        return false;
    }

    private static decimal ParseAmount(IXLCell cell)
    {
        if (cell.TryGetValue<decimal>(out var value))
            return value;
        if (cell.TryGetValue<double>(out var d))
            return (decimal)d;

        var text = cell.GetString().Trim().Replace(",", string.Empty);
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m;
    }

    private static void StyleHeaderRow(IXLWorksheet ws, int row)
    {
        var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 8;
        var range = ws.Range(row, 1, row, lastCol);
        range.Style.Font.SetBold();
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0F4F8");
    }
}

internal sealed class LedgerExportRow
{
    public DateOnly EntryDate { get; set; }
    public string EntryType { get; set; } = string.Empty;
    public string MainLedgerName { get; set; } = string.Empty;
    public string SubLedgerName { get; set; } = string.Empty;
    public string Sub2LedgerName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Amount { get; set; }
}
