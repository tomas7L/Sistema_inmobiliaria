using Inmobiliaria.Domain.Parties;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inmobiliaria.Infrastructure.Persistence.Configurations;

/// <summary>party-registry: DNI and CUIL are unique when present, and each kind holds its own fields and no other (personas-juridicas design D1).</summary>
public sealed class PartyConfiguration : IEntityTypeConfiguration<Party>
{
    public void Configure(EntityTypeBuilder<Party> builder)
    {
        builder.ToTable("parties", t => t.HasCheckConstraint(
            "ck_parties_kind",
            "(kind = 'Person' AND first_name IS NOT NULL AND last_name IS NOT NULL AND business_name IS NULL)"
            + " OR (kind = 'Company' AND business_name IS NOT NULL AND cuil IS NOT NULL"
            + " AND first_name IS NULL AND last_name IS NULL AND dni IS NULL)"));

        builder.HasKey(p => p.Id);

        // The default stays in the database, so the version before companies can still insert persons (design D2).
        builder.Property(p => p.Kind)
            .HasConversion<string>()
            .HasMaxLength(16)
            .HasDefaultValue(PartyKind.Person)
            .IsRequired();

        builder.HasIndex(p => p.Dni)
            .IsUnique()
            .HasFilter("dni IS NOT NULL")
            .HasDatabaseName("ix_parties_dni");

        builder.HasIndex(p => p.Cuil)
            .IsUnique()
            .HasFilter("cuil IS NOT NULL")
            .HasDatabaseName("ix_parties_cuil");
    }
}
