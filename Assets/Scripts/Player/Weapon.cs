using System;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>How a gun is held: one arm straight out, stocked in both hands, or low at the hip in both hands.</summary>
    public enum HoldPose { OneHand, Shoulder, Hip, Melee }

    /// <summary>One kind of gun: its model in the player's hand and how it behaves. Built by <see cref="WeaponBuilder"/>.</summary>
    [Serializable]
    public class Weapon
    {
        public string name;
        public GameObject model;
        public Transform muzzle;
        public Transform foregrip;              // where the left hand goes (two-handed guns)
        public Transform barrels;               // spun while firing (minigun)
        public HoldPose pose;

        public int magazine = 12;
        public int pellets = 1;                 // shots per pull of the trigger (shotgun)
        public bool automatic;                  // keeps firing while the button is held
        public bool rocket;                     // fires a rocket instead of a bullet
        public bool flame;                      // sprays fire
        public bool melee;                      // swung rather than fired: interval is how long a swing takes
        public bool energy;                     // a glowing blade, which hums and scorches
        public float reach = 2f;                // how far from the chest a swing lands
        public float smash = 0.4f;              // damage to what it hits: 1 goes through a wall
        public float interval = 0.18f, reload = 1.3f, spinUp;
        public float range = 250f;
        public float spread;                    // degrees; halved when aiming in
        public float impulse = 40f;             // N·s given to whatever is hit, per pellet
        public float maxKnockMass = 60f;        // heaviest standing prop it can knock loose
        public float recoil = 1.4f;             // degrees of kick
        public float zoom = 20f;                // how much the view narrows when aiming in

        /// <summary>Health taken from another player, out of 100, per pellet or swing. (A rocket's explosion does its own.)</summary>
        public float Damage => melee ? 24f + impulse * 0.13f + (energy ? 12f : 0f) : flame ? 3f : rocket ? 0f : impulse * 0.42f;

        public float soundSeconds = 0.35f, soundDecay = 22f, soundBody = 0.25f, soundVolume = 0.9f;
    }
}
