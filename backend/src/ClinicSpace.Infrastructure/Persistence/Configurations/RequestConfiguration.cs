using ClinicSpace.Domain.Requests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSpace.Infrastructure.Persistence.Configurations;

internal sealed class ClinicalSpaceRequestConfiguration : IEntityTypeConfiguration<ClinicalSpaceRequest>
{
    public void Configure(EntityTypeBuilder<ClinicalSpaceRequest> builder)
    {
        builder.ToTable("ClinicalSpaceRequests", t =>
        {
            t.HasCheckConstraint("CK_ClinicalSpaceRequests_Status", "[Status] IN ('Submitted', 'Accepted', 'Rejected')");
            t.HasCheckConstraint("CK_ClinicalSpaceRequests_EndAfterStart", "[EndUtc] > [StartUtc]");

            // A decision is recorded if and only if the request has been decided.
            t.HasCheckConstraint(
                "CK_ClinicalSpaceRequests_DecisionConsistent",
                "([Status] = 'Submitted' AND [DecidedById] IS NULL AND [DecidedAtUtc] IS NULL) OR ([Status] <> 'Submitted' AND [DecidedById] IS NOT NULL AND [DecidedAtUtc] IS NOT NULL)");

            // Rejections must carry a reason for the requester.
            t.HasCheckConstraint("CK_ClinicalSpaceRequests_RejectionHasReason", "[Status] <> 'Rejected' OR [DecisionComment] IS NOT NULL");
        });

        builder.HasKey(r => r.Id);
        builder.Ignore(r => r.Reference);

        builder.Property(r => r.CostCode).HasMaxLength(ClinicalSpaceRequest.CostCodeMaxLength).IsRequired();
        builder.Property(r => r.BudgetHolderName).HasMaxLength(ClinicalSpaceRequest.BudgetHolderNameMaxLength).IsRequired();
        builder.Property(r => r.BudgetHolderEmail).HasMaxLength(ClinicalSpaceRequest.BudgetHolderEmailMaxLength).IsRequired();
        builder.Property(r => r.AdditionalRequirements).HasMaxLength(ClinicalSpaceRequest.AdditionalRequirementsMaxLength);
        builder.Property(r => r.DecisionComment).HasMaxLength(ClinicalSpaceRequest.DecisionCommentMaxLength);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(r => r.Version).IsConcurrencyToken();

        builder.HasOne(r => r.Requester)
            .WithMany()
            .HasForeignKey(r => r.RequesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.DecidedBy)
            .WithMany()
            .HasForeignKey(r => r.DecidedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Building)
            .WithMany()
            .HasForeignKey(r => r.BuildingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(r => r.StatusHistory)
            .WithOne(h => h.Request)
            .HasForeignKey(h => h.RequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(r => r.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Supports "My Requests" and the default admin list ordering / status filter.
        builder.HasIndex(r => new { r.RequesterId, r.CreatedAtUtc });
        builder.HasIndex(r => new { r.Status, r.CreatedAtUtc });
        builder.HasIndex(r => r.StartUtc);
    }
}

internal sealed class RequestStatusChangeConfiguration : IEntityTypeConfiguration<RequestStatusChange>
{
    public void Configure(EntityTypeBuilder<RequestStatusChange> builder)
    {
        builder.ToTable("RequestStatusChanges", t =>
        {
            t.HasCheckConstraint("CK_RequestStatusChanges_FromStatus", "[FromStatus] IS NULL OR [FromStatus] IN ('Submitted', 'Accepted', 'Rejected')");
            t.HasCheckConstraint("CK_RequestStatusChanges_ToStatus", "[ToStatus] IN ('Submitted', 'Accepted', 'Rejected')");
        });
        builder.HasKey(h => h.Id);
        builder.Property(h => h.FromStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.ToStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(h => h.Comment).HasMaxLength(RequestStatusChange.CommentMaxLength);

        builder.HasOne(h => h.ChangedBy)
            .WithMany()
            .HasForeignKey(h => h.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(h => new { h.RequestId, h.ChangedAtUtc });
    }
}
