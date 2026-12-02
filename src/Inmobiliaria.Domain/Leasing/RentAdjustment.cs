namespace Inmobiliaria.Domain.Leasing;

/// <summary>
/// One confirmed adjustment to a contract's canon — the append-only history entry (spec
/// "Append-Only Adjustment History"). No public mutator and no public setter anywhere on this
/// type; the only way to produce one is <see cref="Confirm"/>, and <see cref="Contract"/> only
/// ever appends, never replaces (design Decision 6).
/// </summary>
public sealed class RentAdjustment
{
    public Guid Id { get; }
    public Guid ContractId { get; }
    public DateOnly EffectiveDate { get; }
    public decimal PreviousCanon { get; }
    public decimal NewCanon { get; }
    public decimal Coefficient { get; }
    public AdjustmentKind Kind { get; }
    public Guid? CorrectsAdjustmentId { get; }
    public DateTimeOffset ConfirmedAt { get; }

    /// <summary>
    /// The first period this adjustment's canon prices (gestion-de-alquileres design D1): the
    /// month after <see cref="EffectiveDate"/> when it was confirmed late. Null on rows written
    /// before this column existed, which keep pricing from <see cref="EffectiveDate"/> as before;
    /// the table is append-only, so they can never be backfilled.
    /// </summary>
    public DateOnly? AppliesFrom { get; }

    /// <summary>
    /// The difference the summary offered for a late confirmation, or null when none was offered (gestion-de-alquileres
    /// design D6). With <see cref="DifferenceMovementId"/> null too, it was offered and declined: the recorded choice.
    /// </summary>
    public decimal? DifferenceAmount { get; }

    /// <summary>The <see cref="Accounts.MovementKind.AdjustmentDifference"/> charge written for it, when the operator chose to charge it.</summary>
    public Guid? DifferenceMovementId { get; }

    /// <summary>
    /// Who confirmed this adjustment. Nullable here and at the mapped column, because rows
    /// that predate this column stay null forever under the append-only trigger — but
    /// <see cref="Confirm"/>'s <c>confirmedBy</c> parameter is a required, non-nullable
    /// <see cref="Guid"/> (design Decision 8): a NEW row that forgot to name its confirmer is
    /// exactly the defect this asymmetry exists to prevent, so the compiler refuses it at the
    /// one place a null could still be introduced.
    /// </summary>
    public Guid? ConfirmedBy { get; }

    public IReadOnlyList<RentAdjustmentIndexValue> IndexValues { get; }

    /// <summary>
    /// EF Core materialization only. EF writes the mapped properties through their backing
    /// fields and rebuilds <see cref="IndexValues"/> from the persisted rows. It cannot use the
    /// constructor below, because a constructor parameter can never be bound to a navigation.
    /// </summary>
    private RentAdjustment()
    {
        // A mutable List, not `[]`. A collection expression target-typed to IReadOnlyList<T>
        // compiles to a FIXED-SIZE array, and EF fixes a collection navigation up by ADDING the
        // rows it loaded to whatever instance it finds here — which throws against an array.
        // The symptom is that `.Include(a => a.IndexValues)` fails, so the index values behind a
        // confirmed adjustment cannot be loaded in one query at all.
        IndexValues = new List<RentAdjustmentIndexValue>();
    }

    private RentAdjustment(
        Guid id,
        Guid contractId,
        DateOnly effectiveDate,
        decimal previousCanon,
        decimal newCanon,
        decimal coefficient,
        AdjustmentKind kind,
        Guid? correctsAdjustmentId,
        DateTimeOffset confirmedAt,
        Guid confirmedBy,
        IReadOnlyList<RentAdjustmentIndexValue> indexValues,
        DateOnly? appliesFrom,
        decimal? differenceAmount,
        Guid? differenceMovementId)
    {
        Id = id;
        ContractId = contractId;
        EffectiveDate = effectiveDate;
        PreviousCanon = previousCanon;
        NewCanon = newCanon;
        Coefficient = coefficient;
        Kind = kind;
        CorrectsAdjustmentId = correctsAdjustmentId;
        ConfirmedAt = confirmedAt;
        ConfirmedBy = confirmedBy;
        IndexValues = indexValues;
        AppliesFrom = appliesFrom;
        DifferenceAmount = differenceAmount;
        DifferenceMovementId = differenceMovementId;
    }

    /// <summary>
    /// The one factory that produces a confirmed adjustment, and the only place the canon written
    /// to the contract is truncated (design Decision 4): every intermediate value up to
    /// <paramref name="proposal"/> stays untruncated `decimal`, and this is where a whole peso is
    /// finally assigned. <see cref="AdjustmentProposal.TruncatedNewCanon"/> truncates too, but only
    /// a copy shown to the operator; it is never what gets written.
    /// </summary>
    public static RentAdjustment Confirm(
        Guid id,
        Guid contractId,
        AdjustmentProposal proposal,
        DateTimeOffset confirmedAt,
        Guid confirmedBy,
        AdjustmentKind kind = AdjustmentKind.Regular,
        Guid? correctsAdjustmentId = null,
        DateOnly? appliesFrom = null,
        decimal? differenceAmount = null,
        Guid? differenceMovementId = null)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        if (differenceAmount is <= 0m)
        {
            throw new ArgumentException("A difference offered must be a positive amount.", nameof(differenceAmount));
        }

        if (differenceMovementId is not null && differenceAmount is null)
        {
            throw new ArgumentException("A difference charged must be one that was offered.", nameof(differenceMovementId));
        }

        if ((kind == AdjustmentKind.Correction) != (correctsAdjustmentId is not null))
        {
            throw new ArgumentException(
                "Kind must be Correction if, and only if, CorrectsAdjustmentId is set.",
                nameof(correctsAdjustmentId));
        }

        var newCanon = decimal.Truncate(proposal.UntruncatedNewCanon);

        return new RentAdjustment(
            id,
            contractId,
            proposal.EffectiveDate,
            proposal.PreviousCanon,
            newCanon,
            proposal.Coefficient,
            kind,
            correctsAdjustmentId,
            confirmedAt,
            confirmedBy,
            proposal.IndexValues,
            appliesFrom,
            differenceAmount,
            differenceMovementId);
    }
}
