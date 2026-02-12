using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TimescaleApi.Data;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TimescaleApi.Migrations
{
    [DbContext(typeof(AppDbContext))]
    partial class AppDbContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "8.0.0")
                .HasAnnotation("Relational:MaxIdentifierLength", 63);

            NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

            modelBuilder.Entity("TimescaleApi.Models.ResultEntity", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedNever()
                    .HasColumnType("uuid");

                b.Property<double>("AvgExecutionTime")
                    .HasColumnType("double precision");

                b.Property<double>("AvgValue")
                    .HasColumnType("double precision");

                b.Property<double>("DeltaSeconds")
                    .HasColumnType("double precision");

                b.Property<string>("FileName")
                    .IsRequired()
                    .HasColumnType("text");

                b.Property<DateTimeOffset>("FirstStartTime")
                    .HasColumnType("timestamp with time zone");

                b.Property<double>("MaxValue")
                    .HasColumnType("double precision");

                b.Property<double>("MedianValue")
                    .HasColumnType("double precision");

                b.Property<double>("MinValue")
                    .HasColumnType("double precision");

                b.Property<int>("RowCount")
                    .HasColumnType("integer");

                b.Property<DateTimeOffset>("UploadedAt")
                    .HasColumnType("timestamp with time zone");

                b.HasKey("Id");

                b.HasIndex("AvgExecutionTime");

                b.HasIndex("AvgValue");

                b.HasIndex("FileName")
                    .IsUnique();

                b.HasIndex("FirstStartTime");

                b.ToTable("Results");
            });

            modelBuilder.Entity("TimescaleApi.Models.ValueEntity", b =>
            {
                b.Property<long>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("bigint")
                    .HasAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

                b.Property<DateTimeOffset>("Date")
                    .HasColumnType("timestamp with time zone");

                b.Property<double>("ExecutionTime")
                    .HasColumnType("double precision");

                b.Property<string>("FileName")
                    .IsRequired()
                    .HasColumnType("text");

                b.Property<double>("Value")
                    .HasColumnType("double precision");

                b.HasKey("Id");

                b.HasIndex("FileName", "Date");

                b.ToTable("Values");
            });
#pragma warning restore 612, 618
        }
    }
}
