namespace SurveySays.Services;

/// <summary>
/// Sample and batch rules for two-phase Groq categorization.
/// </summary>
public static class CategorizationBatching
{
    /// <summary>
    /// Maximum pending answers sent to Groq when proposing category names.
    /// </summary>
    public const int Phase1SampleSize = 40;

    /// <summary>
    /// Maximum pending answers sent in one assignment call after names are frozen.
    /// </summary>
    public const int Phase2BatchSize = 50;

    /// <summary>
    /// Chooses the phase 1 sample. Pending answers must already be ordered by response id.
    /// When the pending count is at most <see cref="Phase1SampleSize"/>, every answer is included.
    /// Otherwise 40 answers are taken at even indexes, including the first and last pending answers.
    /// </summary>
    public static List<KeyValuePair<int, string>> SelectPhase1Sample(
        IReadOnlyList<KeyValuePair<int, string>> pendingOrderedById)
    {
        if (pendingOrderedById.Count <= Phase1SampleSize)
        {
            return pendingOrderedById.ToList();
        }

        var sample = new List<KeyValuePair<int, string>>(Phase1SampleSize);
        var lastPendingIndex = pendingOrderedById.Count - 1;
        var lastSampleIndex = Phase1SampleSize - 1;

        for (var sampleIndex = 0; sampleIndex < Phase1SampleSize; sampleIndex++)
        {
            var pendingIndex = (int)((long)sampleIndex * lastPendingIndex / lastSampleIndex);
            sample.Add(pendingOrderedById[pendingIndex]);
        }

        return sample;
    }

    /// <summary>
    /// Splits every pending answer into consecutive assignment batches of at most
    /// <see cref="Phase2BatchSize"/>. Phase 1 returns names only, so phase 2 assigns
    /// the full pending set, including answers that appeared in the sample.
    /// </summary>
    public static List<List<KeyValuePair<int, string>>> SplitPhase2Batches(
        IReadOnlyList<KeyValuePair<int, string>> pendingOrderedById)
    {
        var batches = new List<List<KeyValuePair<int, string>>>();

        for (var offset = 0; offset < pendingOrderedById.Count; offset += Phase2BatchSize)
        {
            batches.Add(pendingOrderedById.Skip(offset).Take(Phase2BatchSize).ToList());
        }

        return batches;
    }
}
