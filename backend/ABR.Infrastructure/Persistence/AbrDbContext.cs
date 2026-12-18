using ABR.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ABR.Infrastructure.Persistence;

public class AbrDbContext : DbContext
{
    public AbrDbContext(DbContextOptions<AbrDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<AppRole> AppRoles => Set<AppRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserSiteAccess> UserSiteAccesses => Set<UserSiteAccess>();
    public DbSet<DeviceLicense> DeviceLicenses => Set<DeviceLicense>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Wing> Wings => Set<Wing>();
    public DbSet<Flat> Flats => Set<Flat>();
    public DbSet<MainLedger> MainLedgers => Set<MainLedger>();
    public DbSet<SubLedger> SubLedgers => Set<SubLedger>();
    public DbSet<Sub2Ledger> Sub2Ledgers => Set<Sub2Ledger>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<Broker> Brokers => Set<Broker>();
    public DbSet<Condition> Conditions => Set<Condition>();
    public DbSet<ConditionItem> ConditionItems => Set<ConditionItem>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingInstallment> BookingInstallments => Set<BookingInstallment>();
    public DbSet<DailyEntry> DailyEntries => Set<DailyEntry>();
    public DbSet<JournalVoucher> JournalVouchers => Set<JournalVoucher>();
    public DbSet<JournalVoucherLine> JournalVoucherLines => Set<JournalVoucherLine>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<VyajParty> VyajParties => Set<VyajParty>();
    public DbSet<VyajEntry> VyajEntries => Set<VyajEntry>();
    public DbSet<VyajPayment> VyajPayments => Set<VyajPayment>();
    public DbSet<VyajRateBasisOption> VyajRateBasisOptions => Set<VyajRateBasisOption>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("pgcrypto");

        ConfigureUser(modelBuilder);
        ConfigureAppRole(modelBuilder);
        ConfigureRolePermission(modelBuilder);
        ConfigureUserSiteAccess(modelBuilder);
        ConfigureDeviceLicense(modelBuilder);
        ConfigureSite(modelBuilder);
        ConfigureWing(modelBuilder);
        ConfigureFlat(modelBuilder);
        ConfigureMainLedger(modelBuilder);
        ConfigureSubLedger(modelBuilder);
        ConfigureSub2Ledger(modelBuilder);
        ConfigureBankAccount(modelBuilder);
        ConfigureBroker(modelBuilder);
        ConfigureCondition(modelBuilder);
        ConfigureConditionItem(modelBuilder);
        ConfigureBooking(modelBuilder);
        ConfigureBookingInstallment(modelBuilder);
        ConfigureDailyEntry(modelBuilder);
        ConfigureJournalVoucher(modelBuilder);
        ConfigureVyaj(modelBuilder);
        ConfigureUserNotification(modelBuilder);
        ConfigureAuditLog(modelBuilder);
        ConfigureRefreshToken(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<ABR.Domain.Common.BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.Id == Guid.Empty)
                    entry.Entity.Id = Guid.NewGuid();
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<User>();
        entity.ToTable("users");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.Username).HasColumnName("username").HasMaxLength(100).IsRequired();
        entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(200).IsRequired();
        entity.Property(e => e.PasswordHash).HasColumnName("password_hash").IsRequired();
        entity.Property(e => e.RoleId).HasColumnName("role_id");
        entity.Property(e => e.Role).HasColumnName("role").HasMaxLength(50).IsRequired();
        entity.Property(e => e.IsActive).HasColumnName("is_active");
        entity.Property(e => e.FailedAttempts).HasColumnName("failed_attempts");
        entity.Property(e => e.LockedUntil).HasColumnName("locked_until");
        entity.Property(e => e.LastLoginAt).HasColumnName("last_login_at");
        entity.Property(e => e.ForcePasswordChange).HasColumnName("force_password_change");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.AppRole).WithMany(r => r.Users).HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(e => e.Username).IsUnique();
    }

    private static void ConfigureAppRole(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AppRole>();
        entity.ToTable("app_roles");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(500);
        entity.Property(e => e.IsSystem).HasColumnName("is_system");
        entity.Property(e => e.IsDeleted).HasColumnName("is_deleted");
        entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasIndex(e => e.Name).IsUnique();
    }

    private static void ConfigureRolePermission(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<RolePermission>();
        entity.ToTable("role_permissions");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.RoleId).HasColumnName("role_id");
        entity.Property(e => e.ModuleKey).HasColumnName("module_key").HasMaxLength(50).IsRequired();
        entity.Property(e => e.CanView).HasColumnName("can_view");
        entity.Property(e => e.CanManage).HasColumnName("can_manage");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Role).WithMany(r => r.Permissions).HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(e => new { e.RoleId, e.ModuleKey }).IsUnique();
    }

    private static void ConfigureUserSiteAccess(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<UserSiteAccess>();
        entity.ToTable("user_site_access");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.UserId).HasColumnName("user_id");
        entity.Property(e => e.SiteId).HasColumnName("site_id");
        entity.Property(e => e.CanRead).HasColumnName("can_read");
        entity.Property(e => e.CanWrite).HasColumnName("can_write");
        entity.Property(e => e.CanDelete).HasColumnName("can_delete");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.User).WithMany(u => u.SiteAccesses).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(e => e.Site).WithMany(s => s.UserAccesses).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureDeviceLicense(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<DeviceLicense>();
        entity.ToTable("device_licenses");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.DeviceName).HasColumnName("device_name").HasMaxLength(200).IsRequired();
        entity.Property(e => e.FingerprintHash).HasColumnName("fingerprint_hash").HasMaxLength(128).IsRequired();
        entity.Property(e => e.IsActive).HasColumnName("is_active");
        entity.Property(e => e.LastVerifiedAt).HasColumnName("last_verified_at");
        entity.Property(e => e.AuthorizedById).HasColumnName("authorized_by");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.AuthorizedBy).WithMany(u => u.AuthorizedDevices).HasForeignKey(e => e.AuthorizedById).OnDelete(DeleteBehavior.SetNull);
        entity.HasIndex(e => e.FingerprintHash);
    }

    private static void ConfigureSite(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Site>();
        entity.ToTable("sites");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.SiteName).HasColumnName("site_name").HasMaxLength(200).IsRequired();
        entity.Property(e => e.StartDate).HasColumnName("start_date");
        entity.Property(e => e.Address).HasColumnName("address");
        entity.Property(e => e.IsActive).HasColumnName("is_active");
        entity.Property(e => e.IsSandbox).HasColumnName("is_sandbox");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
    }

    private static void ConfigureWing(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Wing>();
        entity.ToTable("wings");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.SiteId).HasColumnName("site_id");
        entity.Property(e => e.WingName).HasColumnName("wing_name").HasMaxLength(50).IsRequired();
        entity.Property(e => e.Floors).HasColumnName("floors");
        entity.Property(e => e.FlatsPerFloor).HasColumnName("flats_per_floor");
        entity.Property(e => e.Shops).HasColumnName("shops");
        entity.Property(e => e.IsBungalow).HasColumnName("is_bungalow");
        entity.Property(e => e.IsPlot).HasColumnName("is_plot");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Site).WithMany(s => s.Wings).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureFlat(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Flat>();
        entity.ToTable("flats");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.WingId).HasColumnName("wing_id");
        entity.Property(e => e.FlatNo).HasColumnName("flat_no").HasMaxLength(20).IsRequired();
        entity.Property(e => e.Sqft).HasColumnName("sqft").HasColumnType("decimal(15,2)");
        entity.Property(e => e.FlatType).HasColumnName("flat_type");
        entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(20);
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Wing).WithMany(w => w.Flats).HasForeignKey(e => e.WingId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(e => new { e.WingId, e.FlatNo }).IsUnique();
        entity.HasIndex(e => new { e.WingId, e.Status });
    }

    private static void ConfigureMainLedger(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<MainLedger>();
        entity.ToTable("main_ledgers");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.SiteId).HasColumnName("site_id");
        entity.Property(e => e.LedgerName).HasColumnName("ledger_name").HasMaxLength(200).IsRequired();
        entity.Property(e => e.Description).HasColumnName("description");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Site).WithMany(s => s.MainLedgers).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureSubLedger(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SubLedger>();
        entity.ToTable("sub_ledgers");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.MainLedgerId).HasColumnName("main_ledger_id");
        entity.Property(e => e.LedgerName).HasColumnName("ledger_name").HasMaxLength(200).IsRequired();
        entity.Property(e => e.FlatId).HasColumnName("flat_id");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.MainLedger).WithMany(m => m.SubLedgers).HasForeignKey(e => e.MainLedgerId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(e => e.Flat).WithMany(f => f.SubLedgers).HasForeignKey(e => e.FlatId).OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureSub2Ledger(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Sub2Ledger>();
        entity.ToTable("sub2_ledgers");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.SubLedgerId).HasColumnName("sub_ledger_id");
        entity.Property(e => e.LedgerName).HasColumnName("ledger_name").HasMaxLength(200).IsRequired();
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.SubLedger).WithMany(s => s.Sub2Ledgers).HasForeignKey(e => e.SubLedgerId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(e => new { e.SubLedgerId, e.LedgerName });
    }

    private static void ConfigureBankAccount(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<BankAccount>();
        entity.ToTable("bank_accounts");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.SiteId).HasColumnName("site_id");
        entity.Property(e => e.BankName).HasColumnName("bank_name").HasMaxLength(200).IsRequired();
        entity.Property(e => e.AccountNo).HasColumnName("account_no").HasMaxLength(50).IsRequired();
        entity.Property(e => e.IfscCode).HasColumnName("ifsc_code");
        entity.Property(e => e.Branch).HasColumnName("branch");
        entity.Property(e => e.OpeningBalance).HasColumnName("opening_balance").HasColumnType("decimal(15,2)");
        entity.Property(e => e.IsActive).HasColumnName("is_active");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Site).WithMany(s => s.BankAccounts).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureBroker(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Broker>();
        entity.ToTable("brokers");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.SiteId).HasColumnName("site_id");
        entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        entity.Property(e => e.ContactNo).HasColumnName("contact_no");
        entity.Property(e => e.ContactNo2).HasColumnName("contact_no_2");
        entity.Property(e => e.Address).HasColumnName("address");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Site).WithMany(s => s.Brokers).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCondition(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Condition>();
        entity.ToTable("conditions");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.SiteId).HasColumnName("site_id");
        entity.Property(e => e.ConditionName).HasColumnName("condition_name").HasMaxLength(200).IsRequired();
        entity.Property(e => e.ConditionType).HasColumnName("condition_type").HasMaxLength(20);
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Site).WithMany(s => s.Conditions).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureConditionItem(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ConditionItem>();
        entity.ToTable("condition_items");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.ConditionId).HasColumnName("condition_id");
        entity.Property(e => e.MilestoneName).HasColumnName("milestone_name").HasMaxLength(200).IsRequired();
        entity.Property(e => e.Percentage).HasColumnName("percentage").HasColumnType("decimal(15,2)");
        entity.Property(e => e.Amount).HasColumnName("amount").HasColumnType("decimal(15,2)");
        entity.Property(e => e.DueAfterDays).HasColumnName("due_after_days");
        entity.Property(e => e.SortOrder).HasColumnName("sort_order");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Condition).WithMany(c => c.Items).HasForeignKey(e => e.ConditionId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureBooking(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Booking>();
        entity.ToTable("bookings");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.FlatId).HasColumnName("flat_id");
        entity.Property(e => e.MemberSubLedgerId).HasColumnName("member_sub_ledger_id");
        entity.Property(e => e.BrokerId).HasColumnName("broker_id");
        entity.Property(e => e.ConditionId).HasColumnName("condition_id");
        entity.Property(e => e.BookingDate).HasColumnName("booking_date");
        entity.Property(e => e.CustomerContact).HasColumnName("customer_contact");
        entity.Property(e => e.Sqft).HasColumnName("sqft").HasColumnType("decimal(15,2)");
        entity.Property(e => e.Rate).HasColumnName("rate").HasColumnType("decimal(15,2)");
        entity.Property(e => e.TotalPrice).HasColumnName("total_price").HasColumnType("decimal(15,2)");
        entity.Property(e => e.BrokeragePct).HasColumnName("brokerage_pct").HasColumnType("decimal(15,2)");
        entity.Property(e => e.BrokerageAmount).HasColumnName("brokerage_amount").HasColumnType("decimal(15,2)");
        entity.Property(e => e.CustomerType).HasColumnName("customer_type");
        entity.Property(e => e.IsArjaMarjaSell).HasColumnName("is_arja_marja_sell");
        entity.Property(e => e.Status).HasColumnName("status");
        entity.Property(e => e.CancelDate).HasColumnName("cancel_date");
        entity.Property(e => e.DastavejDate).HasColumnName("dastavej_date");
        entity.Property(e => e.SatakhatDate).HasColumnName("satakhat_date");
        entity.Property(e => e.DocumentNumber).HasColumnName("document_number");
        entity.Property(e => e.ServiceTax).HasColumnName("service_tax").HasColumnType("decimal(15,2)");
        entity.Property(e => e.Notes).HasColumnName("notes");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Flat).WithMany(f => f.Bookings).HasForeignKey(e => e.FlatId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(e => e.MemberSubLedger).WithMany(s => s.MemberBookings).HasForeignKey(e => e.MemberSubLedgerId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(e => e.Broker).WithMany(b => b.Bookings).HasForeignKey(e => e.BrokerId).OnDelete(DeleteBehavior.SetNull);
        entity.HasOne(e => e.Condition).WithMany(c => c.Bookings).HasForeignKey(e => e.ConditionId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureBookingInstallment(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<BookingInstallment>();
        entity.ToTable("booking_installments");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.BookingId).HasColumnName("booking_id");
        entity.Property(e => e.ConditionItemId).HasColumnName("condition_item_id");
        entity.Property(e => e.MilestoneName).HasColumnName("milestone_name").HasMaxLength(200);
        entity.Property(e => e.SortOrder).HasColumnName("sort_order");
        entity.Property(e => e.DueAmount).HasColumnName("due_amount").HasColumnType("decimal(15,2)");
        entity.Property(e => e.PaidAmount).HasColumnName("paid_amount").HasColumnType("decimal(15,2)");
        entity.Property(e => e.DueDate).HasColumnName("due_date");
        entity.Property(e => e.PaidDate).HasColumnName("paid_date");
        entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(20);
        entity.Property(e => e.PaymentNotes).HasColumnName("payment_notes");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Booking).WithMany(b => b.Installments).HasForeignKey(e => e.BookingId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(e => e.ConditionItem).WithMany().HasForeignKey(e => e.ConditionItemId).OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureDailyEntry(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<DailyEntry>();
        entity.ToTable("daily_entries");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.SiteId).HasColumnName("site_id");
        entity.Property(e => e.EntryType).HasColumnName("entry_type").HasMaxLength(10);
        entity.Property(e => e.EntryDate).HasColumnName("entry_date");
        entity.Property(e => e.MainLedgerId).HasColumnName("main_ledger_id");
        entity.Property(e => e.SubLedgerId).HasColumnName("sub_ledger_id");
        entity.Property(e => e.Sub2LedgerId).HasColumnName("sub2_ledger_id").IsRequired(false);
        entity.Property(e => e.Amount).HasColumnName("amount").HasColumnType("decimal(15,2)");
        entity.Property(e => e.CashBank).HasColumnName("cash_bank");
        entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(200);
        entity.Property(e => e.IsDeleted).HasColumnName("is_deleted");
        entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Site).WithMany(s => s.DailyEntries).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(e => e.MainLedger).WithMany(m => m.DailyEntries).HasForeignKey(e => e.MainLedgerId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(e => e.SubLedger).WithMany(s => s.DailyEntries).HasForeignKey(e => e.SubLedgerId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(e => e.Sub2Ledger).WithMany(s => s.DailyEntries).HasForeignKey(e => e.Sub2LedgerId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(e => new { e.SiteId, e.EntryDate, e.EntryType, e.IsDeleted });
        entity.HasIndex(e => new { e.SiteId, e.MainLedgerId, e.SubLedgerId });
        entity.HasIndex(e => e.Sub2LedgerId);
    }

    private static void ConfigureJournalVoucher(ModelBuilder modelBuilder)
    {
        var voucher = modelBuilder.Entity<JournalVoucher>();
        voucher.ToTable("journal_vouchers");
        voucher.HasKey(e => e.Id);
        voucher.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        voucher.Property(e => e.SiteId).HasColumnName("site_id");
        voucher.Property(e => e.VoucherNo).HasColumnName("voucher_no").HasMaxLength(30).IsRequired();
        voucher.Property(e => e.VoucherDate).HasColumnName("voucher_date");
        voucher.Property(e => e.Narration).HasColumnName("narration").HasMaxLength(500);
        voucher.Property(e => e.DebitNarration).HasColumnName("debit_narration").HasMaxLength(500);
        voucher.Property(e => e.CreditNarration).HasColumnName("credit_narration").HasMaxLength(500);
        voucher.Property(e => e.TotalDebit).HasColumnName("total_debit").HasColumnType("decimal(15,2)");
        voucher.Property(e => e.TotalCredit).HasColumnName("total_credit").HasColumnType("decimal(15,2)");
        voucher.Property(e => e.IsDeleted).HasColumnName("is_deleted");
        voucher.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        voucher.Property(e => e.CreatedAt).HasColumnName("created_at");
        voucher.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        voucher.HasOne(e => e.Site).WithMany(s => s.JournalVouchers).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
        voucher.HasIndex(e => new { e.SiteId, e.VoucherDate, e.IsDeleted });
        voucher.HasIndex(e => new { e.SiteId, e.VoucherNo }).IsUnique();

        var line = modelBuilder.Entity<JournalVoucherLine>();
        line.ToTable("journal_voucher_lines");
        line.HasKey(e => e.Id);
        line.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        line.Property(e => e.JournalVoucherId).HasColumnName("journal_voucher_id");
        line.Property(e => e.SubLedgerId).HasColumnName("sub_ledger_id");
        line.Property(e => e.EntryType).HasColumnName("entry_type").HasMaxLength(2).IsRequired();
        line.Property(e => e.Amount).HasColumnName("amount").HasColumnType("decimal(15,2)");
        line.Property(e => e.LineNo).HasColumnName("line_no");
        line.Property(e => e.CreatedAt).HasColumnName("created_at");
        line.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        line.HasOne(e => e.JournalVoucher).WithMany(v => v.Lines).HasForeignKey(e => e.JournalVoucherId).OnDelete(DeleteBehavior.Cascade);
        line.HasOne(e => e.SubLedger).WithMany(s => s.JournalVoucherLines).HasForeignKey(e => e.SubLedgerId).OnDelete(DeleteBehavior.Restrict);
        line.HasIndex(e => new { e.JournalVoucherId, e.LineNo }).IsUnique();
    }

    private static void ConfigureVyaj(ModelBuilder modelBuilder)
    {
        var party = modelBuilder.Entity<VyajParty>();
        party.ToTable("vyaj_parties");
        party.HasKey(e => e.Id);
        party.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        party.Property(e => e.SiteId).HasColumnName("site_id");
        party.Property(e => e.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        party.Property(e => e.Notes).HasColumnName("notes");
        party.Property(e => e.PartyKind).HasColumnName("party_kind").HasMaxLength(20).HasDefaultValue("direct");
        party.Property(e => e.MainLedgerId).HasColumnName("main_ledger_id");
        party.Property(e => e.SubLedgerId).HasColumnName("sub_ledger_id");
        party.Property(e => e.BookingId).HasColumnName("booking_id");
        party.Property(e => e.IsDeleted).HasColumnName("is_deleted");
        party.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        party.Property(e => e.CreatedAt).HasColumnName("created_at");
        party.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        party.HasOne(e => e.Site).WithMany(s => s.VyajParties).HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
        party.HasOne(e => e.MainLedger).WithMany().HasForeignKey(e => e.MainLedgerId).OnDelete(DeleteBehavior.SetNull);
        party.HasOne(e => e.SubLedger).WithMany().HasForeignKey(e => e.SubLedgerId).OnDelete(DeleteBehavior.SetNull);
        party.HasOne(e => e.Booking).WithMany().HasForeignKey(e => e.BookingId).OnDelete(DeleteBehavior.SetNull);
        party.HasIndex(e => new { e.SiteId, e.IsDeleted });

        var entry = modelBuilder.Entity<VyajEntry>();
        entry.ToTable("vyaj_entries");
        entry.HasKey(e => e.Id);
        entry.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entry.Property(e => e.PartyId).HasColumnName("party_id");
        entry.Property(e => e.Principal).HasColumnName("principal").HasColumnType("decimal(15,2)");
        entry.Property(e => e.RatePercent).HasColumnName("rate_percent").HasColumnType("decimal(8,4)");
        entry.Property(e => e.RateBasis).HasColumnName("rate_basis").HasMaxLength(20);
        entry.Property(e => e.RatePeriodMonths).HasColumnName("rate_period_months");
        entry.Property(e => e.CustomDays).HasColumnName("custom_days");
        entry.Property(e => e.EmiAmount).HasColumnName("emi_amount").HasColumnType("decimal(15,2)");
        entry.Property(e => e.StartDate).HasColumnName("start_date");
        entry.Property(e => e.IsClosed).HasColumnName("is_closed");
        entry.Property(e => e.IsDeleted).HasColumnName("is_deleted");
        entry.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        entry.Property(e => e.CreatedAt).HasColumnName("created_at");
        entry.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entry.HasOne(e => e.Party).WithMany(p => p.Entries).HasForeignKey(e => e.PartyId).OnDelete(DeleteBehavior.Cascade);
        entry.HasIndex(e => new { e.PartyId, e.IsDeleted });

        var payment = modelBuilder.Entity<VyajPayment>();
        payment.ToTable("vyaj_payments");
        payment.HasKey(e => e.Id);
        payment.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        payment.Property(e => e.EntryId).HasColumnName("entry_id");
        payment.Property(e => e.PaymentDate).HasColumnName("payment_date");
        payment.Property(e => e.Amount).HasColumnName("amount").HasColumnType("decimal(15,2)");
        payment.Property(e => e.PaymentType).HasColumnName("payment_type").HasMaxLength(20);
        payment.Property(e => e.IsDeleted).HasColumnName("is_deleted");
        payment.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        payment.Property(e => e.CreatedAt).HasColumnName("created_at");
        payment.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        payment.HasOne(e => e.Entry).WithMany(en => en.Payments).HasForeignKey(e => e.EntryId).OnDelete(DeleteBehavior.Cascade);
        payment.HasIndex(e => new { e.EntryId, e.IsDeleted });

        var rateOpt = modelBuilder.Entity<VyajRateBasisOption>();
        rateOpt.ToTable("vyaj_rate_basis_options");
        rateOpt.HasKey(e => e.Id);
        rateOpt.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        rateOpt.Property(e => e.SiteId).HasColumnName("site_id");
        rateOpt.Property(e => e.Label).HasColumnName("label").HasMaxLength(100).IsRequired();
        rateOpt.Property(e => e.DayCount).HasColumnName("day_count");
        rateOpt.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        rateOpt.Property(e => e.IsDeleted).HasColumnName("is_deleted");
        rateOpt.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        rateOpt.Property(e => e.CreatedAt).HasColumnName("created_at");
        rateOpt.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        rateOpt.HasOne(e => e.Site).WithMany().HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
        rateOpt.HasIndex(e => new { e.SiteId, e.IsDeleted });
    }

    private static void ConfigureUserNotification(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<UserNotification>();
        entity.ToTable("user_notifications");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.SiteId).HasColumnName("site_id");
        entity.Property(e => e.RecipientUserId).HasColumnName("recipient_user_id");
        entity.Property(e => e.Module).HasColumnName("module").HasMaxLength(40);
        entity.Property(e => e.EntityType).HasColumnName("entity_type").HasMaxLength(60);
        entity.Property(e => e.EntityId).HasColumnName("entity_id");
        entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(200);
        entity.Property(e => e.Message).HasColumnName("message").HasMaxLength(1000);
        entity.Property(e => e.OldValues).HasColumnName("old_values").HasColumnType("jsonb");
        entity.Property(e => e.NewValues).HasColumnName("new_values").HasColumnType("jsonb");
        entity.Property(e => e.IsRead).HasColumnName("is_read");
        entity.Property(e => e.ActorUserId).HasColumnName("actor_user_id");
        entity.Property(e => e.ResolvedAt).HasColumnName("resolved_at");
        entity.Property(e => e.ResolvedByUserId).HasColumnName("resolved_by_user_id");
        entity.Property(e => e.IsDeleted).HasColumnName("is_deleted");
        entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.Site).WithMany().HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(e => e.RecipientUser).WithMany().HasForeignKey(e => e.RecipientUserId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(e => e.ActorUser).WithMany().HasForeignKey(e => e.ActorUserId).OnDelete(DeleteBehavior.SetNull);
        entity.HasOne(e => e.ResolvedByUser).WithMany().HasForeignKey(e => e.ResolvedByUserId).OnDelete(DeleteBehavior.SetNull);
        entity.HasIndex(e => new { e.RecipientUserId, e.IsRead, e.IsDeleted });
        entity.HasIndex(e => new { e.SiteId, e.CreatedAt });
        entity.HasIndex(e => new { e.EntityId, e.EntityType, e.ResolvedAt });
    }

    private static void ConfigureAuditLog(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AuditLog>();
        entity.ToTable("audit_logs");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.UserId).HasColumnName("user_id");
        entity.Property(e => e.Action).HasColumnName("action").HasMaxLength(50);
        entity.Property(e => e.TableName).HasColumnName("table_name").HasMaxLength(100);
        entity.Property(e => e.RecordId).HasColumnName("record_id");
        entity.Property(e => e.OldValues).HasColumnName("old_values").HasColumnType("jsonb");
        entity.Property(e => e.NewValues).HasColumnName("new_values").HasColumnType("jsonb");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasOne(e => e.User).WithMany(u => u.AuditLogs).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureRefreshToken(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<RefreshToken>();
        entity.ToTable("refresh_tokens");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.UserId).HasColumnName("user_id");
        entity.Property(e => e.Token).HasColumnName("token").HasMaxLength(512).IsRequired();
        entity.Property(e => e.ExpiresAt).HasColumnName("expires_at");
        entity.Property(e => e.IsRevoked).HasColumnName("is_revoked");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.HasIndex(e => e.Token).IsUnique();
        entity.HasOne(e => e.User).WithMany(u => u.RefreshTokens).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
