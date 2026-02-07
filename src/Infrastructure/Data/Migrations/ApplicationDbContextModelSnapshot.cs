using System;
using LmsApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace LmsApi.Infrastructure.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
partial class ApplicationDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasAnnotation("ProductVersion", "10.0.2")
            .HasAnnotation("Relational:MaxIdentifierLength", 128);

        SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

        modelBuilder.Entity("LmsApi.Domain.Entities.Course", b =>
        {
            b.Property<Guid>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uniqueidentifier");
            b.Property<string>("Title")
                .IsRequired()
                .HasMaxLength(200)
                .HasColumnType("nvarchar(200)");
            b.Property<string>("Description")
                .HasMaxLength(2000)
                .HasColumnType("nvarchar(2000)");
            b.Property<int>("Credits")
                .HasColumnType("int");
            b.Property<bool>("IsActive")
                .HasColumnType("bit");
            b.Property<DateTime>("CreatedAtUtc")
                .HasColumnType("datetime2");
            b.Property<DateTime?>("UpdatedAtUtc")
                .HasColumnType("datetime2");
            b.HasKey("Id");
            b.ToTable("Courses");
        });

        modelBuilder.Entity("LmsApi.Domain.Entities.Enrollment", b =>
        {
            b.Property<Guid>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uniqueidentifier");
            b.Property<Guid>("UserId")
                .HasColumnType("uniqueidentifier");
            b.Property<Guid>("CourseId")
                .HasColumnType("uniqueidentifier");
            b.Property<DateTime>("EnrolledAtUtc")
                .HasColumnType("datetime2");
            b.Property<int>("Status")
                .HasColumnType("int");
            b.HasKey("Id");
            b.HasIndex("CourseId");
            b.HasIndex("UserId", "CourseId");
            b.ToTable("Enrollments");
        });

        modelBuilder.Entity("LmsApi.Domain.Entities.RefreshToken", b =>
        {
            b.Property<Guid>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uniqueidentifier");
            b.Property<Guid>("UserId")
                .HasColumnType("uniqueidentifier");
            b.Property<string>("Token")
                .IsRequired()
                .HasMaxLength(500)
                .HasColumnType("nvarchar(500)");
            b.Property<DateTime>("ExpiresAtUtc")
                .HasColumnType("datetime2");
            b.Property<DateTime>("CreatedAtUtc")
                .HasColumnType("datetime2");
            b.Property<string>("ReplacedByToken")
                .HasMaxLength(500)
                .HasColumnType("nvarchar(500)");
            b.Property<DateTime?>("RevokedAtUtc")
                .HasColumnType("datetime2");
            b.HasKey("Id");
            b.HasIndex("Token");
            b.HasIndex("UserId");
            b.ToTable("RefreshTokens");
        });

        modelBuilder.Entity("LmsApi.Domain.Entities.User", b =>
        {
            b.Property<Guid>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uniqueidentifier");
            b.Property<string>("Email")
                .IsRequired()
                .HasMaxLength(256)
                .HasColumnType("nvarchar(256)");
            b.Property<string>("PasswordHash")
                .IsRequired()
                .HasMaxLength(500)
                .HasColumnType("nvarchar(500)");
            b.Property<string>("FirstName")
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnType("nvarchar(100)");
            b.Property<string>("LastName")
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnType("nvarchar(100)");
            b.Property<string>("Role")
                .IsRequired()
                .HasMaxLength(50)
                .HasColumnType("nvarchar(50)");
            b.Property<DateTime>("CreatedAtUtc")
                .HasColumnType("datetime2");
            b.Property<DateTime?>("UpdatedAtUtc")
                .HasColumnType("datetime2");
            b.HasKey("Id");
            b.HasIndex("Email")
                .IsUnique();
            b.ToTable("Users");
        });

        modelBuilder.Entity("LmsApi.Domain.Entities.Enrollment", b =>
        {
            b.HasOne("LmsApi.Domain.Entities.Course", "Course")
                .WithMany("Enrollments")
                .HasForeignKey("CourseId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
            b.HasOne("LmsApi.Domain.Entities.User", "User")
                .WithMany("Enrollments")
                .HasForeignKey("UserId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });

        modelBuilder.Entity("LmsApi.Domain.Entities.RefreshToken", b =>
        {
            b.HasOne("LmsApi.Domain.Entities.User", "User")
                .WithMany("RefreshTokens")
                .HasForeignKey("UserId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
        });
    }
}
