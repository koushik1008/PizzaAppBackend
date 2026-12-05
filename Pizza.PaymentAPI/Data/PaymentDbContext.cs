using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Pizza.PaymentAPI.Models;

namespace Pizza.PaymentAPI.Data;

public partial class PaymentDbContext : DbContext
{
    public PaymentDbContext()
    {
    }

    public PaymentDbContext(DbContextOptions<PaymentDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Payment> Payments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentId).HasName("PK__Payment__9B556A38BEDE3ECF");

            entity.ToTable("Payment");

            entity.Property(e => e.Amount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Mode)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.PaymentDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.RefNo)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasComputedColumnSql("((CONVERT([varchar](8),[PaymentDate],(112))+left(upper([Mode]),(1)))+right('000000'+CONVERT([varchar](6),[PaymentId]),(6)))", false);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
