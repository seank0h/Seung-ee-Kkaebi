using System;
using UnityEngine;

namespace SeungeeKkaebi.Network
{
    /// <summary>
    /// Poses are streamed unreliably, because only the newest one matters.
    /// States hold game events and go through the reliable channel, because none may be lost.
    /// </summary>
    public enum GameMessage : byte
    {
        VrPose = 1,
        VrState = 2,
        MobilePose = 3,
        MobileState = 4,
    }

    public struct VrPose
    {
        public Vector3 LeftHandPosition;
        public Vector3 RightHandPosition;
        public Quaternion RightHandRotation;
        public Vector3 BatPosition;
        public Quaternion BatRotation;
        public float Time;

        public void Write(PacketWriter w)
        {
            w.Vector3(LeftHandPosition);
            w.Vector3(RightHandPosition);
            w.Quaternion(RightHandRotation);
            w.Vector3(BatPosition);
            w.Quaternion(BatRotation);
            w.Float(Time);
        }

        public static VrPose Read(ref PacketReader r) => new VrPose
        {
            LeftHandPosition = r.Vector3(),
            RightHandPosition = r.Vector3(),
            RightHandRotation = r.Quaternion(),
            BatPosition = r.Vector3(),
            BatRotation = r.Quaternion(),
            Time = r.Float(),
        };
    }

    public struct VrState : IEquatable<VrState>
    {
        public int BulletCollision;
        public int CatchEvent;
        public int DustClean;
        public int Flare;
        public int VrPosition;
        public int BatEnabled;
        /// <summary>Flare hit point, or the euler angles of a bullet. Must arrive together with <see cref="Flare"/>.</summary>
        public Vector3 FlareVector;

        public void Write(PacketWriter w)
        {
            w.Int(BulletCollision);
            w.Int(CatchEvent);
            w.Int(DustClean);
            w.Int(Flare);
            w.Int(VrPosition);
            w.Int(BatEnabled);
            w.Vector3(FlareVector);
        }

        public static VrState Read(ref PacketReader r) => new VrState
        {
            BulletCollision = r.Int(),
            CatchEvent = r.Int(),
            DustClean = r.Int(),
            Flare = r.Int(),
            VrPosition = r.Int(),
            BatEnabled = r.Int(),
            FlareVector = r.Vector3(),
        };

        public bool Equals(VrState o) =>
            BulletCollision == o.BulletCollision && CatchEvent == o.CatchEvent && DustClean == o.DustClean &&
            Flare == o.Flare && VrPosition == o.VrPosition && BatEnabled == o.BatEnabled &&
            FlareVector.Equals(o.FlareVector);

        public override bool Equals(object obj) => obj is VrState other && Equals(other);
        public override int GetHashCode() => (BulletCollision, CatchEvent, DustClean, Flare, VrPosition, BatEnabled, FlareVector).GetHashCode();
    }

    public struct MobileState : IEquatable<MobileState>
    {
        public int PlayerMaterial;
        public int Prop;
        public int Life;
        public int DustStorm;
        public int NpcMove;
        /// <summary>One character per building.</summary>
        public string Curse;
        /// <summary>One character per NPC.</summary>
        public string NpcMaterial;

        public void Write(PacketWriter w)
        {
            w.Int(PlayerMaterial);
            w.Int(Prop);
            w.Int(Life);
            w.Int(DustStorm);
            w.Int(NpcMove);
            w.String(Curse);
            w.String(NpcMaterial);
        }

        public static MobileState Read(ref PacketReader r) => new MobileState
        {
            PlayerMaterial = r.Int(),
            Prop = r.Int(),
            Life = r.Int(),
            DustStorm = r.Int(),
            NpcMove = r.Int(),
            Curse = r.String(),
            NpcMaterial = r.String(),
        };

        public bool Equals(MobileState o) =>
            PlayerMaterial == o.PlayerMaterial && Prop == o.Prop && Life == o.Life && DustStorm == o.DustStorm &&
            NpcMove == o.NpcMove && Curse == o.Curse && NpcMaterial == o.NpcMaterial;

        public override bool Equals(object obj) => obj is MobileState other && Equals(other);
        public override int GetHashCode() => (PlayerMaterial, Prop, Life, DustStorm, NpcMove, Curse, NpcMaterial).GetHashCode();
    }
}