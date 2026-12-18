// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public class VirtualList<T> : List<T> where T : Entity
    {
        public static readonly int NotInList = -1;
        public int TotalCount { get; private set; }
        public int StartIndex { get; private set; }
        public int ListHeight { get; private set; }
        public int ItemHeight { get; private set; }

        public VirtualList(int totalCount, int startIndex, List<T> list)
        {
            TotalCount = totalCount;
            StartIndex = startIndex;
            AddRange(list);
        }
    }
}
