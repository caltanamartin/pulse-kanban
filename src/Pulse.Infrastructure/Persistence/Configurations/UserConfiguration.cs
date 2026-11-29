using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pulse.Domain.Users;

namespace Pulse.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.HasIndex(user => user.GitHubId).IsUnique();
        // GitHub's own limits for user names and display names.
        builder.Property(user => user.Login).HasMaxLength(39).IsRequired();
        builder.Property(user => user.Name).HasMaxLength(255);
        builder.Property(user => user.AvatarUrl).HasMaxLength(2048).IsRequired();
        builder.Property(user => user.Email).HasMaxLength(320);
        builder.Property(user => user.CreatedAt);
        builder.Property(user => user.LastLoginAt);
    }
}
