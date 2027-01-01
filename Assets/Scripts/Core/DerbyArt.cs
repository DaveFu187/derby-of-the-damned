using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// Slices the roster sprite sheet (Resources/DerbyArt/dotd_roster_sheet) into 64x64
    /// sprites at runtime and maps skaters to rows and 8 facing directions.
    /// Sheet layout: 8 columns (S, SE, E, NE, N, NW, W, SW) x 10 rows (top to bottom:
    /// ozzy, abbot, pickles, jersey, chupa, mummy, bones, vlad, ghoul, brute).
    /// </summary>
    public static class DerbyArt
    {
        public const string ResourcePath = "DerbyArt/dotd_roster_sheet";

        /// <summary>Pixels per world unit: 64 px cell / 4.8 ft tall = 13.33 px per foot.</summary>
        public const float PixelsPerUnit = DerbyConstants.RosterCellPixels / DerbyConstants.SpriteCellFeet;

        private static Texture2D _sheet;
        private static Sprite[,] _sprites;
        private static bool _loadTried;

        public static bool SheetAvailable
        {
            get
            {
                EnsureLoaded();
                return _sheet != null;
            }
        }

        public static Texture2D Sheet
        {
            get
            {
                EnsureLoaded();
                return _sheet;
            }
        }

        private static void EnsureLoaded()
        {
            if (_loadTried) return;
            _loadTried = true;

            _sheet = Resources.Load<Texture2D>(ResourcePath);
            if (_sheet == null)
            {
                Debug.LogWarning("Derby of the Damned: roster sheet not found at Resources/" + ResourcePath + ". Falling back to graybox capsules.");
            }
        }

        /// <summary>
        /// Row on the sheet for a skater. Cryptids: ozzy (jammer), abbot (pivot),
        /// pickles, jersey, chupa. Ghastly Monsters: mummy (jammer), vlad (pivot),
        /// bones, ghoul, brute. Slots are 0 = jammer, 1 = pivot, 2..4 = blockers.
        /// </summary>
        public static int RowFor(TeamId team, int teamSlot)
        {
            // Bench skater (slot 5) has no sheet row yet: reuse the pivot's sprite.
            // The ten rows already wired for slots 0..4 are unchanged.
            if (teamSlot == DerbyConstants.BenchSlot)
            {
                return team == TeamId.Cryptids ? 1 : 7;
            }

            if (team == TeamId.Cryptids)
            {
                // Slots 0..4 -> ozzy 0, abbot 1, pickles 2, jersey 3, chupa 4.
                return Mathf.Clamp(teamSlot, 0, 4);
            }

            // Ghastly slots 0..4 -> mummy 5, vlad 7, bones 6, ghoul 8, brute 9.
            switch (teamSlot)
            {
                case 0: return 5; // mummy - jammer
                case 1: return 7; // vlad - pivot
                case 2: return 6; // bones
                case 3: return 8; // ghoul
                default: return 9; // brute
            }
        }

        /// <summary>Row for a skater who swapped in from the bench: keeps the pivot sprite.</summary>
        public static int BenchRowFor(TeamId team)
        {
            return RowFor(team, DerbyConstants.BenchSlot);
        }

        /// <summary>
        /// Pass 9: art row for a substitute who comes in for a rink slot. The incoming skater
        /// wears the outgoing slot's monster art, so a team never shows two of the same monster
        /// on the rink (the old bench row duplicated the pivot, so Vlad could appear twice).
        /// </summary>
        public static int SubIncomingRow(int outgoingRow)
        {
            return Mathf.Clamp(outgoingRow, 0, DerbyConstants.RosterRows - 1);
        }

        public static Sprite GetSprite(int row, int directionIndex)
        {
            EnsureLoaded();
            if (_sheet == null) return null;

            row = Mathf.Clamp(row, 0, DerbyConstants.RosterRows - 1);
            int dir = Mathf.Clamp(directionIndex, 0, DerbyConstants.RosterColumns - 1);

            if (_sprites == null) _sprites = new Sprite[DerbyConstants.RosterRows, DerbyConstants.RosterColumns];
            if (_sprites[row, dir] != null) return _sprites[row, dir];

            const int cell = DerbyConstants.RosterCellPixels;
            float x = dir * cell;
            // Unity texture Y = 0 is the bottom row. Sheet row 0 (ozzy) is the top row.
            float y = (DerbyConstants.RosterRows - 1 - row) * cell;
            if (x + cell > _sheet.width || y + cell > _sheet.height) return null;

            Sprite sprite = Sprite.Create(
                _sheet,
                new Rect(x, y, cell, cell),
                new Vector2(0.5f, 0.5f),
                PixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            sprite.name = "DerbyRoster_r" + row + "_d" + dir;
            _sprites[row, dir] = sprite;
            return sprite;
        }

        /// <summary>
        /// Nearest of the 8 sheet directions for a skater's flat facing, seen through the
        /// camera. Direction 0 = south (bottom of the screen), then clockwise on screen:
        /// south, south-east, east, north-east, north, north-west, west, south-west.
        /// </summary>
        public static int DirectionIndex(Vector3 flatForward, Quaternion cameraRotation)
        {
            Vector3 right = DerbyControls.ScreenRightFlat(cameraRotation);
            Vector3 up = DerbyControls.ScreenUpFlat(cameraRotation);

            float x = Vector3.Dot(flatForward, right);
            float y = Vector3.Dot(flatForward, up);
            if (x * x + y * y < 0.000001f) return 0;

            // 0 deg = north (top of screen), 90 = east (screen right).
            float angle = Mathf.Atan2(x, y) * Mathf.Rad2Deg;
            int step = Mathf.RoundToInt(angle / 45f);
            int index = 4 - step;
            index %= 8;
            if (index < 0) index += 8;
            return index;
        }
    }
}
