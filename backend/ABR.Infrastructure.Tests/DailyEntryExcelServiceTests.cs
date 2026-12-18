using ABR.Application.DTOs.Accounting;
using ABR.Application.Interfaces;
using ABR.Domain.Entities;
using ABR.Infrastructure.Persistence;
using ABR.Infrastructure.Services.Accounting;
using ABR.Infrastructure.Services.MasterData;
using ClosedXML.Excel;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace ABR.Infrastructure.Tests;

public class DailyEntryExcelServiceTests
{
    [Fact]
    public void ParseImport_AcceptsValidSampleFormat()
    {
        var bytes = DailyEntryExcelParser.BuildSampleWorkbook();
        using var stream = new MemoryStream(bytes);

        var (validRows, errors) = DailyEntryExcelParser.ParseImport(stream);

        Assert.Equal(2, validRows.Count);
        Assert.Empty(errors);
        Assert.Equal("aavak", validRows[0].EntryType);
        Assert.Equal("javak", validRows[1].EntryType);
        Assert.Equal(100_000m, validRows[0].Amount);
        Assert.Equal(100_000m, validRows[1].Amount);
        Assert.Equal("General", validRows[0].Sub2LedgerName);
    }

    [Fact]
    public void ParseImport_RejectsCloseColumn()
    {
        var bytes = BuildWorkbook(ws =>
        {
            WriteHeaders(ws, 1, "DATE", "CLOSE", "MAIN", "SUB", "SUB-2", "REMARK", "CREDIT", "DEBIT");
            ws.Cell(2, 1).Value = "01-02-2026";
            ws.Cell(2, 3).Value = "UNN";
            ws.Cell(2, 7).Value = 100m;
        });

        using var stream = new MemoryStream(bytes);
        var ex = Assert.Throws<InvalidOperationException>(() => DailyEntryExcelParser.ParseImport(stream));
        Assert.Contains("CLOSE", ex.Message);
    }

    [Fact]
    public void ParseImport_RowWithBothCreditAndDebitFails()
    {
        var bytes = BuildWorkbook(ws =>
        {
            WriteHeaders(ws, 1);
            ws.Cell(2, 1).Value = "01-02-2026";
            ws.Cell(2, 2).Value = "UNN";
            ws.Cell(2, 3).Value = "PARTH";
            ws.Cell(2, 4).Value = "General";
            ws.Cell(2, 6).Value = 100m;
            ws.Cell(2, 7).Value = 50m;
        });

        using var stream = new MemoryStream(bytes);
        var (_, errors) = DailyEntryExcelParser.ParseImport(stream);

        Assert.Single(errors);
        Assert.Contains("CREDIT or DEBIT", errors[0].Message);
    }

    [Fact]
    public void ParseImport_SkipsBlankAmountRows()
    {
        var bytes = BuildWorkbook(ws =>
        {
            WriteHeaders(ws, 1);
            ws.Cell(2, 1).Value = "01-02-2026";
            ws.Cell(2, 2).Value = "UNN";
            ws.Cell(2, 3).Value = "PARTH";
            // no CREDIT/DEBIT — skipped
            ws.Cell(3, 1).Value = "02/02/26";
            ws.Cell(3, 2).Value = "INT";
            ws.Cell(3, 6).Value = 50m; // CREDIT = aavak
        });

        using var stream = new MemoryStream(bytes);
        var (validRows, errors) = DailyEntryExcelParser.ParseImport(stream);

        Assert.Empty(errors);
        Assert.Single(validRows);
        Assert.Equal(new DateOnly(2026, 2, 2), validRows[0].EntryDate);
        Assert.Equal(50_000m, validRows[0].Amount);
        Assert.Equal("aavak", validRows[0].EntryType);
    }

    [Fact]
    public void ParseImport_BlankSub2AndLongRemark()
    {
        var longRemark = new string('x', 250);
        var bytes = BuildWorkbook(ws =>
        {
            WriteHeaders(ws, 1);
            ws.Cell(2, 1).Value = "01-Feb-26";
            ws.Cell(2, 2).Value = "UNN";
            ws.Cell(2, 3).Value = "PARTH";
            ws.Cell(2, 4).Value = string.Empty; // blank SUB-2
            ws.Cell(2, 5).Value = longRemark;
            ws.Cell(2, 6).Value = 25m; // CREDIT = aavak
        });

        using var stream = new MemoryStream(bytes);
        var (validRows, errors) = DailyEntryExcelParser.ParseImport(stream);

        Assert.Empty(errors);
        Assert.Single(validRows);
        Assert.Equal(string.Empty, validRows[0].Sub2LedgerName);
        Assert.Equal(200, validRows[0].Description!.Length);
        Assert.Equal(25_000m, validRows[0].Amount);
        Assert.Equal("aavak", validRows[0].EntryType);
    }

    [Fact]
    public void ParseImport_UnscalesSheetAmountToStoredRupees()
    {
        var bytes = BuildWorkbook(ws =>
        {
            WriteHeaders(ws, 1);
            ws.Cell(2, 1).Value = "01-Feb-26";
            ws.Cell(2, 2).Value = "UNN";
            ws.Cell(2, 3).Value = "PARTH";
            ws.Cell(2, 6).Value = 111.681m; // display-scaled CREDIT = aavak
        });

        using var stream = new MemoryStream(bytes);
        var (validRows, errors) = DailyEntryExcelParser.ParseImport(stream);

        Assert.Empty(errors);
        Assert.Single(validRows);
        Assert.Equal(111_681m, validRows[0].Amount);
        Assert.Equal("aavak", validRows[0].EntryType);
    }

    [Fact]
    public async Task ImportAsync_AutoCreatesMainSubAndSub2Ledgers()
    {
        await using var context = TestDbContextFactory.Create();
        var siteId = Guid.NewGuid();
        context.Sites.Add(new Site { Id = siteId, SiteName = "Test", IsActive = true });
        await context.SaveChangesAsync();

        var bytes = BuildWorkbook(ws =>
        {
            WriteHeaders(ws, 1);
            ws.Cell(2, 1).Value = "01-02-2026";
            ws.Cell(2, 2).Value = "UNN";
            ws.Cell(2, 3).Value = "PARTH";
            ws.Cell(2, 4).Value = "DASTAVEJ";
            ws.Cell(2, 6).Value = 100m; // CREDIT = aavak
        });

        var service = CreateExcelService(context);
        using var stream = new MemoryStream(bytes);
        var result = await service.ImportAsync(siteId, stream, null);

        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Single(context.MainLedgers.Where(m => m.SiteId == siteId));
        Assert.Single(context.SubLedgers);
        Assert.Contains(context.Sub2Ledgers, s => s.LedgerName == "DASTAVEJ");
        Assert.Single(context.DailyEntries);
    }

    [Fact]
    public async Task ImportAsync_BlankSub2LeavesNull()
    {
        await using var context = TestDbContextFactory.Create();
        var siteId = Guid.NewGuid();
        context.Sites.Add(new Site { Id = siteId, SiteName = "Test", IsActive = true });
        await context.SaveChangesAsync();

        var bytes = BuildWorkbook(ws =>
        {
            WriteHeaders(ws, 1);
            ws.Cell(2, 1).Value = "01-02-2026";
            ws.Cell(2, 2).Value = "UNN";
            ws.Cell(2, 3).Value = "PARTH";
            // blank SUB-2
            ws.Cell(2, 6).Value = 100m; // CREDIT = aavak
        });

        var service = CreateExcelService(context);
        using var stream = new MemoryStream(bytes);
        var result = await service.ImportAsync(siteId, stream, null);

        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(0, result.FailedCount);
        var entry = Assert.Single(context.DailyEntries);
        Assert.Equal("aavak", entry.EntryType);
        Assert.Null(entry.Sub2LedgerId);
        // Creating a Sub still seeds a General Sub-2, but entry itself has no Sub-2
        Assert.Contains(context.Sub2Ledgers, s => s.LedgerName == "General");
    }

    [Fact]
    public async Task ExportLedgerExcel_ComputesRunningBalance()
    {
        await using var context = TestDbContextFactory.Create();
        var siteId = Guid.NewGuid();
        var site = new Site { Id = siteId, SiteName = "Test", IsActive = true };
        var main = new MainLedger { SiteId = siteId, LedgerName = "UNN" };
        var sub = new SubLedger { MainLedger = main, LedgerName = "PARTH" };
        var sub2 = new Sub2Ledger { SubLedger = sub, LedgerName = "General" };
        context.Sites.Add(site);
        context.MainLedgers.Add(main);
        context.SubLedgers.Add(sub);
        context.Sub2Ledgers.Add(sub2);
        context.DailyEntries.AddRange(
            new DailyEntry
            {
                SiteId = siteId,
                EntryType = "aavak",
                EntryDate = new DateOnly(2026, 2, 1),
                MainLedger = main,
                SubLedger = sub,
                Sub2Ledger = sub2,
                Amount = 100m,
                CashBank = "Cash"
            },
            new DailyEntry
            {
                SiteId = siteId,
                EntryType = "javak",
                EntryDate = new DateOnly(2026, 2, 1),
                MainLedger = main,
                SubLedger = sub,
                Sub2Ledger = sub2,
                Amount = 100m,
                CashBank = "Cash"
            });
        await context.SaveChangesAsync();

        var service = CreateExcelService(context);
        var file = await service.ExportLedgerExcelAsync(new DailyEntryLedgerExportRequestDto { SiteId = siteId });

        using var workbook = new XLWorkbook(new MemoryStream(file.Content));
        var ws = workbook.Worksheet(1);
        // CREDIT = aavak, DEBIT = javak; BALANCE = credit - debit
        Assert.Equal(0.1m, ws.Cell(2, 6).GetValue<decimal>());
        Assert.Equal(string.Empty, ws.Cell(2, 7).GetFormattedString().Trim());
        Assert.Equal(0.1m, ws.Cell(2, 8).GetValue<decimal>());
        Assert.Equal(string.Empty, ws.Cell(3, 6).GetFormattedString().Trim());
        Assert.Equal(0.1m, ws.Cell(3, 7).GetValue<decimal>());
        Assert.Equal(0m, ws.Cell(3, 8).GetValue<decimal>());
    }

    private static DailyEntryExcelService CreateExcelService(AbrDbContext context)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var mainService = new MainLedgerService(context, cache);
        var subService = new SubLedgerService(context);
        var sub2Service = new Sub2LedgerService(context);
        var audit = new Mock<IAuditLogService>();
        return new DailyEntryExcelService(context, mainService, subService, sub2Service, audit.Object);
    }

    private static void WriteHeaders(IXLWorksheet ws, int row, params string[] headers)
    {
        for (var i = 0; i < headers.Length; i++)
            ws.Cell(row, i + 1).Value = headers[i];
    }

    private static void WriteHeaders(IXLWorksheet ws, int row)
        => WriteHeaders(ws, row, "DATE", "MAIN", "SUB", "SUB-2", "REMARK", "CREDIT", "DEBIT", "BALANCE");

    private static byte[] BuildWorkbook(Action<IXLWorksheet> configure)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Import");
        configure(ws);
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}
