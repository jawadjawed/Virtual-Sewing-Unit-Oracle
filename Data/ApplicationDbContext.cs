//using Microsoft.EntityFrameworkCore;
//using Oracle.EntityFrameworkCore;
//using Virtual_Sweing_Unit_Web_Based.Models.Entities;

//namespace Virtual_Sweing_Unit_Web_Based.Data
//{
//    public class ApplicationDbContext : DbContext
//    {
//        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

//        // Existing entities
//        public DbSet<Employee> Employees { get; set; }
//        public DbSet<MachineType> MachineTypes { get; set; }
//        public DbSet<MachineBrand> MachineBrands { get; set; }
//        public DbSet<Machine> Machines { get; set; }

//        // NEW: Line Management entities
//        public DbSet<VirtualSewingLine> Line { get; set; }

//        protected override void OnModelCreating(ModelBuilder modelBuilder)
//        {
//            base.OnModelCreating(modelBuilder);

//            // Oracle 11g specific configurations
//            modelBuilder.HasDefaultSchema("CANTEEN");

//            // ------------------------
//            // Employee mapping (existing - unchanged)
//            // ------------------------
//            modelBuilder.Entity<Employee>(entity =>
//            {
//                entity.ToTable("VIRTUALSEWING_EMPLOYEES");
//                entity.HasKey(e => e.EmpId);

//                entity.Property(e => e.EmpId)
//                      .HasColumnName("EMP_ID")
//                      .HasMaxLength(15);

//                entity.Property(e => e.EmpName)
//                      .HasColumnName("EMP_NAME")
//                      .HasMaxLength(100)
//                      .IsRequired();

//                entity.Property(e => e.EmpDesignation)
//                      .HasColumnName("EMP_DESIGNATION")
//                      .HasMaxLength(100);

//                entity.Property(e => e.EmpDept)
//                      .HasColumnName("EMP_DEPT")
//                      .HasMaxLength(50);

//                entity.Property(e => e.EmpStatus)
//                      .HasColumnName("EMP_STATUS")
//                      .HasMaxLength(20);

//                entity.Property(e => e.EmpStatus1)
//                      .HasColumnName("EMP_STATUS1")
//                      .HasMaxLength(20)
//                      .IsFixedLength();

//                entity.Property(e => e.EmpDoj)
//                      .HasColumnName("EMP_DOJ");

//                entity.Property(e => e.EmpStation)
//                      .HasColumnName("EMP_STATION")
//                      .HasMaxLength(12);

//                entity.Property(e => e.EmpReportingto)
//                      .HasColumnName("EMP_REPORTINGTO")
//                      .HasMaxLength(100);

//                entity.Property(e => e.EmpCellno)
//                      .HasColumnName("EMP_CELLNO")
//                      .HasMaxLength(20);

//                entity.Property(e => e.EmpGroup)
//                      .HasColumnName("EMP_GROUP")
//                      .HasMaxLength(20);

//                entity.Property(e => e.EmpProvince)
//                      .HasColumnName("EMP_PROVINCE")
//                      .HasMaxLength(20);

//                entity.Property(e => e.EmpArea)
//                      .HasColumnName("EMP_AREA")
//                      .HasMaxLength(20);

//                entity.Property(e => e.EmpSubdept)
//                      .HasColumnName("EMP_SUBDEPT")
//                      .HasMaxLength(150);

//                entity.Property(e => e.EmpVendor)
//                      .HasColumnName("EMP_VENDOR")
//                      .HasMaxLength(10);

//                entity.Property(e => e.EmpGendre)
//                      .HasColumnName("EMP_GENDRE")
//                      .HasMaxLength(20);
//            });

//            // ------------------------
//            // Machine Type mapping (existing - unchanged)
//            // ------------------------
//            modelBuilder.Entity<MachineType>(entity =>
//            {
//                entity.ToTable("ZPP_VS_MACHTYP"); // SAP table name [[39]]
//                entity.HasKey(e => e.TypeId);
//                entity.Property(e => e.TypeId)
//                    .HasColumnName("TYPE_ID")
//                    .ValueGeneratedNever(); // ← Critical: No identity/sequence in table
//                entity.Property(e => e.TypeName)
//                    .HasColumnName("TYPE_NAME")
//                    .HasMaxLength(100);
//            });

//            // ------------------------
//            // Machine Brand mapping (existing - unchanged)
//            // ------------------------
//            //modelBuilder.Entity<MachineBrand>(entity =>
//            //{
//            //    entity.ToTable("VIRTUALSEWING_MACHINEBRAND");
//            //    entity.HasKey(e => e.BrandId);

//            //    entity.Property(e => e.BrandId)
//            //          .HasColumnName("BRAND_ID")
//            //          .HasDefaultValueSql("SEQ_MACHINEBRAND_ID.NEXTVAL");

//            //    entity.Property(e => e.BrandName)
//            //          .HasColumnName("BRAND_NAME")
//            //          .HasMaxLength(50);
//            //});
//            modelBuilder.Entity<MachineBrand>(entity =>
//            {
//                entity.ToTable("ZPP_VS_MACHBRND"); // SAP table name [[39]]
//                entity.HasKey(e => e.BrandId);
//                entity.Property(e => e.BrandId)
//                    .HasColumnName("BRAND_ID")
//                    .ValueGeneratedNever(); // ← Critical: No identity in SAP table
//                entity.Property(e => e.BrandName)
//                    .HasColumnName("BRAND_NAME")
//                    .HasMaxLength(100)
//                    .IsUnicode(true); // HANA uses NVARCHAR by default
//            });


//            // ------------------------
//            // Machine mapping (UPDATED - added Line relationship)
//            // ------------------------
//            //modelBuilder.Entity<Machine>(entity =>
//            //{
//            //    entity.ToTable("VIRTUALSEWING_MACHINE");
//            //    entity.HasKey(e => e.MachineId);

//            //    entity.Property(e => e.MachineId)
//            //          .HasColumnName("MACHINE_ID")
//            //          .HasDefaultValueSql("SEQ_MACHINE_ID.NEXTVAL");

//            //    entity.Property(e => e.MachineName)
//            //          .HasColumnName("MACHINE_NAME")
//            //          .HasMaxLength(50);

//            //    entity.Property(e => e.MachineModel)
//            //          .HasColumnName("MACHINE_MODEL")
//            //          .HasMaxLength(50);

//            //    entity.Property(e => e.MachineTagno)
//            //          .HasColumnName("MACHINE_TAGNO")
//            //          .HasMaxLength(50);

//            //    entity.Property(e => e.MachineCategory)
//            //          .HasColumnName("MACHINE_CATEGORY")
//            //          .HasMaxLength(20);

//            //    entity.Property(e => e.TypeId)
//            //          .HasColumnName("TYPE_ID");

//            //    entity.Property(e => e.BrandId)
//            //          .HasColumnName("BRAND_ID");

//            //    // Foreign key for Line
//            //    entity.Property(e => e.CurrentLineId)
//            //          .HasColumnName("CURRENT_LINE_ID");

//            //    // Existing relationships
//            //    entity.HasOne(e => e.Type)
//            //          .WithMany(t => t.Machines)
//            //          .HasForeignKey(e => e.TypeId)
//            //          .HasConstraintName("FK_MACHINE_TYPE");

//            //    entity.HasOne(e => e.Brand)
//            //          .WithMany(b => b.Machines)
//            //          .HasForeignKey(e => e.BrandId)
//            //          .HasConstraintName("FK_MACHINE_BRAND");

//            //    // UPDATED: VirtualSewingLine relationship
//            //    entity.HasOne(e => e.CurrentLine)
//            //          .WithMany(l => l.Machines)
//            //          .HasForeignKey(e => e.CurrentLineId)
//            //          .HasConstraintName("FK_MACHINE_CURRENT_LINE");
//            //});

//            modelBuilder.Entity<Machine>(entity =>
//            {
//                // ✅ SAP HANA table name (custom tables start with Z)
//                entity.ToTable("ZPP_VS_MACHINES");

//                entity.HasKey(e => e.MachineId);

//                // ⚠️ SAP table has NO identity/sequence - ID is generated in application code
//                entity.Property(e => e.MachineId)
//                      .HasColumnName("MACHINE_ID")
//                      .HasColumnType("NVARCHAR(50)")  // SAP uses NVARCHAR for IDs
//                      .ValueGeneratedNever();           // ← Critical: No auto-generation

//                // ✅ Optional: If you want EF to handle NVARCHAR ↔ int conversion automatically
//                // Uncomment the .HasConversion() block below if MachineId is int in C# but NVARCHAR in SAP
//                /*
//                entity.Property(e => e.MachineId)
//                      .HasColumnName("MACHINE_ID")
//                      .HasColumnType("NVARCHAR(50)")
//                      .ValueGeneratedNever()
//                      .HasConversion(
//                          v => v.ToString(),  // int → string for SAP
//                          v => int.TryParse(v, out var result) ? result : 0  // string → int for C#
//                      );
//                */

//                entity.Property(e => e.MachineName)
//                      .HasColumnName("MACHINE_NAME")
//                      .HasColumnType("NVARCHAR(100)")  // HANA uses NVARCHAR for Unicode
//                      .HasMaxLength(100);

//                entity.Property(e => e.MachineModel)
//                      .HasColumnName("MACHINE_MODEL")
//                      .HasColumnType("NVARCHAR(100)")
//                      .HasMaxLength(100);

//                entity.Property(e => e.MachineTagno)
//                      .HasColumnName("MACHINE_TAGNO")
//                      .HasColumnType("NVARCHAR(100)")
//                      .HasMaxLength(100);

//                entity.Property(e => e.MachineCategory)
//                      .HasColumnName("MACHINE_CATEGORY")
//                      .HasColumnType("NVARCHAR(50)")
//                      .HasMaxLength(50);

//                // ⚠️ Foreign key columns are NVARCHAR in SAP but int? in C#
//                entity.Property(e => e.TypeId)
//                      .HasColumnName("TYPE_ID")
//                      .HasColumnType("NVARCHAR(50)");  // SAP stores as string
//                                                       // .HasConversion(v => v?.ToString(), v => int.TryParse(v, out var r) ? r : null); // Optional converter

//                entity.Property(e => e.BrandId)
//                      .HasColumnName("BRAND_ID")
//                      .HasColumnType("NVARCHAR(50)");
//                // .HasConversion(v => v?.ToString(), v => int.TryParse(v, out var r) ? r : null);

//                entity.Property(e => e.CurrentLineId)
//                      .HasColumnName("CURRENT_LINE_ID")
//                      .HasColumnType("NVARCHAR(50)");
//                // .HasConversion(v => v?.ToString(), v => int.TryParse(v, out var r) ? r : null);

//                // ⚠️ User confirmed: NO foreign keys in SAP tables
//                // Comment out relationship configurations if SAP doesn't enforce FK constraints
//                // EF Core will still navigate properties, but won't generate FK DDL

//                /* 
//                // Oracle-style FK relationships (commented out for SAP)
//                entity.HasOne(e => e.Type)
//                      .WithMany(t => t.Machines)
//                      .HasForeignKey(e => e.TypeId)
//                      .HasConstraintName("FK_MACHINE_TYPE");

//                entity.HasOne(e => e.Brand)
//                      .WithMany(b => b.Machines)
//                      .HasForeignKey(e => e.BrandId)
//                      .HasConstraintName("FK_MACHINE_BRAND");

//                entity.HasOne(e => e.CurrentLine)
//                      .WithMany(l => l.Machines)
//                      .HasForeignKey(e => e.CurrentLineId)
//                      .HasConstraintName("FK_MACHINE_CURRENT_LINE");
//                */

//                // ✅ If you want EF to track relationships WITHOUT enforcing FK constraints in DB:
//                // Use .HasPrincipalKey() or keep navigation properties without .HasForeignKey()
//                entity.Navigation(e => e.Type).AutoInclude(false);
//                entity.Navigation(e => e.Brand).AutoInclude(false);
//                entity.Navigation(e => e.CurrentLine).AutoInclude(false);
//            });
//            // ------------------------
//            // VirtualSewingLine mapping (NEW - using correct table name)
//            // ------------------------
//            modelBuilder.Entity<VirtualSewingLine>(entity =>
//            {
//                entity.ToTable("VIRTUALSEWING_LINE");
//                entity.HasKey(e => e.LineId);

//                // Use sequence for Oracle 11g
//                entity.Property(e => e.LineId)
//                      .HasColumnName("LINE_ID");
//                     // .HasDefaultValueSql("SEQ_VSLINE_ID.NEXTVAL");

//                entity.Property(e => e.LineName)
//                      .HasColumnName("LINE_NAME")
//                      .HasMaxLength(10)
//                      .IsRequired();
//            });
//        }
//    }



//}

using Microsoft.EntityFrameworkCore;
using Sap.Data.Hana;  // ← ADO.NET provider for HANA
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Data
{
    /// <summary>
    /// ApplicationDbContext optimized for Dapper + SAP HANA
    /// - Acts as a connection factory for raw SQL queries
    /// - Minimal EF Core config (optional, for non-SAP entities only)
    /// - No migrations, no sequences, no FK enforcement
    /// </summary>
    public class ApplicationDbContext : DbContext
    {
        private readonly IConfiguration _configuration;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            IConfiguration configuration) : base(options)
        {
            _configuration = configuration;
        }

        // =====================================================================
        // 🔹 DAPPER CONNECTION FACTORY METHODS (Primary Usage)
        // =====================================================================

        /// <summary>
        /// Creates a new HanaConnection for Dapper queries
        /// Callers must dispose the connection after use
        /// </summary>
        public HanaConnection CreateHanaConnection()
        {
            var connectionString = GetHanaConnectionString();
            return new HanaConnection(connectionString);
        }

        /// <summary>
        /// Creates and opens a HanaConnection for immediate use
        /// Caller should wrap in 'using' or dispose after use
        /// </summary>
        public async Task<HanaConnection> CreateOpenHanaConnectionAsync()
        {
            var connection = CreateHanaConnection();
            await connection.OpenAsync();
            return connection;
        }

        /// <summary>
        /// Executes an action with a managed HanaConnection (auto-disposes)
        /// </summary>
        public async Task<T> WithConnectionAsync<T>(Func<HanaConnection, Task<T>> action)
        {
            using var connection = CreateHanaConnection();
            await connection.OpenAsync();
            return await action(connection);
        }

        /// <summary>
        /// Executes an action with a managed HanaConnection (void return)
        /// </summary>
        public async Task WithConnectionAsync(Func<HanaConnection, Task> action)
        {
            using var connection = CreateHanaConnection();
            await connection.OpenAsync();
            await action(connection);
        }

        /// <summary>
        /// Gets the SAP HANA connection string from configuration
        /// </summary>
        public string GetHanaConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found");
        }

        // =====================================================================
        // 🔹 OPTIONAL: Minimal EF Core DbSets (Only if mixing EF + Dapper)
        // =====================================================================
        // Keep these ONLY if you have non-SAP entities managed by EF Core
        // (e.g., ApplicationUser, AuditLog, etc.)
        // Otherwise, remove all DbSet properties and OnModelCreating entirely.

        // Example: Keep for auth/logging tables NOT in SAP
        // public DbSet<ApplicationUser> Users { get; set; }
        // public DbSet<AuditLog> AuditLogs { get; set; }

        // SAP entities - keep ONLY if you occasionally use EF for simple reads
        // (Recommended: Use Dapper for all SAP table operations)
        public DbSet<Machine> Machines { get; set; }
        public DbSet<MachineType> MachineTypes { get; set; }
        public DbSet<MachineBrand> MachineBrands { get; set; }
        public DbSet<VirtualSewingLine> Line { get; set; }
        public DbSet<Employee> Employees { get; set; }

        // =====================================================================
        // 🔹 OPTIONAL: Minimal OnModelCreating (Only if using EF for SAP reads)
        // =====================================================================
        // If you're 100% Dapper for SAP tables, DELETE this entire method.
        // Keep only if you occasionally use _context.Machines.FirstOrDefault() etc.

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ⚠️ Remove Oracle schema - SAP uses default or explicit schema prefix
            // modelBuilder.HasDefaultSchema("CANTEEN"); // ❌ Remove for SAP

            // -----------------------------------------------------------------
            // Machine Entity (SAP: ZPP_VS_MACHINES)
            // -----------------------------------------------------------------
            modelBuilder.Entity<Machine>(entity =>
            {
                entity.ToTable("ZPP_VS_MACHINES");
                entity.HasKey(e => e.MachineId);

                // IDs are NVARCHAR in SAP, but int in C# - no auto-generation
                entity.Property(e => e.MachineId)
                      .HasColumnName("MACHINE_ID")
                      .HasColumnType("NVARCHAR(50)")
                      .ValueGeneratedNever();  // ← Critical: No identity/sequence

                entity.Property(e => e.MachineName)
                      .HasColumnName("MACHINE_NAME")
                      .HasColumnType("NVARCHAR(100)")
                      .HasMaxLength(100);

                entity.Property(e => e.MachineModel)
                      .HasColumnName("MACHINE_MODEL")
                      .HasColumnType("NVARCHAR(100)")
                      .HasMaxLength(100);

                entity.Property(e => e.MachineTagno)
                      .HasColumnName("MACHINE_TAGNO")
                      .HasColumnType("NVARCHAR(100)")
                      .HasMaxLength(100);

                entity.Property(e => e.MachineCategory)
                      .HasColumnName("MACHINE_CATEGORY")
                      .HasColumnType("NVARCHAR(50)")
                      .HasMaxLength(50);

                // Foreign key columns stored as NVARCHAR in SAP
                entity.Property(e => e.TypeId)
                      .HasColumnName("TYPE_ID")
                      .HasColumnType("NVARCHAR(50)");

                entity.Property(e => e.BrandId)
                      .HasColumnName("BRAND_ID")
                      .HasColumnType("NVARCHAR(50)");

                entity.Property(e => e.CurrentLineId)
                      .HasColumnName("CURRENT_LINE_ID")
                      .HasColumnType("NVARCHAR(50)");

                // ⚠️ NO foreign key relationships - SAP tables don't enforce FKs
                // Comment out all .HasOne/.WithMany calls to avoid EF trying to manage FKs
            });

            // -----------------------------------------------------------------
            // MachineType Entity (SAP: ZPP_VS_MACHTYP)
            // -----------------------------------------------------------------
            modelBuilder.Entity<MachineType>(entity =>
            {
                entity.ToTable("ZPP_VS_MACHTYP");
                entity.HasKey(e => e.TypeId);

                entity.Property(e => e.TypeId)
                      .HasColumnName("TYPE_ID")
                      .HasColumnType("NVARCHAR(50)")
                      .ValueGeneratedNever();

                entity.Property(e => e.TypeName)
                      .HasColumnName("TYPE_NAME")
                      .HasColumnType("NVARCHAR(100)")
                      .HasMaxLength(100);
            });

            // -----------------------------------------------------------------
            // MachineBrand Entity (SAP: ZPP_VS_MACHBRND)
            // -----------------------------------------------------------------
            modelBuilder.Entity<MachineBrand>(entity =>
            {
                entity.ToTable("ZPP_VS_MACHBRND");
                entity.HasKey(e => e.BrandId);

                entity.Property(e => e.BrandId)
                      .HasColumnName("BRAND_ID")
                      .HasColumnType("NVARCHAR(50)")
                      .ValueGeneratedNever();

                entity.Property(e => e.BrandName)
                      .HasColumnName("BRAND_NAME")
                      .HasColumnType("NVARCHAR(100)")
                      .HasMaxLength(100);
            });

            // -----------------------------------------------------------------
            // VirtualSewingLine Entity (SAP: ZPP_VS_LINE)
            // -----------------------------------------------------------------
            modelBuilder.Entity<VirtualSewingLine>(entity =>
            {
                entity.ToTable("ZPP_VS_LINE");
                entity.HasKey(e => e.LineId);

                entity.Property(e => e.LineId)
                      .HasColumnName("LINE_ID")
                      .HasColumnType("NVARCHAR(50)")
                      .ValueGeneratedNever();

                entity.Property(e => e.LineName)
                      .HasColumnName("LINE_NAME")
                      .HasColumnType("NVARCHAR(100)")
                      .HasMaxLength(100)
                      .IsRequired();
            });

            // -----------------------------------------------------------------
            // Employee Entity (Update table name if migrated to SAP)
            // -----------------------------------------------------------------
            modelBuilder.Entity<Employee>(entity =>
            {
                // ✅ Update to SAP table name if migrated, or keep Oracle name if not
                entity.ToTable("ZPP_VS_EMPLOYEES"); // Or "VIRTUALSEWING_EMPLOYEES" if not migrated
                
                entity.HasKey(e => e.EmpId);

                entity.Property(e => e.EmpId)
                      .HasColumnName("EMP_ID")
                      .HasColumnType("NVARCHAR(15)")
                      .HasMaxLength(15)
                      .ValueGeneratedNever();

                entity.Property(e => e.EmpName)
                      .HasColumnName("EMP_NAME")
                      .HasColumnType("NVARCHAR(100)")
                      .HasMaxLength(100)
                      .IsRequired();

                // ... configure other properties as needed, or skip if using Dapper only
            });
        }

        // =====================================================================
        // 🔹 OPTIONAL: OnConfiguring (Only if not using DI for DbContext)
        // =====================================================================
        // If you register DbContext via DI in Program.cs (recommended), 
        // you can DELETE this method entirely.

        // protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        // {
        //     if (!optionsBuilder.IsConfigured)
        //     {
        //         var connectionString = GetHanaConnectionString();
        //         // Only configure if you occasionally use EF Core queries
        //         optionsBuilder.UseHana(connectionString, hanaOptions =>
        //         {
        //             hanaOptions.CommandTimeout(30);
        //             hanaOptions.EnableRetryOnFailure(
        //                 maxRetryCount: 3,
        //                 maxRetryDelay: TimeSpan.FromSeconds(5),
        //                 errorNumbersToAdd: null
        //             );
        //         });
        //     }
        // }
    }
}