using Vermines.CardSystem.Elements;

namespace Vermines.UI.Shop
{
    public class ShopCardEntry
    {
        public ICard Data;
        public bool IsNew;
        public int StackCount;

        /// <summary>
        /// Courtyard: number of cards under this one in its slot.
        /// </summary>
        public int CoveredCount;

        public ShopCardEntry(ICard data, bool isNew = false, int stackCount = 1, int coveredCount = 0)
        {
            Data = data;
            IsNew = isNew;
            StackCount = stackCount;
            CoveredCount = coveredCount;
        }
    }
}
