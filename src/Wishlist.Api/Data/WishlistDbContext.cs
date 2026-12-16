using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Wishlist.Api.Data.Models;

namespace Wishlist.Api.Data;

public partial class WishlistDbContext : DbContext
{
    public WishlistDbContext(DbContextOptions<WishlistDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Group> Groups { get; set; }

    public virtual DbSet<List> Lists { get; set; }

    public virtual DbSet<ListItem> ListItems { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Group>(entity =>
        {
            entity.HasIndex(e => e.OwnerUserId, "IX_Groups_OwnerUserId");

            entity.Property(e => e.GroupId).HasDefaultValueSql("(newsequentialid())", "DF_Groups_GroupId");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.GroupName).HasMaxLength(50);

            entity.HasOne(d => d.OwnerUser).WithMany(p => p.Groups)
                .HasForeignKey(d => d.OwnerUserId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasMany(d => d.Users).WithMany(p => p.GroupsNavigation)
                .UsingEntity<Dictionary<string, object>>(
                    "GroupMember",
                    r => r.HasOne<User>().WithMany().HasForeignKey("UserId"),
                    l => l.HasOne<Group>().WithMany().HasForeignKey("GroupId"),
                    j =>
                    {
                        j.HasKey("GroupId", "UserId");
                        j.ToTable("GroupMembers");
                        j.HasIndex(new[] { "UserId" }, "IX_GroupMembers_UserId");
                        j.IndexerProperty<Guid>("GroupId");
                        j.IndexerProperty<Guid>("UserId");
                    });
        });

        modelBuilder.Entity<List>(entity =>
        {
            entity.HasIndex(e => e.OwnerUserId, "IX_Lists_OwnerUserId");

            entity.Property(e => e.ListId).HasDefaultValueSql("(newsequentialid())", "DF_Lists_ListId");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Lists_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.ListName).HasMaxLength(50);
            entity.Property(e => e.Occasion).HasMaxLength(50);

            entity.HasOne(d => d.OwnerUser).WithMany(p => p.Lists)
                .HasForeignKey(d => d.OwnerUserId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasMany(d => d.Groups).WithMany(p => p.Lists)
                .UsingEntity<Dictionary<string, object>>(
                    "ListAccessor",
                    r => r.HasOne<Group>().WithMany().HasForeignKey("GroupId"),
                    l => l.HasOne<List>().WithMany().HasForeignKey("ListId"),
                    j =>
                    {
                        j.HasKey("ListId", "GroupId");
                        j.ToTable("ListAccessors");
                        j.HasIndex(new[] { "GroupId" }, "IX_ListAccessors_GroupId");
                        j.IndexerProperty<Guid>("ListId");
                        j.IndexerProperty<Guid>("GroupId");
                    });
        });

        modelBuilder.Entity<ListItem>(entity =>
        {
            entity.HasIndex(e => e.ListId, "IX_ListItems_ListId");

            entity.Property(e => e.ListItemId).HasDefaultValueSql("(newsequentialid())", "DF_ListItems_ListItemId");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_ListItems_CreatedAt");
            entity.Property(e => e.ItemName).HasMaxLength(200);
            entity.Property(e => e.Price).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Url).HasMaxLength(2048);

            entity.HasOne(d => d.List).WithMany(p => p.ListItems).HasForeignKey(d => d.ListId);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Username, "UQ_Users_Username").IsUnique();

            entity.Property(e => e.UserId).HasDefaultValueSql("(newsequentialid())", "DF_Users_UserId");
            entity.Property(e => e.DisplayName).HasMaxLength(100);
            entity.Property(e => e.Username).HasMaxLength(25);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
