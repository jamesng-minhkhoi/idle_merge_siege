using System;
using System.Collections.Generic;

namespace IMS.Domain
{
    public enum CellKind
    {
        Board = 0,
        Reserve = 1
    }

    public struct CellRef : IEquatable<CellRef>
    {
        public CellKind Kind { get; }
        public int Index { get; }

        public CellRef(CellKind kind, int index)
        {
            Kind = kind;
            Index = index;
        }

        public static CellRef Board(int slot)
        {
            return new CellRef(CellKind.Board, slot);
        }

        public static CellRef Reserve(int slot)
        {
            return new CellRef(CellKind.Reserve, slot);
        }

        public bool Equals(CellRef other)
        {
            return Kind == other.Kind && Index == other.Index;
        }

        public override bool Equals(object obj)
        {
            return obj is CellRef && Equals((CellRef)obj);
        }

        public override int GetHashCode()
        {
            return ((int)Kind * 397) ^ Index;
        }

        public static bool operator ==(CellRef left, CellRef right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(CellRef left, CellRef right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return Kind == CellKind.Board ? ("B" + Index) : ("R" + Index);
        }
    }

    public static class BoardGeometry
    {
        public const int BoardSlotCount = 8;
        public const int ReserveSlotCount = 2;
        public const int ColumnCount = 4;
        public const int RowCount = 2;

        private static readonly int[] OpeningOrderL1ToL5 = new int[] { 1, 2, 0, 3, 5, 6, 4, 7 };
        private static readonly int[] OpeningOrderL6Plus = new int[] { 1, 2, 5, 6, 0, 4, 3, 7 };

        public static int RowOf(int slot)
        {
            return slot / ColumnCount;
        }

        public static int ColOf(int slot)
        {
            return slot % ColumnCount;
        }

        public static int SlotOf(int row, int col)
        {
            return row * ColumnCount + col;
        }

        public static bool IsValidBoardSlot(int slot)
        {
            return slot >= 0 && slot < BoardSlotCount;
        }

        public static bool IsValidReserveSlot(int slot)
        {
            return slot >= 0 && slot < ReserveSlotCount;
        }

        public static bool IsValidCell(CellRef cell)
        {
            return cell.Kind == CellKind.Board
                ? IsValidBoardSlot(cell.Index)
                : IsValidReserveSlot(cell.Index);
        }

        public static int[] GetOpenSlots(int level, int slotCount)
        {
            int[] order = level <= 5 ? OpeningOrderL1ToL5 : OpeningOrderL6Plus;
            int count = FixedMath.Clamp(slotCount, 0, BoardSlotCount);
            int[] result = new int[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = order[i];
            }
            return result;
        }

        public static bool IsSlotOpen(int level, int slotCount, int slot)
        {
            if (!IsValidBoardSlot(slot))
            {
                return false;
            }
            int[] open = GetOpenSlots(level, slotCount);
            for (int i = 0; i < open.Length; i++)
            {
                if (open[i] == slot)
                {
                    return true;
                }
            }
            return false;
        }

        public static int CellManhattanDistance(int slotA, int slotB)
        {
            int dr = Math.Abs(RowOf(slotA) - RowOf(slotB));
            int dc = Math.Abs(ColOf(slotA) - ColOf(slotB));
            return dr + dc;
        }

        public static bool AreOrthogonallyAdjacent(int slotA, int slotB)
        {
            return CellManhattanDistance(slotA, slotB) == 1;
        }

        public static int[] GetOrthogonalNeighbors(int slot)
        {
            int row = RowOf(slot);
            int col = ColOf(slot);
            var list = new List<int>(4);
            if (row > 0)
            {
                list.Add(SlotOf(row - 1, col));
            }
            if (row < RowCount - 1)
            {
                list.Add(SlotOf(row + 1, col));
            }
            if (col > 0)
            {
                list.Add(SlotOf(row, col - 1));
            }
            if (col < ColumnCount - 1)
            {
                list.Add(SlotOf(row, col + 1));
            }
            list.Sort();
            return list.ToArray();
        }
    }

    public static class UnlockRules
    {
        public static List<string> GetUnlockedUnits(int level)
        {
            var list = new List<string>();
            if (level >= 1)
            {
                list.Add("E02");
            }
            if (level >= 5)
            {
                list.Add("E01");
            }
            if (level >= 6)
            {
                list.Add("E03");
            }
            if (level >= 8)
            {
                list.Add("G01");
                list.Add("G02");
                list.Add("G04");
            }
            if (level >= 12)
            {
                list.Add("G03");
            }
            if (level >= 13)
            {
                list.Add("E04");
            }
            if (level >= 21)
            {
                list.Add("F01");
                list.Add("F02");
                list.Add("F03");
                list.Add("F04");
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        public static List<Faction> GetUnlockedPacks(int level)
        {
            var list = new List<Faction>();
            if (level >= 1)
            {
                list.Add(Faction.Ember);
            }
            if (level >= 8)
            {
                list.Add(Faction.Grove);
            }
            if (level >= 21)
            {
                list.Add(Faction.Frost);
            }
            return list;
        }

        public static int GetPackUnlockLevel(Faction pack)
        {
            switch (pack)
            {
                case Faction.Ember: return 1;
                case Faction.Grove: return 8;
                case Faction.Frost: return 21;
                default: return int.MaxValue;
            }
        }

        public static bool IsPackUnlocked(Faction pack, int level)
        {
            return level >= GetPackUnlockLevel(pack);
        }
    }
}
