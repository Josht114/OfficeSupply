using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>One thing a board and its rider can be doing; its number is also what other players are sent.</summary>
    public class Trick
    {
        public string Name;
        public int Points;
        public float Time = 0.45f;                  // a flip's length
        public float Roll, Yaw, Pitch;              // a flip's turns, or how a grab tilts the board, in degrees
        public Vector3 Hold;                        // where a grab takes hold of the board
        public bool FrontHand;
    }

    /// <summary>
    /// How a board and the person on it are posed: crouching, flips, grabs, manuals, grinds and falling off. Shown the
    /// same way for this player and for others. <see cref="SkateTricks"/> decides what to do; this only draws it.
    /// </summary>
    public class BoardStance
    {
        public const byte None = 0, FirstFlip = 1, FirstGrab = 9, Crouching = 17, Manual = 18, NoseManual = 19,
            FiftyFifty = 20, Nosegrind = 21, FiveO = 22, Boardslide = 23, Fallen = 24;

        static Trick Flip(string name, int points, float time, float roll, float yaw, float pitch = 0f)
            => new Trick { Name = name, Points = points, Time = time, Roll = roll, Yaw = yaw, Pitch = pitch };
        static Trick Grab(string name, int points, bool frontHand, float x, float z, float roll, float pitch)
            => new Trick { Name = name, Points = points, FrontHand = frontHand, Hold = new Vector3(x, 0.12f, z), Roll = roll, Pitch = pitch };

        /// <summary>By number. Flips and grabs come in the order of <see cref="Direction"/>.</summary>
        public static readonly Trick[] All =
        {
            new Trick { Name = "" },
            Flip("Impossible", 150, 0.5f, 0f, 0f, 360f), Flip("Inward Heelflip", 350, 0.55f, -360f, 180f),
            Flip("Heelflip", 100, 0.42f, -360f, 0f), Flip("Varial Heelflip", 300, 0.5f, -360f, -180f),
            Flip("Pop Shove-It", 100, 0.4f, 0f, 180f), Flip("Varial Kickflip", 300, 0.5f, 360f, 180f),
            Flip("Kickflip", 100, 0.42f, 360f, 0f), Flip("Hardflip", 350, 0.55f, 360f, -180f),
            Grab("Nosegrab", 200, true, 0f, 0.4f, 0f, -14f), Grab("Mute", 250, true, 0.1f, 0.12f, -10f, 0f),
            Grab("Indy", 200, false, 0.1f, -0.05f, -8f, 0f), Grab("Stalefish", 300, false, -0.1f, -0.1f, 14f, 0f),
            Grab("Tailgrab", 200, false, 0f, -0.4f, 0f, 14f), Grab("Method", 300, true, -0.1f, 0.1f, 28f, 0f),
            Grab("Melon", 200, true, -0.1f, 0.05f, 12f, 0f), Grab("Japan Air", 350, true, 0.1f, 0.18f, 18f, 16f),
            new Trick { Name = "" },
            new Trick { Name = "Manual", Points = 100 }, new Trick { Name = "Nose Manual", Points = 100 },
            new Trick { Name = "50-50", Points = 100 }, new Trick { Name = "Nosegrind", Points = 150 },
            new Trick { Name = "5-0", Points = 150 }, new Trick { Name = "Boardslide", Points = 200 },
            new Trick { Name = "" },
        };

        /// <summary>0 up, then clockwise in eighths; <paramref name="neutral"/> if nothing is pressed.</summary>
        public static int Direction(Vector2 stick, int neutral)
            => stick.sqrMagnitude < 0.16f ? neutral : Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(stick.x, stick.y) * Mathf.Rad2Deg, 360f) / 45f) % 8;

        public byte Code { get; private set; }
        /// <summary>Seconds since it started.</summary>
        public float Since { get; private set; }
        /// <summary>-1 to 1: how far off balance (only known for this player).</summary>
        public float Balance;

        /// <summary>For the rider: how low they are, how far their feet have come up, and how much of a grab they've made.</summary>
        public float Crouch { get; private set; }
        public float Lift { get; private set; }
        public float Reaching { get; private set; }
        public bool FrontHand { get; private set; }
        public Vector3 HoldPoint => board.TransformPoint(hold);

        public bool IsFlip => Code >= FirstFlip && Code < FirstGrab;
        public bool IsGrab => Code >= FirstGrab && Code < Crouching;
        public bool IsGrind => Code >= FiftyFifty && Code <= Boardslide;
        public Trick Now => All[Code];

        readonly Transform lean, board, mount;
        readonly Vector3 mountAt;
        readonly Quaternion mountTurn;
        float pitch, slide, fall;
        Vector3 hold;

        public BoardStance(Transform lean, Transform mount)
        {
            this.lean = lean;
            this.mount = mount;
            mountAt = mount.localPosition;
            mountTurn = mount.localRotation;
            // Everything but the rider goes in a group of its own, so the board can spin under their feet
            board = lean.Find("Board");
            if (board != null) return;
            var parts = new List<Transform>();
            foreach (Transform t in lean) if (t != mount) parts.Add(t);
            board = Shapes.Group(lean, "Board");
            board.gameObject.layer = lean.gameObject.layer;
            foreach (var t in parts) t.SetParent(board, true);
        }

        public void Set(byte code)
        {
            if (code == Code || code >= All.Length) return;
            Code = code;
            Since = 0f;
            Balance = 0f;
            if (!IsGrab) return;
            hold = Now.Hold;
            FrontHand = Now.FrontHand;
        }

        public void Reset()
        {
            Set(None);
            Crouch = Lift = Reaching = pitch = slide = fall = 0f;
            lean.localPosition = board.localPosition = Vector3.zero;
            lean.localRotation = board.localRotation = Quaternion.identity;
            mount.localPosition = mountAt;
            mount.localRotation = mountTurn;
        }

        /// <param name="roll">Leaning into a turn, in degrees.</param>
        public void Update(float dt, float roll)
        {
            Since += dt;
            float ease = 1f - Mathf.Exp(-14f * dt);
            float low = IsGrab ? 1f : Code == Crouching ? Mathf.Clamp01(0.3f + Since) : IsGrind ? 0.55f : IsFlip ? 0.3f : Code == Manual || Code == NoseManual ? 0.35f : 0f;
            Crouch = Mathf.Lerp(Crouch, low, ease);
            Reaching = Mathf.Lerp(Reaching, IsGrab ? 1f : 0f, ease);
            fall = Mathf.MoveTowards(fall, Code == Fallen ? 1f : 0f, dt * 3.5f);

            float hop = 0f;
            var turn = Quaternion.identity;
            if (IsFlip)
            {
                float p = Mathf.Clamp01(Since / Now.Time);
                hop = Mathf.Sin(p * Mathf.PI);
                turn = Quaternion.Euler(0f, Now.Yaw * p, 0f) * Quaternion.Euler(Now.Pitch * p, 0f, 0f) * Quaternion.Euler(0f, 0f, Now.Roll * p);
            }
            else if (IsGrab) turn = Quaternion.Euler(Now.Pitch, 0f, Now.Roll);
            Lift = hop * 0.24f + Reaching * 0.25f;
            board.localRotation = IsFlip ? turn : Quaternion.Slerp(board.localRotation, turn, ease);
            // Turn it about its own middle, and bring it up to the feet when it's held
            var middle = new Vector3(0f, 0.1f, 0f);
            board.localPosition = middle + Vector3.up * (hop * 0.1f + Reaching * 0.25f) - board.localRotation * middle;

            // Up on two wheels, tipping about the pair that's still down
            float tilt = Code == Manual || Code == FiveO ? -15f : Code == NoseManual || Code == Nosegrind ? 15f : 0f;
            float wobble = Code == Manual || Code == NoseManual ? Balance * -6f : 0f;
            pitch = Mathf.Lerp(pitch, tilt + wobble, ease);
            slide = Mathf.Lerp(slide, Code == Boardslide ? 90f : 0f, ease);
            if (IsGrind) roll = -Balance * 16f;
            var tip = Quaternion.Euler(pitch, 0f, roll);
            var wheels = new Vector3(0f, 0f, pitch < 0f ? -0.22f : 0.22f) * Mathf.Clamp01(Mathf.Abs(pitch) / 10f);
            lean.localPosition = wheels - tip * wheels;
            lean.localRotation = tip * Quaternion.Euler(0f, slide, 0f);

            // Over the front of the board
            float down = fall * fall * (3f - 2f * fall);
            mount.localPosition = mountAt + new Vector3(0f, 0.1f, 0.2f) * down;
            mount.localRotation = Quaternion.Euler(84f * down, 0f, 0f) * mountTurn;
        }
    }
}
