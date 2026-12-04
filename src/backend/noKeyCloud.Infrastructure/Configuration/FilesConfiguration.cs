using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace noKeyCloud.Infrastructure.Configuration
{
    internal class FilesConfiguration : IEntityTypeConfiguration<Domain.Entities.File>
    {
        public void Configure(EntityTypeBuilder<Domain.Entities.File> builder)
        {
            builder.ToTable("Files");
            builder.HasKey(p => p.Id);

            builder
                .HasOne(u => u.ParentFolder)
                .WithMany(s => s.Files)
                .HasForeignKey(s => s.ParentFolderId);

            builder
                .HasOne(u => u.OwnerUser)
                .WithMany(s => s.Files)
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder
                .HasOne<Domain.Entities.Folder>()
                .WithMany()
                .HasForeignKey(f => f.PreviousFolderId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasIndex(f => f.ParentFolderId);
            builder.HasIndex(f => new { f.UserId, f.PreviousFolderId })
                .HasDatabaseName("IX_Files_Trash")
                .HasFilter("\"PreviousFolderId\" IS NOT NULL");
        }
    }
}
