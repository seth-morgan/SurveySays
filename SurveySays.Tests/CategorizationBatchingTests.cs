using SurveySays.Services;

namespace SurveySays.Tests;

/// <summary>
/// Unit tests for the phase 1 sample rule and the phase 2 batch rule.
/// </summary>
public class CategorizationBatchingTests
{
    [Fact]
    public void SelectPhase1Sample_FortyOrFewer_ReturnsEveryPendingAnswer()
    {
        var pending = CreatePending(40);

        var sample = CategorizationBatching.SelectPhase1Sample(pending);

        Assert.Equal(40, sample.Count);
        Assert.Equal(pending.Select(item => item.Key), sample.Select(item => item.Key));
    }

    [Fact]
    public void SelectPhase1Sample_MoreThanForty_ReturnsFortyEvenlySpacedAnswersIncludingEnds()
    {
        var pending = CreatePending(100);

        var sample = CategorizationBatching.SelectPhase1Sample(pending);

        Assert.Equal(CategorizationBatching.Phase1SampleSize, sample.Count);
        Assert.Equal(pending[0].Key, sample[0].Key);
        Assert.Equal(pending[^1].Key, sample[^1].Key);
        Assert.Equal(sample.Count, sample.Select(item => item.Key).Distinct().Count());
        Assert.All(sample, item => Assert.Contains(item, pending));
    }

    [Fact]
    public void SelectPhase1Sample_FortyOne_ReturnsFortyAnswers()
    {
        var pending = CreatePending(41);

        var sample = CategorizationBatching.SelectPhase1Sample(pending);

        Assert.Equal(40, sample.Count);
        Assert.Equal(1, sample[0].Key);
        Assert.Equal(41, sample[^1].Key);
    }

    [Fact]
    public void SplitPhase2Batches_Empty_ReturnsNoBatches()
    {
        var batches = CategorizationBatching.SplitPhase2Batches([]);

        Assert.Empty(batches);
    }

    [Fact]
    public void SplitPhase2Batches_FiftyOrFewer_ReturnsOneBatch()
    {
        var pending = CreatePending(50);

        var batches = CategorizationBatching.SplitPhase2Batches(pending);

        Assert.Single(batches);
        Assert.Equal(50, batches[0].Count);
    }

    [Fact]
    public void SplitPhase2Batches_MoreThanFifty_SplitsIntoConsecutiveBatchesOfFifty()
    {
        var pending = CreatePending(120);

        var batches = CategorizationBatching.SplitPhase2Batches(pending);

        Assert.Equal(3, batches.Count);
        Assert.Equal(50, batches[0].Count);
        Assert.Equal(50, batches[1].Count);
        Assert.Equal(20, batches[2].Count);
        Assert.Equal(1, batches[0][0].Key);
        Assert.Equal(50, batches[0][^1].Key);
        Assert.Equal(51, batches[1][0].Key);
        Assert.Equal(101, batches[2][0].Key);
        Assert.Equal(120, batches[2][^1].Key);
    }

    private static List<KeyValuePair<int, string>> CreatePending(int count)
    {
        return Enumerable.Range(1, count)
            .Select(id => new KeyValuePair<int, string>(id, $"answer {id}"))
            .ToList();
    }
}
