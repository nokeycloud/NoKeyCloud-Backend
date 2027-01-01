using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using noKeyCloud.Domain.Entities;

namespace noKeyCloud.Infrastructure.Configuration
{
    internal class RecoveryMethodConfiguration : IEntityTypeConfiguration<RecoveryMethod>
    {
        public void Configure(EntityTypeBuilder<RecoveryMethod> builder)
        {
            builder.ToTable("RecoveryMethods", t =>
            {
                t.HasCheckConstraint(
                    "CK_RecoveryMethods_Argon2Required",
                    "(\"RecoveryMethodType\" <> 0) OR " +
                    "(\"Salt\" IS NOT NULL AND octet_length(\"Salt\") = 16 AND " +
                    "\"Argon2MemorySizeKiB\" BETWEEN 19456 AND 262144 AND " +
                    "\"Argon2Iterations\" BETWEEN 2 AND 10 AND " +
                    "\"Argon2Parallelism\" BETWEEN 1 AND 16 AND " +
                    "\"Argon2MemorySizeKiB\" >= 8 * \"Argon2Parallelism\")");
            });
            builder.HasKey(p => p.Id);

            builder.Property(p => p.Salt)
                .HasColumnType("bytea");

            builder.OwnsOne(p => p.Argon2idParams, kdf =>
            {
                kdf.Property(x => x.MemorySizeKiB).HasColumnName("Argon2MemorySizeKiB");
                kdf.Property(x => x.Iterations).HasColumnName("Argon2Iterations");
                kdf.Property(x => x.Parallelism).HasColumnName("Argon2Parallelism");
            });

            builder
                .HasOne(u => u.User)
                .WithMany(s => s.RecoveryMethods)
                .HasForeignKey(s => s.UserId);
        }
    }
}