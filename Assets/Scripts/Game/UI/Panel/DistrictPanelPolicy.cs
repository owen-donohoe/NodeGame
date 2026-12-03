using NodeWar.Simulation;

namespace NodeWar.UI
{
    public static class DistrictPanelPolicy
    {
        // True if this district has an action a player can take from a panel.
        public static bool IsFunctional(DistrictType district)
        {
            switch (district)
            {
                case DistrictType.Village:
                case DistrictType.Workshop:
                case DistrictType.Storehouse:
                case DistrictType.Town:
                case DistrictType.Infirmary:
                case DistrictType.Fortress:
                case DistrictType.Core:        // respawn (by convention, see above)
                case DistrictType.Forge:       // SetAllocation
                case DistrictType.Camp:        // Equip
                case DistrictType.Barracks:    // Equip
                case DistrictType.Arsenal:     // Equip
                case DistrictType.Sanctuary:   // Equip
                    return true;

                // Farm, Mine, Market -- no action; HasOnNodeState covers their
                //                       sheet, and only for their own owner
                // Village         -- passive spawn bonus
                // Shrine          -- passive heal, no equip
                // Watchtower      -- passive vision
                // Rampart         -- passive max-HP bonus
                // None            -- crossroads, no state and no action
                default:
                    return false;
            }
        }

        // Districts that carry per-node state a player will want to read even
        // though they have no action: worker presence and task progress. These
        // are the ones the on-node display exists for, and the ones HasSheet
        // opens a sheet for when the viewer owns them.
        // Kept separate from IsFunctional because "has nothing to press" and
        // "has nothing to show" are different questions, and a crossroads is
        // the only district where both answers are no.
        public static bool HasOnNodeState(DistrictType district)
        {
            switch (district)
            {
                case DistrictType.Farm:
                case DistrictType.Mine:
                case DistrictType.Market:
                case DistrictType.Storehouse:
                    return true;

                default:
                    return false;
            }
        }

        // True if a tap on this node should open a sheet for the given
        // viewer.
        // A functional district opens for anyone once it is owned -- there is
        // something worth reading even for an enemy's Forge or Core. A
        // Farm, Mine or Market opens only for its own owner: it has no
        // action either way, so the only reason to cover the board with one
        // is to read state that belongs to you.
        public static bool HasSheet(NodeData node, int viewerID)
        {
            if (IsFunctional(node.districtType)) return node.ownerID != -1;
            if (HasOnNodeState(node.districtType)) return node.ownerID == viewerID;
            return false;
        }
    }
}
