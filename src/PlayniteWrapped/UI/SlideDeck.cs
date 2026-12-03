using System.Collections.Generic;

namespace PlayniteWrapped.UI
{
    /// <summary>Navigation state over slides, skipping those with nothing to show.</summary>
    public sealed class SlideDeck
    {
        private readonly IReadOnlyList<bool> hasContent;

        public int Current { get; private set; }
        public int Count => hasContent.Count;

        public SlideDeck(IReadOnlyList<bool> hasContent)
        {
            this.hasContent = hasContent;
            Current = Find(0, +1) ?? 0;
        }

        public bool Next() => Move(+1);
        public bool Previous() => Move(-1);

        public bool JumpTo(int index)
        {
            if (index < 0 || index >= Count || !hasContent[index] || index == Current) return false;
            Current = index;
            return true;
        }

        public void JumpToLast() => Current = Find(Count - 1, -1) ?? Current;

        public bool IsVisible(int index) => hasContent[index];

        private bool Move(int step)
        {
            var target = Find(Current + step, step);
            if (target == null) return false;
            Current = target.Value;
            return true;
        }

        private int? Find(int from, int step)
        {
            for (var i = from; i >= 0 && i < Count; i += step)
                if (hasContent[i]) return i;
            return null;
        }
    }
}
