namespace WF.Sample.MsSql
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Configuration;
    using WF.Sample.MsSql.Entities;

    public partial class SampleContext : DbContext
    {
        private readonly IConfiguration _config;

        public SampleContext(IConfiguration config)
        {
            _config = config;
        }

        public virtual DbSet<Document> Documents { get; set; }
        public virtual DbSet<Employee> Employees { get; set; }
        public virtual DbSet<Role> Roles { get; set; }
        public virtual DbSet<StructDivision> StructDivisions { get; set; }
        public virtual DbSet<Head> VHeads { get; set; }
        public virtual DbSet<EmployeeRole> EmployeeRoles { get; set; }
        public virtual DbSet<WorkflowScheme> WorkflowSchemes { get; set; }
        public virtual DbSet<Tenant> Tenants { get; set; }
        public virtual DbSet<TenantEmployee> TenantEmployees { get; set; }
        public virtual DbSet<TenantWorkflowScheme> TenantWorkflowSchemes { get; set; }
        public virtual DbSet<SchemeActionMapping> SchemeActionMappings { get; set; }


        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(_config.GetConnectionString("DefaultConnection"));
            }

        }

        public string CurrentConnectionString => this.Database.GetConnectionString();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Employee>()
                .HasMany(e => e.Documents)
                .WithOne(e => e.Author)
                .HasForeignKey(e => e.AuthorId);

            modelBuilder.Entity<Employee>()
                .HasMany(e => e.Documents1)
                .WithOne(e => e.Manager)
                .HasForeignKey(e => e.ManagerId);

            modelBuilder.Entity<Employee>()
                .HasMany(e => e.EmployeeRoles)
                .WithOne(r => r.Employee)
                .HasForeignKey(r => r.EmployeeId);

            modelBuilder.Entity<Role>()
                        .HasMany(e => e.EmployeeRoles)
                        .WithOne(r => r.Role)
                        .HasForeignKey(r => r.RoleId);

            modelBuilder.Entity<StructDivision>()
                .HasMany(e => e.StructDivision1)
                .WithOne(e => e.StructDivision2)
                .HasForeignKey(e => e.ParentId)
            ;

            modelBuilder.Entity<EmployeeRole>()
                .HasKey(x => new { x.RoleId, x.EmployeeId })
            ;

            modelBuilder.Entity<EmployeeRole>()
             .HasOne(x => x.Role).WithMany(x => x.EmployeeRoles)
         ;

            modelBuilder.Entity<TenantEmployee>(entity =>
            {
                entity.ToTable("TenantEmployee");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .IsRequired();

                entity.Property(e => e.EmployeeId)
                    .IsRequired();

                entity.Property(e => e.TenantId)
                    .IsRequired();

                entity.HasOne<Employee>()
                    .WithMany()
                    .HasForeignKey(e => e.EmployeeId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_WorkflowTenantEmployee_Employee");

                entity.HasOne<Tenant>()
                    .WithMany()
                    .HasForeignKey(e => e.TenantId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_TenantEmployee_Tenant");
            });

            modelBuilder.Entity<TenantWorkflowScheme>(entity =>
            {
                entity.ToTable("TenantWorkflowScheme");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .IsRequired();

                entity.Property(e => e.TenantId)
                    .IsRequired();

                entity.Property(e => e.SchemeCode)
                    .IsRequired();

                entity.HasOne<Tenant>()
                    .WithMany()
                    .HasForeignKey(e => e.TenantId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_TenantWorkflowScheme_Tenant");

                entity.HasOne<WorkflowScheme>()
                    .WithMany()
                    .HasForeignKey(e => e.SchemeCode)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_TenantWorkflowScheme_WorkflowScheme");
            });

            modelBuilder.Entity<SchemeActionMapping>(entity =>
            {
                entity.ToTable("SchemeActionMapping");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .IsRequired();

                entity.Property(e => e.SchemeCode)
                    .IsRequired()
                    .HasMaxLength(256);

                entity.Property(e => e.ActionName)
                    .IsRequired()
                    .HasMaxLength(256);

                entity.Property(e => e.IsEnabled)
                    .IsRequired()
                    .HasDefaultValue(true);

                entity.Property(e => e.CreatedDate)
                    .IsRequired()
                    .HasDefaultValueSql("GETDATE()");

                entity.Property(e => e.ModifiedDate)
                    .IsRequired(false);

                entity.HasIndex(e => new { e.SchemeCode, e.ActionName })
                    .IsUnique()
                    .HasDatabaseName("UK_SchemeActionMapping");

                entity.HasIndex(e => e.SchemeCode)
                    .HasDatabaseName("IX_SchemeActionMapping_SchemeCode");
            });
        }
    }
}
