namespace Shorthand.UmbracoAnalytics.Seeder;

internal sealed class WeightedPicker<T> {
    private readonly T[] _items;
    private readonly double[] _cumulativeWeights;

    public WeightedPicker(IEnumerable<(T Item, double Weight)> items) {
        var list = items.ToList();
        _items = new T[list.Count];
        _cumulativeWeights = new double[list.Count];

        var total = 0d;
        for(var index = 0; index < list.Count; index++) {
            total += list[index].Weight;
            _items[index] = list[index].Item;
            _cumulativeWeights[index] = total;
        }
    }

    public T Pick(Random random) {
        var value = random.NextDouble() * _cumulativeWeights[^1];
        var index = Array.BinarySearch(_cumulativeWeights, value);
        if(index < 0) {
            index = ~index;
        }

        return _items[Math.Min(index, _items.Length - 1)];
    }
}
